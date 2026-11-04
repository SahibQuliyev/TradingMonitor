using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradingMonitor.Domain.Models;
using TradingMonitor.Infrastructure.Plugins;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.Infrastructure.Services;

public class TradeDirectoryProcessor : ITradeDirectoryProcessor
{
    private readonly ILogger<TradeDirectoryProcessor> _logger;
    private readonly IPluginManager _pluginManager;
    private readonly ProcessorSettings _processorSettings;

    private string _directoryPath;
    private string _unprocessedDirectoryPath;
    private string _processedDirectoryPath;
    private string _quarantineDirectoryPath;

    private string _previousDirectoryPath = string.Empty;

    private readonly ConcurrentDictionary<string, int> _failedFiles = new();

    public event EventHandler<IReadOnlyCollection<TradeItem>>? FilesLoaded;

    public TradeDirectoryProcessor(
        ILogger<TradeDirectoryProcessor> logger,
        IPluginManager plugin,
        IOptionsMonitor<DirectorySettings> directorySettings,
        IOptions<ProcessorSettings> processorSettings)
    {
        _logger = logger;
        _pluginManager = plugin;

        _directoryPath = directorySettings.CurrentValue.DirectoryPath;
        _processorSettings = processorSettings.Value;

        _previousDirectoryPath = _directoryPath;

        RecalculatePaths();

        directorySettings.OnChange(newOptions =>
        {
            if (_previousDirectoryPath == newOptions.DirectoryPath) return;

            _previousDirectoryPath = newOptions.DirectoryPath;
            _directoryPath = newOptions.DirectoryPath;
            RecalculatePaths();
            _logger.LogInformation("Directory processor updated to process directory: {DirectoryPath}", _directoryPath);
        });
    }

    public async Task ProcessFilesAsync(CancellationToken cancellationToken)
    {

        Directory.CreateDirectory(_unprocessedDirectoryPath);

        var newFiles = Directory.GetFiles(_unprocessedDirectoryPath);

        if (newFiles.Length > 0)
        {
            _logger.LogInformation("Found {NewFileCount} new files to process in directory: {Directory}", newFiles.Length, _unprocessedDirectoryPath);
        }
        else
        {
            return;
        }

        await Parallel.ForEachAsync(newFiles, cancellationToken, async (filePath, ct) =>
        {
            var loader = _pluginManager.GetLoaderForFile(filePath);
            if (loader == null)
            {
                _logger.LogWarning("No loader found for file: {FilePath}", filePath);
                return;
            }

            try
            {
                if (!await IsFileReadyAsync(filePath, ct))
                {
                    _logger.LogWarning("File is not ready for reading: {FilePath}", filePath);
                    return;
                }

                var items = (await loader.LoadAsync(filePath, ct)).ToList();

                if (items.Count == 0)
                {
                    HandleFailedFile(filePath);
                }
                else
                {
                    MoveFile(filePath, _processedDirectoryPath);
                    FilesLoaded?.Invoke(this, items);
                }
            }
            catch (Exception ex)
            {
                HandleFailedFile(filePath);
                _logger.LogError(ex, "Failed to load file: {FilePath}", filePath);
            }
        });
    }

    private void HandleFailedFile(string filePath)
    {
        _logger.LogWarning("No trade items were loaded from file: {FilePath}", filePath);

        var failCount = _failedFiles.AddOrUpdate(filePath, 1, (_, count) => count + 1);

        if (failCount >= _processorSettings.MaxTradeItemExtractionAttempts)
        {
            _logger.LogError("File {FilePath} reached max extraction attempts ({Count}). Moving to quarantine.",
                filePath, failCount);

            try
            {
                MoveFile(filePath, _quarantineDirectoryPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to move file to quarantine: {FilePath}", filePath);
            }
        }
    }

    private void MoveFile(string filePath, string destBasePath)
    {
        Directory.CreateDirectory(destBasePath);
        var destPath = Path.Combine(destBasePath, Path.GetFileName(filePath));

        if (File.Exists(destPath))
        {
            var fileNameWithoutExt = Path.GetFileNameWithoutExtension(filePath);
            var ext = Path.GetExtension(filePath);
            destPath = Path.Combine(destBasePath, $"{fileNameWithoutExt}_{Guid.NewGuid():N}{ext}");
        }

        File.Move(filePath, destPath);
        _failedFiles.TryRemove(filePath, out _);
    }

    private async Task<bool> IsFileReadyAsync(string filePath, CancellationToken ct)
    {
        for (var i = 0; i < _processorSettings.MaxFileAccessRetries; i++)
        {
            try
            {
                using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.None);
                return true;
            }
            catch (IOException)
            {
                await Task.Delay(_processorSettings.FileAccessRetryDelayMs, ct);
            }
        }
        return false;
    }

    private void RecalculatePaths()
    {
        _unprocessedDirectoryPath = Path.Combine(_directoryPath, "Unprocessed");
        _processedDirectoryPath = Path.Combine(_directoryPath, "Processed");
        _quarantineDirectoryPath = Path.Combine(_directoryPath, "Quarantine");
    }
}

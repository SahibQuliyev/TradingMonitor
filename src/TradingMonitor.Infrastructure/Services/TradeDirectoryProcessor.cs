using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradingMonitor.Domain.Models;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.Infrastructure.Services;

public class TradeDirectoryProcessor : ITradeDirectoryProcessor
{
    private readonly ILogger<TradeDirectoryProcessor> _logger;
    private readonly ITradeLoaderRegistry _loaderRegistry;
    private readonly DirectoryProcessorSettings _options;

    private readonly ConcurrentDictionary<string, byte> _processedFiles = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, int> _failedFiles = new();

    public event EventHandler<IReadOnlyCollection<TradeItem>>? FilesLoaded;

    public TradeDirectoryProcessor(
        ILogger<TradeDirectoryProcessor> logger,
        ITradeLoaderRegistry loaderRegistry,
        IOptions<DirectoryProcessorSettings> options)
    {
        _logger = logger;
        _loaderRegistry = loaderRegistry;
        _options = options.Value;
    }

    public async Task ProcessFilesAsync(CancellationToken cancellationToken)
    {
        if (!Directory.Exists(_options.InputDirectory))
        {
            Directory.CreateDirectory(_options.InputDirectory);
            _logger.LogWarning("Input directory was missing and has been re-created: {Directory}", _options.InputDirectory);
            return;
        }

        var allFiles = Directory.GetFiles(_options.InputDirectory);
        var newFiles = allFiles.Where(f => !_processedFiles.ContainsKey(f)).ToArray();

        if (newFiles.Length > 0)
        {
            _logger.LogInformation("Found {NewFileCount} new files to process in directory: {Directory}", newFiles.Length, _options.InputDirectory);
        }
        else
        {
            return;
        }

        await Parallel.ForEachAsync(newFiles, cancellationToken, async (filePath, ct) =>
        {
            var loader = _loaderRegistry.GetLoaderForFile(filePath);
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
                    _processedFiles.TryAdd(filePath, 0);
                    FilesLoaded?.Invoke(this, items);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load file: {FilePath}", filePath);
            }
        });
    }

    private void HandleFailedFile(string filePath)
    {
        _logger.LogWarning("No trade items were loaded from file: {FilePath}", filePath);

        var failCount = _failedFiles.AddOrUpdate(filePath, 1, (_, count) => count + 1);

        if (failCount >= _options.MaxTradeItemExtractionAttempts)
        {
            _logger.LogError("File {FilePath} reached max extraction attempts ({Count}). Moving to quarantine.",
                filePath, failCount);

            try
            {
                Directory.CreateDirectory(_options.QuarantineDirectory);
                var destPath = Path.Combine(_options.QuarantineDirectory, Path.GetFileName(filePath));

                if (File.Exists(destPath))
                {
                    var fileNameWithoutExt = Path.GetFileNameWithoutExtension(filePath);
                    var ext = Path.GetExtension(filePath);
                    destPath = Path.Combine(_options.QuarantineDirectory, $"{fileNameWithoutExt}_{Guid.NewGuid():N}{ext}");
                }

                File.Move(filePath, destPath);
                _failedFiles.TryRemove(filePath, out _);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to move file to quarantine: {FilePath}", filePath);
            }
        }
    }

    private async Task<bool> IsFileReadyAsync(string filePath, CancellationToken ct)
    {
        for (var i = 0; i < _options.MaxFileAccessRetries; i++)
        {
            try
            {
                using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.None);
                return true;
            }
            catch (IOException)
            {
                await Task.Delay(_options.FileAccessRetryDelayMs, ct);
            }
        }
        return false;
    }
}

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradingMonitor.Domain.Models;
using TradingMonitor.Infrastructure.Plugins;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.Infrastructure.Services;

/// <summary>
/// Monitors and processes trade files from configured directories using dynamically loaded plugins, 
/// managing file readiness checks, failure tracking, and directory routing (Processed/Quarantine).
/// </summary>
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

    /// <inheritdoc />
    public event EventHandler<IReadOnlyCollection<TradeItem>>? FilesLoaded;

    /// <summary>
    /// Initializes a new instance of the <see cref="TradeDirectoryProcessor"/> class.
    /// </summary>
    /// <param name="logger">The diagnostic logger instance.</param>
    /// <param name="plugin">The plugin manager providing file loader instances.</param>
    /// <param name="directorySettings">The options monitor for root directory path configurations.</param>
    /// <param name="processorSettings">The static or bound processor configurations (retries, attempts).</param>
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

    /// <summary>
    /// Asynchronously scans the unprocessed directory, checks file readiness, resolves appropriate loaders,
    /// parses trade items, and handles file relocation or quarantine procedures.
    /// </summary>
    /// <param name="cancellationToken">A token that indicates when the asynchronous operation should be canceled.</param>
    /// <returns>A task representing the asynchronous directory processing operation.</returns>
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
                _logger.LogError(ex, "Failed to load file: {FilePath}", filePath);
                HandleFailedFile(filePath);
            }
        });
    }

    /// <summary>
    /// Tracks extraction failures for a given file and routes it to the quarantine directory if maximum attempts are exceeded.
    /// </summary>
    /// <param name="filePath">The absolute path of the problematic file.</param>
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

    /// <summary>
    /// Moves a file to a destination folder, appending a unique identifier if a filename collision occurs, 
    /// and clears its tracking history from failed attempts.
    /// </summary>
    /// <param name="filePath">The source file path.</param>
    /// <param name="destBasePath">The target base directory path.</param>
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

    /// <summary>
    /// Verifies whether a file has finished writing and can be safely opened for reading, 
    /// utilizing retry attempts and delay intervals.
    /// </summary>
    /// <param name="filePath">The absolute path of the file to check.</param>
    /// <param name="cancelationToken">The cancellation token.</param>
    /// <returns><c>true</c> if the file is accessible; otherwise, <c>false</c>.</returns>
    private async Task<bool> IsFileReadyAsync(string filePath, CancellationToken cancellationToken)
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
                await Task.Delay(_processorSettings.FileAccessRetryDelayMs, cancellationToken);
            }
        }
        return false;
    }

    /// <summary>
    /// Recalculates subdirectory paths (Unprocessed, Processed, Quarantine) based on the root directory path.
    /// </summary>
    private void RecalculatePaths()
    {
        _unprocessedDirectoryPath = Path.Combine(_directoryPath, "Unprocessed");
        _processedDirectoryPath = Path.Combine(_directoryPath, "Processed");
        _quarantineDirectoryPath = Path.Combine(_directoryPath, "Quarantine");
    }
}

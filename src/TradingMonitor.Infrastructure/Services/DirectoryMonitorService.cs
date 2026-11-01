using System.Collections.Concurrent;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradingMonitor.Domain.Models;
using TradingMonitor.Infrastructure.Options;

namespace TradingMonitor.Infrastructure.Services;

/// <summary>
/// Background service that periodically polls a specified directory for new trade data files,
/// processes them asynchronously, and raises an event when new items are loaded.
/// </summary>
public class DirectoryMonitorService : BackgroundService
{
    private readonly ILogger<DirectoryMonitorService> _logger;
    private readonly ITradeLoaderRegistry _loaderRegistry;
    private readonly MonitorOptions _options;

    // Dictionary to track already processed files and prevent duplicate loading cycles.
    private readonly ConcurrentDictionary<string, byte> _processedFiles = new(StringComparer.OrdinalIgnoreCase);

    /// Tracks files that failed to yield trade items, mapping the file path to its failure attempt count.
    private readonly ConcurrentDictionary<string, int> _failedFiles = new();

    /// <summary>
    /// Occurs when a new batch of trade items is successfully loaded from a file.
    /// </summary>
    public event EventHandler<IReadOnlyCollection<TradeItem>>? FilesLoaded;

    /// <summary>
    /// Initializes a new instance of the <see cref="DirectoryMonitorService"/> class.
    /// </summary>
    /// <param name="logger">The logging instance.</param>
    /// <param name="loaderRegistry">The registry containing available file loaders.</param>
    /// <param name="options">The configuration options wrapper containing directory and polling settings.</param>
    public DirectoryMonitorService(
        ILogger<DirectoryMonitorService> logger,
        ITradeLoaderRegistry loaderRegistry,
        IOptions<MonitorOptions> options)
    {
        _logger = logger;
        _loaderRegistry = loaderRegistry;
        _options = options.Value;
    }

    /// <summary>
    /// Executes the background polling loop while the application is running.
    /// </summary>
    /// <param name="stoppingToken">A token that signals when the background service should stop.</param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Ensure the target monitoring directory exists on disk.
        Directory.CreateDirectory(_options.InputDirectory);

        _logger.LogInformation("Monitoring directory: {Directory} every {Interval}s",
            _options.InputDirectory, _options.PollingIntervalSeconds);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_options.PollingIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await CheckDirectoryAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while monitoring directory.");
            }
        }
    }

    /// <summary>
    /// Scans the target directory for new unprocessed files and processes them in parallel.
    /// </summary>
    /// <param name="cancellationToken">A token to observe while waiting for the task to complete.</param>
    private async Task CheckDirectoryAsync(CancellationToken cancellationToken)
    {
        if (!Directory.Exists(_options.InputDirectory))
        {
            Directory.CreateDirectory(_options.InputDirectory);
            _logger.LogWarning("Input directory was missing and has been re-created: {Directory}", _options.InputDirectory);
            return;
        }

        var allFiles = Directory.GetFiles(_options.InputDirectory);
        var newFiles = allFiles.Where(f => !_processedFiles.ContainsKey(f)).ToArray();

        if (newFiles.Length == 0) return;

        // Process new files in parallel without blocking the main thread pool workflow.
        await Parallel.ForEachAsync(newFiles, cancellationToken, async (filePath, cancellationToken) =>
        {
            var loader = _loaderRegistry.GetLoaderForFile(filePath);
            if (loader == null) return;

            try
            {
                if (!await IsFileReadyAsync(filePath, cancellationToken))
                {
                    _logger.LogWarning("File is not ready for reading: {FilePath}", filePath);
                    return;
                }

                var items = (await loader.LoadAsync(filePath, cancellationToken)).ToList();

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

    /// <summary>
    /// Handles files from which no trade items could be extracted, increments their failure counter, 
    /// and logs warnings or errors when the maximum attempt threshold is reached.
    /// </summary>
    /// <param name="filePath">The path to the file that failed extraction.</param>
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

                // Prevent name collision if a file with the same name is already quarantined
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

    /// <summary>
    /// Asynchronously checks whether a specified file is fully written, closed by external processes, 
    /// and ready for safe reading.
    /// </summary>
    /// <param name="filePath">The full path to the file being evaluated.</param>
    /// <param name="ct">A token to observe while waiting between retry attempts.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result is <c>true</c> 
    /// if the file can be opened exclusively for reading; otherwise, <c>false</c>.
    /// </returns>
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

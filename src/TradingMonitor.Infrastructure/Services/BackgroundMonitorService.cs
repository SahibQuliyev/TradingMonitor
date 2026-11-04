using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradingMonitor.Domain.Models;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.Infrastructure.Services;

/// <summary>
/// Background service that periodically triggers the trade directory processor with support for dynamic interval changes.
/// </summary>
public class BackgroundMonitorService : BackgroundService
{
    private readonly ILogger<BackgroundMonitorService> _logger;
    private readonly ITradeDirectoryProcessor _processor;
    private readonly MonitorSettings _monitorOptions;

    private int _previousPollingIntervalSeconds;

    /// <summary>
    /// Occurs when new trade files have been successfully loaded and processed.
    /// </summary>
    public event EventHandler<IReadOnlyCollection<TradeItem>>? FilesLoaded
    {
        add => _processor.FilesLoaded += value;
        remove => _processor.FilesLoaded -= value;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="BackgroundMonitorService"/> class.
    /// </summary>
    /// <param name="logger">The diagnostic logger instance.</param>
    /// <param name="processor">The trade directory processor service.</param>
    /// <param name="monitorOptions">The monitor settings options monitor for real-time configuration updates.</param>
    public BackgroundMonitorService(
        ILogger<BackgroundMonitorService> logger,
        ITradeDirectoryProcessor processor,
        IOptionsMonitor<MonitorSettings> monitorOptions)
    {
        _logger = logger;
        _processor = processor;
        _monitorOptions = monitorOptions.CurrentValue;

        _previousPollingIntervalSeconds = monitorOptions.CurrentValue.PollingIntervalSeconds;

        monitorOptions.OnChange(newOptions =>
        {
            if (_previousPollingIntervalSeconds == newOptions.PollingIntervalSeconds) return;

            _previousPollingIntervalSeconds = newOptions.PollingIntervalSeconds;
            _monitorOptions.PollingIntervalSeconds = newOptions.PollingIntervalSeconds;
            _logger.LogInformation("Directory monitoring interval updated to {Interval}s",
               _monitorOptions.PollingIntervalSeconds);
        });
    }

    /// <summary>
    /// Executes the background monitoring loop, processing the trade directory at configured intervals.
    /// </summary>
    /// <param name="stoppingToken">A token that indicates when the background service is stopping.</param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Directory monitoring started with a {Interval}s interval",
            _monitorOptions.PollingIntervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await _processor.ProcessFilesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while monitoring directory.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(_monitorOptions.PollingIntervalSeconds), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}


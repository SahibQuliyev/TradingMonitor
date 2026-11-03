using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradingMonitor.Domain.Models;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.Infrastructure.Services;

/// <summary>
/// Background service that periodically triggers the trade directory processor.
/// </summary>
public class BackgroundMonitorService : BackgroundService
{
    private readonly ILogger<BackgroundMonitorService> _logger;
    private readonly ITradeDirectoryProcessor _processor;
    private readonly MonitorSettings _monitorOptions;

    private int _previousPollingIntervalSeconds;

    public event EventHandler<IReadOnlyCollection<TradeItem>>? FilesLoaded
    {
        add => _processor.FilesLoaded += value;
        remove => _processor.FilesLoaded -= value;
    }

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
            _logger.LogInformation("Directory monitoring updated with a {Interval}s interval",
               _monitorOptions.PollingIntervalSeconds);
        });
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Directory monitoring started with a {Interval}s interval",
            _monitorOptions.PollingIntervalSeconds);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_monitorOptions.PollingIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await _processor.ProcessFilesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while monitoring directory.");
            }
        }
    }
}


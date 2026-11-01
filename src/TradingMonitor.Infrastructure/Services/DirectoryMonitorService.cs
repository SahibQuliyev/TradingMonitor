using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradingMonitor.Domain.Models;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.Infrastructure.Services;

/// <summary>
/// Background service that periodically triggers the trade directory processor.
/// </summary>
public class DirectoryMonitorService : BackgroundService
{
    private readonly ILogger<DirectoryMonitorService> _logger;
    private readonly ITradeDirectoryProcessor _processor;
    private readonly BackgroundMonitorSettings _options;

    public event EventHandler<IReadOnlyCollection<TradeItem>>? FilesLoaded
    {
        add => _processor.FilesLoaded += value;
        remove => _processor.FilesLoaded -= value;
    }

    public DirectoryMonitorService(
        ILogger<DirectoryMonitorService> logger,
        ITradeDirectoryProcessor processor,
        IOptions<BackgroundMonitorSettings> options)
    {
        _logger = logger;
        _processor = processor;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Directory monitoring started with a {Interval}s interval", _options.PollingIntervalSeconds);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_options.PollingIntervalSeconds));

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

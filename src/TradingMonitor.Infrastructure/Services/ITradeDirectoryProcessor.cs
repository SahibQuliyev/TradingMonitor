using TradingMonitor.Domain.Models;

namespace TradingMonitor.Infrastructure.Services;

/// <summary>
/// Defines methods for scanning, monitoring, and processing trade files within the designated directory using active plugins.
/// </summary>
public interface ITradeDirectoryProcessor
{
    /// <summary>
    /// Scans the target directory and processes any new unprocessed trade files.
    /// </summary>
    public Task ProcessFilesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Occurs when a new batch of trade items is successfully loaded from a file.
    /// </summary>
    public event EventHandler<IReadOnlyCollection<TradeItem>>? FilesLoaded;
}

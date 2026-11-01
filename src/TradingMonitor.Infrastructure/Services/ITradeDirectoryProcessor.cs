using TradingMonitor.Domain.Models;

namespace TradingMonitor.Infrastructure.Services;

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

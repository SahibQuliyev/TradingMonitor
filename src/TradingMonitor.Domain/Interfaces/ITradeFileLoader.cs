using TradingMonitor.Domain.Models;

namespace TradingMonitor.Domain.Interfaces;

/// <summary>
/// Defines a contract for parsing trade records from specific file types.
/// </summary>
public interface ITradeFileLoader
{
    /// <summary>
    /// Trade file loader name
    /// </summary>
    public string Name => GetType().Name;

    /// <summary>
    /// File extensions supported by this loader (e.g., [".csv"]).
    /// </summary>
    public IReadOnlyCollection<string> SupportedExtensions { get; }

    /// <summary>
    /// Asynchronously parses trade data from the target file.
    /// </summary>
    /// <param name="filePath">Full path to the file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A collection of parsed trade items.</returns>
    public Task<IEnumerable<TradeItem>> LoadAsync(string filePath, CancellationToken cancellationToken = default);
}

using TradingMonitor.Domain.Interfaces;

namespace TradingMonitor.Domain.Models;

/// <summary>
/// Represents a single immutable trade record across all file formats.
/// </summary>
/// <param name="Date">The trading date.</param>
/// <param name="Open">Opening price.</param>
/// <param name="High">Highest price in the period.</param>
/// <param name="Low">Lowest price in the period.</param>
/// <param name="Close">Closing price.</param>
/// <param name="Volume">Trading volume.</param>
public record TradeItem(
    DateOnly Date,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    long Volume
);

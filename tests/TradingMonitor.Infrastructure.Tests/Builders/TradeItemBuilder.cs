using TradingMonitor.Domain.Models;

namespace TradingMonitor.Infrastructure.Tests.Builders;

/// <summary>
/// A test data builder for <see cref="TradeItem"/> to easily construct test instances 
/// with customized property values using the fluent interface pattern.
/// </summary>
public class TradeItemBuilder
{
    private DateOnly _date = DateOnly.FromDateTime(DateTime.Today);
    private decimal _open = 100.0m;
    private decimal _high = 110.0m;
    private decimal _low = 90.0m;
    private decimal _close = 105.0m;
    private long _volume = 1000000;

    /// <summary>
    /// Sets the date for the trade item.
    /// </summary>
    /// <param name="date">The target date.</param>
    /// <returns>The current builder instance for method chaining.</returns>
    public TradeItemBuilder WithDate(DateOnly date)
    {
        _date = date;
        return this;
    }

    /// <summary>
    /// Sets the opening price for the trade item.
    /// </summary>
    /// <param name="open">The opening price value.</param>
    /// <returns>The current builder instance for method chaining.</returns>
    public TradeItemBuilder WithOpen(decimal open)
    {
        _open = open;
        return this;
    }

    /// <summary>
    /// Sets the highest price for the trade item.
    /// </summary>
    /// <param name="high">The highest price value.</param>
    /// <returns>The current builder instance for method chaining.</returns>
    public TradeItemBuilder WithHigh(decimal high)
    {
        _high = high;
        return this;
    }

    /// <summary>
    /// Sets the lowest price for the trade item.
    /// </summary>
    /// <param name="low">The lowest price value.</param>
    /// <returns>The current builder instance for method chaining.</returns>
    public TradeItemBuilder WithLow(decimal low)
    {
        _low = low;
        return this;
    }

    /// <summary>
    /// Sets the closing price for the trade item.
    /// </summary>
    /// <param name="close">The closing price value.</param>
    /// <returns>The current builder instance for method chaining.</returns>
    public TradeItemBuilder WithClose(decimal close)
    {
        _close = close;
        return this;
    }

    /// <summary>
    /// Sets the traded volume for the trade item.
    /// </summary>
    /// <param name="volume">The volume value.</param>
    /// <returns>The current builder instance for method chaining.</returns>
    public TradeItemBuilder WithVolume(long volume)
    {
        _volume = volume;
        return this;
    }

    /// <summary>
    /// Builds and returns a new instance of <see cref="TradeItem"/> configured with the current values.
    /// </summary>
    /// <returns>A configured <see cref="TradeItem"/> object.</returns>
    public TradeItem Build() => new(_date, _open, _high, _low, _close, _volume);
}

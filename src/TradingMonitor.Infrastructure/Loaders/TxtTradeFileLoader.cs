using System.Globalization;
using TradingMonitor.Domain.Interfaces;
using TradingMonitor.Domain.Models;

namespace TradingMonitor.Infrastructure.Loaders;

/// <summary>
/// Loads trade items from semicolon-separated TXT files.
/// </summary>
public class TxtTradeFileLoader : ITradeFileLoader
{
    public IReadOnlyCollection<string> SupportedExtensions { get; } = [".txt"];

    public async Task<IEnumerable<TradeItem>> LoadAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var items = new List<TradeItem>();
        var lines = await File.ReadAllLinesAsync(filePath, cancellationToken);

        var dataLines = lines.Length > 0 && lines[0].StartsWith("Date", StringComparison.OrdinalIgnoreCase)
            ? lines.Skip(1)
            : lines;

        foreach (var line in dataLines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            var parts = line.Split(';');
            if (parts.Length < 6) continue;

            items.Add(new TradeItem(
                DateOnly.Parse(parts[0], CultureInfo.InvariantCulture),
                decimal.Parse(parts[1], CultureInfo.InvariantCulture),
                decimal.Parse(parts[2], CultureInfo.InvariantCulture),
                decimal.Parse(parts[3], CultureInfo.InvariantCulture),
                decimal.Parse(parts[4], CultureInfo.InvariantCulture),
                long.Parse(parts[5], CultureInfo.InvariantCulture)
            ));
        }

        return items;
    }
}

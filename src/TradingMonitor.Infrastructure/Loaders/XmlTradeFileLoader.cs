using System.Globalization;
using System.Xml.Linq;
using TradingMonitor.Domain.Interfaces;
using TradingMonitor.Domain.Models;

namespace TradingMonitor.Infrastructure.Loaders;

/// <summary>
/// Loads trade items from XML files using LINQ to XML.
/// </summary>
public class XmlTradeFileLoader : ITradeFileLoader
{
    public IReadOnlyCollection<string> SupportedExtensions { get; } = [".xml"];

    public async Task<IEnumerable<TradeItem>> LoadAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var fileBytes = await File.ReadAllBytesAsync(filePath, cancellationToken);
        using var stream = new MemoryStream(fileBytes);

        var doc = await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken);

        var items = doc.Root?
            .Elements("value")
            .Select(element => new TradeItem(
                DateOnly.Parse(element.Attribute("date")?.Value ?? string.Empty, CultureInfo.InvariantCulture),
                decimal.Parse(element.Attribute("open")?.Value ?? "0", CultureInfo.InvariantCulture),
                decimal.Parse(element.Attribute("high")?.Value ?? "0", CultureInfo.InvariantCulture),
                decimal.Parse(element.Attribute("low")?.Value ?? "0", CultureInfo.InvariantCulture),
                decimal.Parse(element.Attribute("close")?.Value ?? "0", CultureInfo.InvariantCulture),
                long.Parse(element.Attribute("volume")?.Value ?? "0", CultureInfo.InvariantCulture)
            ))
            .ToList() ?? [];

        return items;
    }
}

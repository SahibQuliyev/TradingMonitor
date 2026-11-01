using TradingMonitor.Domain.Interfaces;

namespace TradingMonitor.Infrastructure.Services;

public class TradeLoaderRegistry : ITradeLoaderRegistry
{
    private readonly IEnumerable<ITradeFileLoader> _loaders;

    public TradeLoaderRegistry(IEnumerable<ITradeFileLoader> loaders)
    {
        _loaders = loaders;
    }

    public ITradeFileLoader? GetLoaderForFile(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        return _loaders.FirstOrDefault(l => l.SupportedExtensions.Contains(ext));
    }
}

using TradingMonitor.Domain.Interfaces;

namespace TradingMonitor.Infrastructure.Services;

/// <summary>
/// Defines a registry contract to manage and resolve appropriate file loaders 
/// based on the file extension.
/// </summary>
public interface ITradeLoaderRegistry
{
    /// <summary>
    /// Finds and returns a matching trade file loader for the specified file path 
    /// based on its file extension.
    /// </summary>
    /// <param name="filePath">The full path to the file being evaluated.</param>
    /// <returns>
    /// An instance of <see cref="ITradeFileLoader"/> if a matching loader is found; 
    /// otherwise, <c>null</c>.
    /// </returns>
    public ITradeFileLoader? GetLoaderForFile(string filePath);
}

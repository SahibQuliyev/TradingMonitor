using Microsoft.Extensions.Hosting;
using TradingMonitor.Domain.Interfaces;

namespace TradingMonitor.Infrastructure.Plugins;

/// <summary>
/// Defines a contract for managing, loading, and resolving external trade file loader plugins at runtime.
/// </summary>
public interface IPluginManager : IHostedService
{
    /// <summary>
    /// Copies newly selected external plugin files into the working plugin directory and loads them dynamically at runtime.
    /// </summary>
    /// <param name="filePaths">The absolute file paths of the plugin DLLs selected by the user.</param>
    public void HandlePluginsLoading(string[] filePaths);

    /// <summary>
    /// Finds and returns the appropriate trade file loader capable of parsing the specified file based on its extension.
    /// </summary>
    /// <param name="filePath">The path of the file to be processed.</param>
    /// <returns>A matching <see cref="ITradeFileLoader"/> instance, or <c>null</c> if no compatible loader is found.</returns>
    public ITradeFileLoader? GetLoaderForFile(string filePath);
}

using Microsoft.Extensions.Logging;
using TradingMonitor.Domain.Interfaces;

namespace TradingMonitor.Infrastructure.Plugins;

/// <summary>
/// Defines the management contract for handling the lifecycle of external plugins.
/// </summary>
public interface IPluginManager
{
    /// <summary>
    /// Scans the plugins directory and activates loaders allowed by the configuration.
    /// </summary>
    /// <param name="pluginsDirectory">The absolute or relative path to the plugins folder.</param>
    /// <param name="enabledLoaderNames">A collection of allowed loader names from the settings.</param>
    /// <param name="logger">The diagnostic logger instance.</param>
    public void InitializePlugins(string pluginsDirectory);

    /// <summary>
    /// Returns a read-only collection of successfully loaded and active loaders.
    /// </summary>
    /// <returns>A list of active <see cref="ITradeFileLoader"/> implementations.</returns>
    public IReadOnlyCollection<ITradeFileLoader> GetActiveLoaders();

    /// <summary>
    /// 
    /// </summary>
    /// <param name="filePath"></param>
    /// <returns>Specific ITradeFileLoader to parse input file format.</returns>
    public ITradeFileLoader? GetLoaderForFile(string filePath);

    /// <summary>
    /// 
    /// </summary>
    /// <param name="dllFiles"></param>
    public void HandlePluginsLoading(string[] fileNames);

}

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
    public void InitializePlugins(string pluginsDirectory, IEnumerable<string> enabledLoaderNames);

    /// <summary>
    /// Returns a read-only collection of successfully loaded and active loaders.
    /// </summary>
    /// <returns>A list of active <see cref="ITradeFileLoader"/> implementations.</returns>
    public IReadOnlyCollection<ITradeFileLoader> GetActiveLoaders();
}

using System.Reflection;
using Microsoft.Extensions.Logging;
using TradingMonitor.Domain.Interfaces;

namespace TradingMonitor.Infrastructure.Plugins;

/// <summary>
/// Standard implementation of <see cref="IPluginManager"/> utilizing reflection and context isolation.
/// </summary>
public class PluginManager : IPluginManager
{
    private const string PluginSearchPattern = "*.dll";
    private readonly ILogger<PluginManager> _logger;
    private readonly List<ITradeFileLoader> _activeLoaders = [];
    private readonly List<PluginLoadContext> _loadContexts = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="PluginManager"/> class.
    /// </summary>
    /// <param name="logger">The diagnostic logger instance.</param>
    public PluginManager(ILogger<PluginManager> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public void InitializePlugins(string pluginsDirectory, IEnumerable<string> enabledLoaderNames)
    {
        Directory.CreateDirectory(pluginsDirectory);

        var enabledSet = new HashSet<string>(enabledLoaderNames, StringComparer.OrdinalIgnoreCase);
        var dllFiles = Directory.GetFiles(pluginsDirectory, PluginSearchPattern, SearchOption.AllDirectories);

        foreach (var dllPath in dllFiles)
        {
            try
            {
                var loadContext = new PluginLoadContext(dllPath);
                var assembly = loadContext.LoadFromAssemblyName(new AssemblyName(Path.GetFileNameWithoutExtension(dllPath)));

                var loaderTypes = assembly.GetTypes()
                    .Where(t => typeof(ITradeFileLoader).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);

                foreach (var type in loaderTypes)
                {
                    if (Activator.CreateInstance(type) is ITradeFileLoader loader)
                    {
                        if (enabledSet.Count == 0 || enabledSet.Contains(loader.Name))
                        {
                            _activeLoaders.Add(loader);
                            _loadContexts.Add(loadContext);
                            _logger.LogInformation("Successfully loaded plugin: {LoaderName} from {Path}", loader.Name, dllPath);
                        }
                        else
                        {
                            _logger.LogDebug("Plugin {LoaderName} found but skipped by configuration.", loader.Name);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load plugin assembly from path: {Path}", dllPath);
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyCollection<ITradeFileLoader> GetActiveLoaders() => _activeLoaders.AsReadOnly();
}

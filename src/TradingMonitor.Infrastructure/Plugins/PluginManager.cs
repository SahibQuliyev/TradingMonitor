using System.Reflection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradingMonitor.Domain.Interfaces;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.Infrastructure.Plugins;

/// <summary>
/// Manages the lifecycle, dynamic discovery, isolation context, and execution of third-party trade file loader plugins.
/// </summary>
public class PluginManager : IPluginManager
{
    private const string PluginSearchPattern = "*.dll";
    private readonly List<ITradeFileLoader> _activeLoaders = [];
    private readonly List<PluginLoadContext> _loadContexts = [];
    private readonly ILogger<PluginManager> _logger;
    private readonly string _pluginsDirectory;

    /// <summary>
    /// Initializes a new instance of the <see cref="PluginManager"/> class.
    /// </summary>
    /// <param name="logger">The diagnostic logger instance.</param>
    /// <param name="settings">The options monitor providing plugin configuration settings.</param>
    public PluginManager(ILogger<PluginManager> logger, IOptions<PluginsSettings> settings)
    {
        _logger = logger;
        var pluginsDirectory = settings.Value.DirectoryRelativePath;

        _pluginsDirectory = Path.Combine(AppContext.BaseDirectory, pluginsDirectory);
        Directory.CreateDirectory(_pluginsDirectory);

    }

    /// <summary>
    /// Triggered when the application host is ready to start, scanning and loading existing plugins from the directory.
    /// </summary>
    /// <param name="cancellationToken">Indicated that the start process has been aborted.</param>
    /// <returns>A task that represents the asynchronous start operation.</returns>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            var dllFiles = Directory.GetFiles(_pluginsDirectory, PluginSearchPattern, SearchOption.AllDirectories);
            LoadPlugins(dllFiles);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve plugin files from directory: {DirectoryPath}", _pluginsDirectory);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void HandlePluginsLoading(string[] filePaths)
    {
        var loadedFileNames = new List<string>();

        foreach (var filePath in filePaths)
        {
            try
            {
                var fileName = Path.GetFileName(filePath);
                var destinationPath = Path.Combine(_pluginsDirectory, fileName);

                File.Copy(filePath, destinationPath);


                loadedFileNames.Add(destinationPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to copy plugin file: {FilePath}", filePath);
            }
        }

        LoadPlugins([.. loadedFileNames]);
    }

    /// <inheritdoc />
    public ITradeFileLoader? GetLoaderForFile(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        return _activeLoaders.FirstOrDefault(l => l.SupportedExtensions.Contains(ext));
    }


    /// <summary>
    /// Loads assemblies using isolated <see cref="PluginLoadContext"/> instances and registers valid trade loaders.
    /// </summary>
    /// <param name="dllFiles">The array of assembly file paths to process.</param>
    private void LoadPlugins(string[] dllFiles)
    {
        foreach (var dllFile in dllFiles)
        {
            try
            {
                var loadContext = new PluginLoadContext(dllFile);
                var assembly = loadContext.LoadFromAssemblyName(new AssemblyName(Path.GetFileNameWithoutExtension(dllFile)));

                var loaderTypes = assembly.GetTypes()
                    .Where(t => typeof(ITradeFileLoader).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);

                foreach (var type in loaderTypes)
                {
                    if (Activator.CreateInstance(type) is ITradeFileLoader loader)
                    {
                        _activeLoaders.Add(loader);
                        _loadContexts.Add(loadContext);
                        _logger.LogInformation("Successfully loaded plugin: {LoaderName} from {Path}", loader.Name, dllFile);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load plugin assembly from path: {Path}", dllFile);
                continue;
            }
        }
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

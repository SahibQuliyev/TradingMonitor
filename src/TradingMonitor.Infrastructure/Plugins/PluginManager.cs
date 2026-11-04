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
    private readonly List<ITradeFileLoader> _activeLoaders = [];
    private readonly List<PluginLoadContext> _loadContexts = [];
    private readonly ILogger<PluginManager> _logger;

    public PluginManager(ILogger<PluginManager> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Scans the plugins directory and activates loaders allowed by the configuration.
    /// </summary>
    /// <param name="pluginsDirectory">The absolute or relative path to the plugins folder.</param>
    /// <param name="enabledLoaderNames">A collection of allowed loader names from the settings.</param>
    /// <param name="logger">The diagnostic logger instance.</param>
    public void InitializePlugins(string pluginsDirectory)
    {
        var dllFiles = Directory.GetFiles(pluginsDirectory, PluginSearchPattern, SearchOption.AllDirectories);

        LoadPlugins(dllFiles);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="dllFiles"></param>
    public void HandlePluginsLoading(string[] filePaths)
    {
        foreach (var filePath in filePaths)
        {
            try
            {
                var destinationFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, _);
                Directory.CreateDirectory(destinationFolder);

                var fileName = Path.GetFileName(filePath);
                var destinationPath = Path.Combine(destinationFolder, fileName);

                // Копируем выбранную DLL в рабочую папку плагинов (если её там еще нет)
                if (!File.Exists(destinationPath))
                {
                    File.Copy(filePath, destinationPath);
                }

                // Здесь можно вызвать метод вашего PluginManager для динамической до-загрузки 
                // или просто уведомить пользователя, что файл успешно добавлен
            }
            catch (Exception ex)
            {
                // Обработка ошибок (например, файл заблокирован или нет прав)
            }
        }
        LoadPlugins(fileNames);
    }


    private void LoadPlugins(string[] dllFiles)
    {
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

                        _activeLoaders.Add(loader);
                        _loadContexts.Add(loadContext);
                        _logger.LogInformation("Successfully loaded plugin: {LoaderName} from {Path}", loader.Name, dllPath);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load plugin assembly from path: {Path}", dllPath);
            }
        }
    }

    /// <summary>
    /// Returns a read-only collection of successfully loaded and active loaders.
    /// </summary>
    /// <returns>A list of active <see cref="ITradeFileLoader"/> implementations.</returns>
    public IReadOnlyCollection<ITradeFileLoader> GetActiveLoaders() => _activeLoaders.AsReadOnly();

    /// <summary>
    /// 
    /// </summary>
    /// <param name="filePath"></param>
    /// <returns>Specific ITradeFileLoader to parse input file format.</returns>
    public ITradeFileLoader? GetLoaderForFile(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        return _activeLoaders.FirstOrDefault(l => l.SupportedExtensions.Contains(ext));

    }
}

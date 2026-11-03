using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.Infrastructure.Plugins;

public static class PluginServiceCollectionExtensions
{
    public static IServiceCollection AddTradePlugins(this IServiceCollection services)
    {
        services.AddSingleton<IPluginManager, PluginManager>();

        var serviceProvider = services.BuildServiceProvider();
        var logger = serviceProvider.GetRequiredService<ILogger<PluginManager>>();
        var settings = serviceProvider.GetRequiredService<IOptions<PluginsSettings>>().Value;

        var pluginsDir = Path.Combine(AppContext.BaseDirectory, settings.DirectoryRelativePath);

        Directory.CreateDirectory(pluginsDir);

        var pluginManager = serviceProvider.GetRequiredService<IPluginManager>();
        pluginManager.InitializePlugins(pluginsDir, settings.AllowedLoaders);

        return services;
    }
}

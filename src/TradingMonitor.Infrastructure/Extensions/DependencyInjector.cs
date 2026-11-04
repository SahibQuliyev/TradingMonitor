using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TradingMonitor.Infrastructure.Plugins;
using TradingMonitor.Infrastructure.Services;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.Infrastructure.Extensions;

/// <summary>
/// Provides extension methods for registering application dependencies and configuration sections into the dependency injection container.
/// </summary>
public static class DependencyInjector
{
    /// <summary>
    /// Registers and binds application configuration sections to their corresponding options classes.
    /// </summary>
    /// <param name="services">The service collection to add the options to.</param>
    /// <param name="configuration">The application configuration instance containing the settings sections.</param>
    /// <returns>The updated service collection.</returns>
    public static IServiceCollection AddSettings(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DirectorySettings>(configuration.GetSection(DirectorySettings.SectionName));
        services.Configure<ProcessorSettings>(configuration.GetSection(ProcessorSettings.SectionName));
        services.Configure<MonitorSettings>(configuration.GetSection(MonitorSettings.SectionName));
        services.Configure<PluginsSettings>(configuration.GetSection(PluginsSettings.SectionName));

        return services;
    }

    /// <summary>
    /// Registers core application services, business processors, plugin managers, and background hosted services into the service collection.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <returns>The updated service collection.</returns>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<ITradeDirectoryProcessor, TradeDirectoryProcessor>();
        services.AddSingleton<IPluginManager, PluginManager>();
        services.AddHostedService(provider => provider.GetRequiredService<IPluginManager>());
        services.AddSingleton<SettingsService>();

        services.AddSingleton<BackgroundMonitorService>();
        services.AddHostedService(provider => provider.GetRequiredService<BackgroundMonitorService>());

        return services;
    }
}


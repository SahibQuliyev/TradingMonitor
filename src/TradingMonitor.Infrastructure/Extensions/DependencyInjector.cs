using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TradingMonitor.Domain.Interfaces;
using TradingMonitor.Infrastructure.Loaders;
using TradingMonitor.Infrastructure.Plugins;
using TradingMonitor.Infrastructure.Services;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.Infrastructure.Extensions;

public static class DependencyInjector
{
    public static IServiceCollection AddSettings(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DirectorySettings>(configuration.GetSection(DirectorySettings.SectionName));
        services.Configure<ProcessorSettings>(configuration.GetSection(ProcessorSettings.SectionName));
        services.Configure<MonitorSettings>(configuration.GetSection(MonitorSettings.SectionName));
        services.Configure<PluginsSettings>(configuration.GetSection(PluginsSettings.SectionName));

        return services;
    }

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<ITradeLoaderRegistry, TradeLoaderRegistry>();
        services.AddSingleton<ITradeDirectoryProcessor, TradeDirectoryProcessor>();
        services.AddSingleton<SettingsService>();

        return services;
    }

    public static IServiceCollection AddBackgroundServices(this IServiceCollection services)
    {
        services.AddSingleton<BackgroundMonitorService>();
        services.AddHostedService(provider => provider.GetRequiredService<BackgroundMonitorService>());

        return services;
    }

    public static IServiceCollection AddLoaders(this IServiceCollection services)
    {
        services.AddSingleton<IPluginManager, PluginManager>();

        services.AddSingleton<ITradeFileLoader, CsvTradeFileLoader>();
        services.AddSingleton<ITradeFileLoader, TxtTradeFileLoader>();
        services.AddSingleton<ITradeFileLoader, XmlTradeFileLoader>();

        return services;
    }
}


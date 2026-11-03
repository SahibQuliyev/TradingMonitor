using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TradingMonitor.Domain.Interfaces;
using TradingMonitor.Infrastructure.Loaders;
using TradingMonitor.Infrastructure.Plugins;
using TradingMonitor.Infrastructure.Services;
using TradingMonitor.Infrastructure.Settings;
using TradingMonitor.Infrastructure.SettingsService;
using TradingMonitor.UI.Logging;
using TradingMonitor.UI.ViewModels;

namespace TradingMonitor.UI.Extensions;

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

    public static IServiceCollection AddViewModels(this IServiceCollection services)
    {
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();
        services.AddSingleton<SettingsViewModel>();

        return services;
    }

    public static IServiceCollection AddLogging(this IServiceCollection services, UiLoggerProvider uiLoggerProvider)
    {
        services.AddLogging(loggingBuilder =>
        {
            loggingBuilder.ClearProviders();
            loggingBuilder.AddConsole();
            loggingBuilder.AddProvider(uiLoggerProvider);
        });

        services.AddSingleton(uiLoggerProvider); return services;
    }
}

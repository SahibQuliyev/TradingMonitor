using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TradingMonitor.Domain.Interfaces;
using TradingMonitor.Infrastructure.Loaders;
using TradingMonitor.Infrastructure.Plugins;
using TradingMonitor.Infrastructure.Services;
using TradingMonitor.Infrastructure.Settings;
using TradingMonitor.UI.Logging;
using TradingMonitor.UI.ViewModels;

namespace TradingMonitor.UI.Extensions;

public static class DependencyInjector
{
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

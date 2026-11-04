using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TradingMonitor.UI.Logging;
using TradingMonitor.UI.ViewModels;

namespace TradingMonitor.UI.Extensions;

/// <summary>
/// Provides extension methods for registering WPF ViewModels, windows, and custom logging providers into the dependency injection container.
/// </summary>
public static class DependencyInjector
{
    /// <summary>
    /// Registers application ViewModels and the main application window as singletons in the service collection.
    /// </summary>
    /// <param name="services">The service collection to add the view models and windows to.</param>
    /// <returns>The updated service collection.</returns>
    public static IServiceCollection AddViewModels(this IServiceCollection services)
    {
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();
        services.AddSingleton<SettingsViewModel>();

        return services;
    }

    /// <summary>
    /// Configures global application logging by clearing existing providers and registering both the console logger 
    /// and the custom UI logger provider.
    /// </summary>
    /// <param name="services">The service collection to configure logging for.</param>
    /// <param name="uiLoggerProvider">The UI logger provider instance used to bridge infrastructure logs into the WPF user interface.</param>
    /// <returns>The updated service collection.</returns>
    public static IServiceCollection AddLogging(this IServiceCollection services, UiLoggerProvider uiLoggerProvider)
    {
        services.AddLogging(loggingBuilder =>
        {
            loggingBuilder.ClearProviders();
            loggingBuilder.AddConsole();
            loggingBuilder.AddProvider(uiLoggerProvider);
        });

        services.AddSingleton(uiLoggerProvider);

        return services;
    }
}

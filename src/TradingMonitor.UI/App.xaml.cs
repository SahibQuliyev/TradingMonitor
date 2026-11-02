using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TradingMonitor.Domain.Interfaces;
using TradingMonitor.Infrastructure.Loaders;
using TradingMonitor.Infrastructure.Services;
using TradingMonitor.Infrastructure.Settings;
using TradingMonitor.UI.Logging;
using TradingMonitor.UI.ViewModels;

namespace TradingMonitor.UI;

/// <summary>
/// Interaction logic for App.xaml and the primary application entry point, 
/// managing the dependency injection container lifecycle and main window startup.
/// </summary>
public partial class App : Application
{
    private readonly IHost _host;

    /// <summary>
    /// Initializes a new instance of the <see cref="App"/> class and configures the generic host builder,
    /// dependency injection services, and background monitoring lifecycle.
    /// </summary>
    public App()
    {
        UiLoggerProvider uiLoggerProvider = new(Current.Dispatcher);

        _host = Host.CreateDefaultBuilder()
            .ConfigureServices((context, services) =>
            {
                // Configuration Settings
                services.Configure<DirectoryProcessorSettings>(
                    context.Configuration.GetSection(DirectoryProcessorSettings.SectionName));
                services.Configure<BackgroundMonitorSettings>(
                    context.Configuration.GetSection(BackgroundMonitorSettings.SectionName));

                // Application Services
                services.AddSingleton<ITradeLoaderRegistry, TradeLoaderRegistry>();
                services.AddSingleton<ITradeDirectoryProcessor, TradeDirectoryProcessor>();

                // Background Service
                services.AddSingleton<DirectoryMonitorService>();
                services.AddHostedService(provider => provider.GetRequiredService<DirectoryMonitorService>());

                // Loaders
                services.AddSingleton<ITradeFileLoader, CsvTradeFileLoader>();
                services.AddSingleton<ITradeFileLoader, TxtTradeFileLoader>();
                services.AddSingleton<ITradeFileLoader, XmlTradeFileLoader>();

                // UI Components
                services.AddSingleton<MainViewModel>();
                services.AddSingleton<MainWindow>();

                // Logging
                services.AddLogging(loggingBuilder =>
                {
                    loggingBuilder.ClearProviders();
                    loggingBuilder.AddConsole();
                    loggingBuilder.AddProvider(uiLoggerProvider);
                });

                services.AddSingleton(uiLoggerProvider);
            })
            .Build();
    }

    /// <summary>
    /// Handles the application startup event, starting the host background services 
    /// and displaying the main application window with its data context.
    /// </summary>
    /// <param name="e">An <see cref="StartupEventArgs"/> that contains the startup arguments.</param>
    protected override async void OnStartup(StartupEventArgs e)
    {
        await _host.StartAsync();

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.DataContext = _host.Services.GetRequiredService<MainViewModel>();
        mainWindow.Show();

        base.OnStartup(e);
    }

    /// <summary>
    /// Handles the application exit event, gracefully stopping the host and releasing all allocated resources.
    /// </summary>
    /// <param name="e">An <see cref="ExitEventArgs"/> that contains the exit arguments.</param>
    protected override async void OnExit(ExitEventArgs e)
    {
        await _host.StopAsync();
        _host.Dispose();
        base.OnExit(e);
    }
}

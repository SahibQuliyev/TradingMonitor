using System.IO;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using TradingMonitor.Infrastructure.Plugins;
using TradingMonitor.Infrastructure.Settings;
using TradingMonitor.UI.Extensions;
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
                var configuration = context.Configuration.ConfigureDefaultSettings();

                services.AddSettings(configuration)
                        .AddApplicationServices()
                        .AddBackgroundServices()
                        .AddLoaders()
                        .AddViewModels()
                        .AddLogging(uiLoggerProvider);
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

        var pluginsSettings = _host.Services.GetRequiredService<IOptions<PluginsSettings>>().Value;

        var pluginManager = _host.Services.GetRequiredService<IPluginManager>();
        var pluginsDir = Path.Combine(AppContext.BaseDirectory, pluginsSettings.DirectoryRelativePath);
        var enabledLoaders = pluginsSettings.AllowedLoaders;

        pluginManager.InitializePlugins(pluginsDir, enabledLoaders);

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

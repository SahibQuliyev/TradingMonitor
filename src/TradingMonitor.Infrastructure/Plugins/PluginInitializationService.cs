using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.Infrastructure.Plugins;

public class PluginInitializationService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;

    public PluginInitializationService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {

        var settings = _serviceProvider.GetRequiredService<IOptions<PluginsSettings>>().Value;

        var pluginsDir = Path.Combine(AppContext.BaseDirectory, settings.DirectoryRelativePath);

        Directory.CreateDirectory(pluginsDir);

        var pluginManager = _serviceProvider.GetRequiredService<IPluginManager>();
        pluginManager.InitializePlugins(pluginsDir);

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

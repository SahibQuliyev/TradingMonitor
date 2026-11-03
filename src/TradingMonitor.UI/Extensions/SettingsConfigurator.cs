using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TradingMonitor.Infrastructure.Services;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.UI.Extensions;

public static class SettingsConfigurator
{
    public static IConfiguration ConfigureDefaultSettings(this IConfiguration configuration)
    {
        var userSettingsPath = SettingsPathProvider.GetUserSettingsPath();

        var defaultDirectoryPath = configuration.GetSection(DirectorySettings.SectionName)
            .GetValue<string>(nameof(DirectorySettings.DirectoryPath));
        var defaultPollingInterval = configuration.GetSection(MonitorSettings.SectionName)
            .GetValue<int>(nameof(MonitorSettings.PollingIntervalSeconds));

        DefaultSettings.DirectoryPath = defaultDirectoryPath is null ? DefaultSettings.DirectoryPath : defaultDirectoryPath;
        DefaultSettings.PollingIntervalSeconds = defaultPollingInterval;

        return new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile(userSettingsPath, optional: true, reloadOnChange: true)
            .Build();
    }
}

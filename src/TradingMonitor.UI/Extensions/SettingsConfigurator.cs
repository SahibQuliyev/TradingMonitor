using Microsoft.Extensions.Configuration;
using TradingMonitor.Infrastructure.Settings;
using TradingMonitor.Infrastructure.SettingsService;

namespace TradingMonitor.UI.Extensions;

public static class SettingsConfigurator
{
    public static IConfiguration ConfigureDefaultSettings(this IConfiguration configuration)
    {
        var userSettingsPath = SettingsPathProvider.GetUserSettingsPath();

        var defaultDirectoryPath = configuration.GetSection(DirectorySettings.SectionName).GetValue<string>("DirectoryPath");
        var defaultPollingInterval = configuration.GetSection(MonitorSettings.SectionName).GetValue<int>("PollingIntervalSeconds");

        DefaultSettings.DirectoryPath = defaultDirectoryPath is null ? DefaultSettings.DirectoryPath : defaultDirectoryPath;
        DefaultSettings.PollingIntervalSeconds = defaultPollingInterval < 1 || defaultPollingInterval > 3600 ? DefaultSettings.PollingIntervalSeconds : defaultPollingInterval;

        return new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile(userSettingsPath, optional: true, reloadOnChange: true)
            .Build();
    }
}

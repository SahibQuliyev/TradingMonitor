using Microsoft.Extensions.Configuration;
using TradingMonitor.Infrastructure.Services;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.UI.Extensions;

/// <summary>
/// Provides extension methods for initializing fallback default settings and building 
/// a composite configuration pipeline with support for user settings overrides and live file reloading.
/// </summary>
public static class SettingsConfigurator
{
    /// <summary>
    /// Reads initial values from the provided configuration, updates <see cref="DefaultSettings"/> fallback values, 
    /// and constructs a new configuration root combining base settings and user-specific configuration files.
    /// </summary>
    /// <param name="configuration">The initial application configuration instance.</param>
    /// <returns>A built <see cref="IConfiguration"/> instance supporting change tracking and user overrides.</returns>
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

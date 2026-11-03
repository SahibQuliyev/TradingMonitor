namespace TradingMonitor.Infrastructure.SettingsService;

/// <summary>
/// Provides centralized file system paths for application configuration and user settings.
/// </summary>
public static class SettingsPathProvider
{
    /// <summary>
    /// Gets the absolute file path to the user-specific settings JSON file stored in the AppData directory.
    /// </summary>
    /// <returns>The full file path to <c>usersettings.json</c>.</returns>
    public static string GetUserSettingsPath()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TradingMonitor",
            "usersettings.json"
        );
    }
}

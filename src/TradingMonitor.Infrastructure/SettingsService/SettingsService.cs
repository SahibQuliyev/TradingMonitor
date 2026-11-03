using System.Text.Json;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.Infrastructure.SettingsService;

/// <summary>
/// Provides functionality for managing, loading, and saving user application settings.
/// </summary>
public class SettingsService
{
    private readonly string _settingsPath = SettingsPathProvider.GetUserSettingsPath();

    /// <summary>
    /// Saves the specified background monitor and directory processor options to the user settings file.
    /// </summary>
    /// <param name="monitorOptions">The background monitor options to save.</param>
    /// <param name="processorOptions">The directory processor options to save.</param>
    public void SaveSettings(DirectorySettings directorySettings, MonitorSettings monitorSettings)
    {
        var directory = Path.GetDirectoryName(_settingsPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var rootData = new
        {
            DirectorySettings = directorySettings,
            BackgroundMonitor = monitorSettings
        };

        var json = JsonSerializer.Serialize(rootData, new JsonSerializerOptions { WriteIndented = true });

        var tempPath = _settingsPath + ".tmp";
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, _settingsPath, overwrite: true);
    }
}

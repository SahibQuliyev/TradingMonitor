namespace TradingMonitor.Infrastructure.Settings;

/// <summary>
/// Represents configuration settings for discovering and loading third-party plugin assemblies.
/// </summary>
public class PluginsSettings
{
    /// <summary>
    /// The configuration section name used in <c>appsettings.json</c>.
    /// </summary>
    public const string SectionName = "PluginsSettings";

    /// <summary>
    /// Gets or sets the relative directory path where plugin DLLs are stored. 
    /// Default is <c>"Plugins"</c>.
    /// </summary>
    public string DirectoryRelativePath { get; set; } = "Plugins";
}

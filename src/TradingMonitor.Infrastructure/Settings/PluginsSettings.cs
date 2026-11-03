namespace TradingMonitor.Infrastructure.Settings;

public class PluginsSettings
{
    public const string SectionName = "PluginsSettings";
    public string DirectoryRelativePath { get; set; } = "Plugins";
    public string[] AllowedLoaders { get; set; } = [];
}

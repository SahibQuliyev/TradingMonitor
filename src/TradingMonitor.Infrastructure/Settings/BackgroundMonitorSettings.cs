namespace TradingMonitor.Infrastructure.Settings;

/// <summary>
/// Configuration options for the directory monitor background service.
/// </summary>
public class BackgroundMonitorSettings
{
    /// <summary>
    /// Identifies section name in the options configuration file for the background monitor service.
    /// </summary>
    public const string SectionName = "BackgroundMonitor";

    /// <summary>
    /// Gets or sets the interval in seconds between directory polling cycles.
    /// Default is 5 seconds.
    /// </summary>
    public int PollingIntervalSeconds { get; set; } = 5;
}

namespace TradingMonitor.Infrastructure.Settings;

/// <summary>
/// Provides default fallback values for core application paths and monitoring parameters 
/// when configuration sections are missing or uninitialized.
/// </summary>
public static class DefaultSettings
{
    /// <summary>
    /// Gets or sets the default root directory path monitored for trade files. 
    /// Default is <c>"C:\TradingInput"</c>.
    /// </summary>
    public static string DirectoryPath { get; set; } = "C:\\TradingInput";

    /// <summary>
    /// Gets or sets the default background polling interval in seconds. 
    /// Default is <c>5</c> seconds.
    /// </summary>
    public static int PollingIntervalSeconds { get; set; } = 5;
}

namespace TradingMonitor.Infrastructure.Settings;

/// <summary>
/// Configuration options for the directory definition.
/// </summary>
public class DirectorySettings
{
    /// <summary>
    /// Identifies section name in the options configuration file for the directory settings.
    /// </summary>
    public const string SectionName = "DirectorySettings";
    /// <summary>
    /// Gets or sets the target directory path to monitor for trade data files.
    /// Default is "C:\\TradingInput".
    /// </summary>
    public string DirectoryPath { get; set; } = "C:\\TradingInput";
}

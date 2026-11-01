namespace TradingMonitor.Infrastructure.Settings;

/// <summary>
/// Configuration options for the directory processor service.
/// </summary>
public class DirectoryProcessorSettings
{
    /// <summary>
    /// Identifies section name in the options configuration file for the directory processor service.
    /// </summary>
    public const string SectionName = "DirectoryProcessor";

    /// <summary>
    /// Gets or sets the target directory path to monitor for incoming trade data files.
    /// Default is "TradingInput".
    /// </summary>
    public string InputDirectory { get; set; } = "TradingInput";

    /// <summary>
    /// Gets or sets the target directory path for files that repeatedly fail validation or extraction.
    /// Default is "Quarantine".
    /// </summary>
    public string QuarantineDirectory { get; set; } = "Quarantine";

    /// <summary>
    /// Gets or sets the maximum number of retry attempts when a file is locked or busy.
    /// Default is 5 attempts.
    /// </summary>
    public int MaxFileAccessRetries { get; set; } = 5;

    /// <summary>
    /// Gets or sets the delay in milliseconds between file access retry attempts.
    /// Default is 200 milliseconds.
    /// </summary>
    public int FileAccessRetryDelayMs { get; set; } = 200;

    /// <summary>
    /// Gets or sets the maximum number of extraction attempts for files that yield no trade items 
    /// before they are permanently skipped or quarantined.
    /// Default is 3 attempts.
    /// </summary>
    public int MaxTradeItemExtractionAttempts { get; set; } = 3;
}

using Microsoft.Extensions.Logging;

namespace TradingMonitor.UI.Logging;

/// <summary>
/// Represents a single log entry displayed in the UI console panel.
/// </summary>
public record LogEntry(DateTime Timestamp, LogLevel Level, string Message);

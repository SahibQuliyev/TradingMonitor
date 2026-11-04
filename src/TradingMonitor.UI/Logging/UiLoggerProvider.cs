using System.Collections.ObjectModel;
using System.Windows.Threading;
using Microsoft.Extensions.Logging;

namespace TradingMonitor.UI.Logging;

/// <summary>
/// A custom logger provider that routes framework and application logs into a thread-safe 
/// observable collection for WPF UI binding.
/// </summary>
public class UiLoggerProvider : ILoggerProvider
{
    private readonly Dispatcher _dispatcher;

    /// <summary>
    /// Gets the observable collection containing all captured log entries, synchronized with the UI thread.
    /// </summary>
    public ObservableCollection<LogEntry> Logs { get; } = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="UiLoggerProvider"/> class.
    /// </summary>
    /// <param name="dispatcher">The UI thread dispatcher used to marshal log additions safely.</param>
    public UiLoggerProvider(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    /// <summary>
    /// Creates a new logger instance for the specified category.
    /// </summary>
    /// <param name="categoryName">The category name for messages produced by the logger.</param>
    /// <returns>An instance of <see cref="ILogger"/>.</returns>
    public ILogger CreateLogger(string categoryName) => new UiLogger(_dispatcher, Logs);

    /// <summary>
    /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
    /// </summary>
    public void Dispose() { }

    /// <summary>
    /// A custom logger implementation that formats log messages and dispatches them 
    /// to the UI-bound observable collection, maintaining a maximum capacity limit.
    /// </summary>
    private class UiLogger : ILogger
    {
        private readonly Dispatcher _dispatcher;
        private readonly ObservableCollection<LogEntry> _logs;

        /// <summary>
        /// Initializes a new instance of the <see cref="UiLogger"/> class.
        /// </summary>
        /// <param name="dispatcher">The UI thread dispatcher.</param>
        /// <param name="logs">The target observable collection of log entries.</param>
        public UiLogger(Dispatcher dispatcher, ObservableCollection<LogEntry> logs)
        {
            _dispatcher = dispatcher;
            _logs = logs;
        }

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => true;

        /// <inheritdoc />
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var message = formatter(state, exception);
            if (exception != null)
            {
                message += $" | Error: {exception.Message}";
            }

            var entry = new LogEntry(DateTime.Now, logLevel, message);

            _dispatcher.Invoke(() =>
            {
                _logs.Add(entry);
                if (_logs.Count > 200) _logs.RemoveAt(0);
            });
        }
    }
}

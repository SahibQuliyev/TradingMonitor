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
    public ObservableCollection<LogEntry> Logs { get; } = [];

    public UiLoggerProvider(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public ILogger CreateLogger(string categoryName) => new UiLogger(_dispatcher, Logs);

    public void Dispose() { }

    private class UiLogger : ILogger
    {
        private readonly Dispatcher _dispatcher;
        private readonly ObservableCollection<LogEntry> _logs;

        public UiLogger(Dispatcher dispatcher, ObservableCollection<LogEntry> logs)
        {
            _dispatcher = dispatcher;
            _logs = logs;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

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

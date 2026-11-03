using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TradingMonitor.Domain.Models;
using TradingMonitor.Infrastructure.Services;
using TradingMonitor.UI.Logging;

namespace TradingMonitor.UI.ViewModels;

/// <summary>
/// Represents the view model for the main window, exposing observable trade collections,
/// processing state flags, and manual directory scanning commands.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly Dispatcher _dispatcher;
    private readonly UiLoggerProvider _loggerProvider;

    [ObservableProperty]
    public partial bool IsSettingsOpen { get; set; }

    [ObservableProperty]
    public partial SettingsViewModel SettingsViewModel { get; set; }

    /// <summary>
    /// Gets the collection of log entries intercepted by the UI logger provider, 
    /// formatted for direct binding to the UI console panel.
    /// </summary>
    public ObservableCollection<LogEntry> Logs => _loggerProvider.Logs;

    /// <summary>
    /// Gets or sets a value indicating whether a file processing operation is currently underway.
    /// </summary>
    [ObservableProperty]
    public partial bool IsProcessing { get; set; }

    /// <summary>
    /// Gets the observable collection of trade items displayed in the UI data grid.
    /// </summary>
    public ObservableCollection<TradeItem> Trades { get; } = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="MainViewModel"/> class.
    /// </summary>
    /// <param name="monitorService">The trade directory monitor background service.</param>
    /// /// <param name="settingsViewModel">The settings view model instance.</param>
    /// <param name="loggerProvider">The UI logger provider.</param>
    public MainViewModel(BackgroundMonitorService monitorService, SettingsViewModel settingsViewModel, UiLoggerProvider loggerProvider)
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
        SettingsViewModel = settingsViewModel;
        _loggerProvider = loggerProvider;

        monitorService.FilesLoaded += OnFilesLoaded;
        SettingsViewModel.OnSettingsSaved += (sender, e) => IsSettingsOpen = false;
    }

    /// <summary>
    /// Handles the files loaded event raised by the processor, marshalling the items 
    /// onto the UI thread and appending them to the observable collection.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="newItems">The collection of newly loaded trade items.</param>
    private void OnFilesLoaded(object? sender, IReadOnlyCollection<TradeItem> newItems)
    {
        _dispatcher.Invoke(() =>
        {
            foreach (var item in newItems)
            {
                Trades.Add(item);
            }
        });
    }

    /// <summary>
    /// Toggles the visibility of the settings flyout panel.
    /// </summary>
    [RelayCommand]
    private void ToggleSettings()
    {
        IsSettingsOpen = !IsSettingsOpen;
    }
}

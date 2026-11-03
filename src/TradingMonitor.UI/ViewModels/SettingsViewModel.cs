using System.ComponentModel.DataAnnotations;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Options;
using Microsoft.Win32;
using TradingMonitor.Infrastructure.Settings;
using TradingMonitor.Infrastructure.SettingsService;

namespace TradingMonitor.UI.ViewModels;

/// <summary>
/// Represents the view model responsible for managing, validating, and persisting user application settings.
/// </summary>
public partial class SettingsViewModel : ObservableValidator
{
    private readonly SettingsService _settingsService;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Range(1, 3600, ErrorMessage = "Polling interval must be between 1 and 3600 seconds.")]
    public partial int PollingIntervalSeconds { get; set; }

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Input directory path cannot be empty.")]
    public partial string InputDirectory { get; set; } = string.Empty;

    public event EventHandler? OnSettingsSaved;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsViewModel"/> class.
    /// </summary>
    /// <param name="settingsService">The settings persistence service.</param>
    /// <param name="monitorSettings">The initial background monitor options.</param>
    /// <param name="directorySettings">The initial directory options.</param>
    public SettingsViewModel(
        SettingsService settingsService,
        IOptions<MonitorSettings> monitorSettings,
        IOptions<DirectorySettings> directorySettings)
    {
        _settingsService = settingsService;
        PollingIntervalSeconds = monitorSettings.Value.PollingIntervalSeconds;
        InputDirectory = directorySettings.Value.DirectoryPath;

        ValidateAllProperties();
    }

    /// <summary>
    /// Gets a command that validates and saves the current settings to disk.
    /// </summary>
    [RelayCommand]
    private void SaveSettings()
    {
        ValidateAllProperties();

        if (HasErrors)
        {
            return;
        }

        var directorySettings = new DirectorySettings
        {
            DirectoryPath = InputDirectory
        };

        var monitorSettings = new MonitorSettings
        {
            PollingIntervalSeconds = PollingIntervalSeconds
        };

        _settingsService.SaveSettings(directorySettings, monitorSettings);
        OnSettingsSaved?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Gets a command that sets the settings to their default values as defined in the appsettings.json configuration file.
    /// </summary>
    [RelayCommand]
    private void SetDefaultSettings()
    {
        InputDirectory = DefaultSettings.DirectoryPath;
        PollingIntervalSeconds = DefaultSettings.PollingIntervalSeconds;

        ClearErrors();
    }

    /// <summary>
    /// Opens a folder selection dialog to choose the input directory.
    /// </summary>
    [RelayCommand]
    private void BrowseFolder()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select Input Directory",
            InitialDirectory = Directory.Exists(InputDirectory) ? InputDirectory : AppContext.BaseDirectory
        };

        if (dialog.ShowDialog() == true)
        {
            InputDirectory = dialog.FolderName;
            ValidateProperty(InputDirectory, nameof(InputDirectory));
        }
    }
}

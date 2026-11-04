using FluentAssertions;
using TradingMonitor.Infrastructure.Services;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.Infrastructure.Tests;

public class SettingsServiceTests : IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly string _settingsPath;

    public SettingsServiceTests()
    {
        _settingsService = new SettingsService();
        _settingsPath = SettingsPathProvider.GetUserSettingsPath();
    }

    [Fact]
    public void SaveSettings_Should_CreateFileAndSerializeData()
    {
        // Arrange
        var directorySettings = new DirectorySettings { DirectoryPath = "C:\\TestTradingInput" };
        var monitorSettings = new MonitorSettings { PollingIntervalSeconds = 10 };

        // Act
        _settingsService.SaveSettings(directorySettings, monitorSettings);

        // Assert
        File.Exists(_settingsPath).Should().BeTrue();
        var content = File.ReadAllText(_settingsPath);
        content.Should().Contain("C:\\\\TestTradingInput");
        content.Should().Contain("10");
    }

    [Fact]
    public void SaveSettings_Should_OverwriteExistingFileAtomically()
    {
        // Arrange
        var initialDirectorySettings = new DirectorySettings { DirectoryPath = "C:\\OldPath" };
        var initialMonitorSettings = new MonitorSettings { PollingIntervalSeconds = 5 };
        _settingsService.SaveSettings(initialDirectorySettings, initialMonitorSettings);

        var newDirectorySettings = new DirectorySettings { DirectoryPath = "C:\\NewPath" };
        var newMonitorSettings = new MonitorSettings { PollingIntervalSeconds = 20 };

        // Act
        _settingsService.SaveSettings(newDirectorySettings, newMonitorSettings);

        // Assert
        File.Exists(_settingsPath).Should().BeTrue();
        var content = File.ReadAllText(_settingsPath);
        content.Should().Contain("C:\\\\NewPath");
        content.Should().NotContain("C:\\OldPath");
    }

    public void Dispose()
    {
        if (File.Exists(_settingsPath))
        {
            try { File.Delete(_settingsPath); } catch { }
        }
    }
}

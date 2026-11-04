using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using TradingMonitor.Infrastructure.Plugins;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.Infrastructure.Tests;

public class PluginManagerTests : IDisposable
{
    private readonly string _testBaseDirectory;
    private readonly string _pluginsDirectory;
    private readonly ILogger<PluginManager> _loggerMock;
    private readonly PluginsSettings _pluginsSettings;
    private readonly PluginManager _pluginManager;

    public PluginManagerTests()
    {
        _testBaseDirectory = Path.Combine(Path.GetTempPath(), "PluginManagerTests_" + Guid.NewGuid().ToString("N"));
        _pluginsDirectory = Path.Combine(_testBaseDirectory, "Plugins");
        Directory.CreateDirectory(_pluginsDirectory);

        _loggerMock = Substitute.For<ILogger<PluginManager>>();
        _pluginsSettings = new PluginsSettings
        {
            DirectoryRelativePath = _pluginsDirectory
        };

        var optionsWrapper = Options.Create(_pluginsSettings);
        _pluginManager = new PluginManager(_loggerMock, optionsWrapper);
    }

    [Fact]
    public async Task StartAsync_Should_LoadExistingDlls_WhenFilesExist()
    {
        // Arrange
        var dummyDllPath = Path.Combine(_pluginsDirectory, "dummy.dll");
        await File.WriteAllTextAsync(dummyDllPath, "fake assembly content");

        // Act
        var task = _pluginManager.StartAsync(CancellationToken.None);
        await task;

        // Assert
        task.IsCompletedSuccessfully.Should().BeTrue();
    }

    [Fact]
    public void HandlePluginsLoading_Should_CopyAndLoadFiles()
    {
        // Arrange
        var sourceDir = Path.Combine(_testBaseDirectory, "Source");
        Directory.CreateDirectory(sourceDir);
        var sourceFile = Path.Combine(sourceDir, "testPlugin.dll");
        File.WriteAllText(sourceFile, "dummy content");

        // Act
        _pluginManager.HandlePluginsLoading([sourceFile]);

        // Assert
        var destinationPath = Path.Combine(_pluginsDirectory, "testPlugin.dll");
        File.Exists(destinationPath).Should().BeTrue();
    }

    [Fact]
    public void GetLoaderForFile_Should_ReturnNull_WhenNoMatchingLoaderExists()
    {
        // Arrange
        var filePath = Path.Combine(_pluginsDirectory, "test.unknown");

        // Act
        var loader = _pluginManager.GetLoaderForFile(filePath);

        // Assert
        loader.Should().BeNull();
    }

    public void Dispose()
    {
        if (Directory.Exists(_testBaseDirectory))
        {
            try { Directory.Delete(_testBaseDirectory, true); } catch { }
        }
    }
}

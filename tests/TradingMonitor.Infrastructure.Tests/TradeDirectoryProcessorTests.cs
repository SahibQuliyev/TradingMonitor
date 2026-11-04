using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using TradingMonitor.Domain.Interfaces;
using TradingMonitor.Domain.Models;
using TradingMonitor.Infrastructure.Plugins;
using TradingMonitor.Infrastructure.Services;
using TradingMonitor.Infrastructure.Settings;
using TradingMonitor.Infrastructure.Tests.Builders;

namespace TradingMonitor.Infrastructure.Tests;

public class TradeDirectoryProcessorTests : IDisposable
{
    private readonly string _testBaseDirectory;
    private readonly string _unprocessedDirectory;
    private readonly string _quarantineDirectory;
    private readonly string _processedDirectory;

    private readonly ILogger<TradeDirectoryProcessor> _loggerMock;
    private readonly IPluginManager _pluginManagerMock;
    private readonly ITradeFileLoader _loaderMock;

    private readonly DirectorySettings _directorySettings;
    private readonly ProcessorSettings _processorSettings;
    private readonly TradeDirectoryProcessor _processor;

    public TradeDirectoryProcessorTests()
    {
        _testBaseDirectory = Path.Combine(Path.GetTempPath(), "TradingMonitorTests_" + Guid.NewGuid().ToString("N"));
        _unprocessedDirectory = Path.Combine(_testBaseDirectory, "Unprocessed");
        _quarantineDirectory = Path.Combine(_testBaseDirectory, "Quarantine");
        _processedDirectory = Path.Combine(_testBaseDirectory, "Processed");

        Directory.CreateDirectory(_unprocessedDirectory);
        Directory.CreateDirectory(_quarantineDirectory);
        Directory.CreateDirectory(_processedDirectory);

        _loggerMock = Substitute.For<ILogger<TradeDirectoryProcessor>>();
        _pluginManagerMock = Substitute.For<IPluginManager>();
        _loaderMock = Substitute.For<ITradeFileLoader>();

        _directorySettings = new DirectorySettings
        {
            DirectoryPath = _testBaseDirectory
        };

        _processorSettings = new ProcessorSettings
        {
            MaxFileAccessRetries = 1,
            FileAccessRetryDelayMs = 10,
            MaxTradeItemExtractionAttempts = 2
        };

        var directorySettingsMonitor = Substitute.For<IOptionsMonitor<DirectorySettings>>();
        directorySettingsMonitor.CurrentValue.Returns(_directorySettings);

        var processorSettingsWrapper = Options.Create(_processorSettings);

        _processor = new TradeDirectoryProcessor(
            _loggerMock,
            _pluginManagerMock,
            directorySettingsMonitor,
            processorSettingsWrapper);
    }

    [Fact]
    public async Task ProcessFilesAsync_Should_LoadItems_And_TriggerEvent_When_ValidFileExists()
    {
        // Arrange
        var filePath = Path.Combine(_unprocessedDirectory, "trades.csv");
        await File.WriteAllTextAsync(filePath, "mock-data");

        var expectedItem = new TradeItemBuilder().Build();
        _loaderMock.SupportedExtensions.Returns([".csv"]);
        _loaderMock.LoadAsync(filePath, Arg.Any<CancellationToken>()).Returns([expectedItem]);

        _pluginManagerMock.GetLoaderForFile(filePath).Returns(_loaderMock);

        IReadOnlyCollection<TradeItem>? capturedItems = null;
        _processor.FilesLoaded += (_, items) => capturedItems = items;

        // Act
        await _processor.ProcessFilesAsync(CancellationToken.None);

        // Assert
        capturedItems.Should().NotBeNull();
        capturedItems.Should().HaveCount(1);
        File.Exists(filePath).Should().BeFalse();
        File.Exists(Path.Combine(_processedDirectory, "trades.csv")).Should().BeTrue();
    }

    [Fact]
    public async Task ProcessFilesAsync_Should_MoveFileToQuarantine_When_ExtractionFailsMaxAttempts()
    {
        // Arrange
        var filePath = Path.Combine(_unprocessedDirectory, "bad_trades.csv");
        await File.WriteAllTextAsync(filePath, "empty-or-invalid");

        _loaderMock.SupportedExtensions.Returns([".csv"]);
        _loaderMock.LoadAsync(filePath, Arg.Any<CancellationToken>()).Returns(Array.Empty<TradeItem>());

        _pluginManagerMock.GetLoaderForFile(filePath).Returns(_loaderMock);

        // Act
        await _processor.ProcessFilesAsync(CancellationToken.None);
        File.Exists(filePath).Should().BeTrue("File should still be in unprocessed directory on first failure");

        await _processor.ProcessFilesAsync(CancellationToken.None);

        // Assert
        File.Exists(filePath).Should().BeFalse("File should be moved from the unprocessed directory after max attempts");
        var quarantinedFiles = Directory.GetFiles(_quarantineDirectory);
        quarantinedFiles.Should().ContainSingle(f => f.Contains("bad_trades.csv"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_testBaseDirectory))
        {
            try { Directory.Delete(_testBaseDirectory, true); } catch { }
        }
    }
}

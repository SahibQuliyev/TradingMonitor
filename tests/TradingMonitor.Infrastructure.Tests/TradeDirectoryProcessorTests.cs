using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using TradingMonitor.Domain.Interfaces;
using TradingMonitor.Domain.Models;
using TradingMonitor.Infrastructure.Services;
using TradingMonitor.Infrastructure.Settings;
using TradingMonitor.Infrastructure.Tests.Builders;

namespace TradingMonitor.Infrastructure.Tests;

public class TradeDirectoryProcessorTests : IDisposable
{
    private readonly string _testBaseDirectory;
    private readonly string _inputDirectory;
    private readonly string _quarantineDirectory;

    private readonly ILogger<TradeDirectoryProcessor> _loggerMock;
    private readonly ITradeLoaderRegistry _loaderRegistryMock;
    private readonly ITradeFileLoader _loaderMock;
    private readonly DirectoryProcessorSettings _options;

    public TradeDirectoryProcessorTests()
    {
        _testBaseDirectory = Path.Combine(Path.GetTempPath(), "TradingMonitorTests_" + Guid.NewGuid().ToString("N"));
        _inputDirectory = Path.Combine(_testBaseDirectory, "Input");
        _quarantineDirectory = Path.Combine(_testBaseDirectory, "Quarantine");

        Directory.CreateDirectory(_inputDirectory);
        Directory.CreateDirectory(_quarantineDirectory);

        _loggerMock = Substitute.For<ILogger<TradeDirectoryProcessor>>();
        _loaderRegistryMock = Substitute.For<ITradeLoaderRegistry>();
        _loaderMock = Substitute.For<ITradeFileLoader>();

        _options = new DirectoryProcessorSettings
        {
            InputDirectory = _inputDirectory,
            QuarantineDirectory = _quarantineDirectory,
            MaxFileAccessRetries = 1,
            FileAccessRetryDelayMs = 10,
            MaxTradeItemExtractionAttempts = 2
        };
    }

    [Fact]
    public async Task ProcessFilesAsync_Should_LoadItems_And_TriggerEvent_When_ValidFileExists()
    {
        // Arrange
        var filePath = Path.Combine(_inputDirectory, "trades.csv");
        await File.WriteAllTextAsync(filePath, "mock-data");

        _loaderRegistryMock.GetLoaderForFile(filePath).Returns(_loaderMock);

        var mockTradeItem = new TradeItemBuilder().Build();
        var expectedItems = new List<TradeItem> { mockTradeItem };

        _loaderMock.LoadAsync(filePath, Arg.Any<CancellationToken>()).Returns(expectedItems);

        var optionsWrapper = Options.Create(_options);
        var processor = new TradeDirectoryProcessor(_loggerMock, _loaderRegistryMock, optionsWrapper);

        IReadOnlyCollection<TradeItem>? capturedItems = null;
        processor.FilesLoaded += (_, items) => capturedItems = items;

        // Act
        await processor.ProcessFilesAsync(CancellationToken.None);

        // Assert
        capturedItems.Should().NotBeNull();
        capturedItems.Should().BeEquivalentTo(expectedItems);
    }

    [Fact]
    public async Task ProcessFilesAsync_Should_MoveFileToQuarantine_When_ExtractionFailsMaxAttempts()
    {
        // Arrange
        var filePath = Path.Combine(_inputDirectory, "bad_trades.csv");
        await File.WriteAllTextAsync(filePath, "empty-or-invalid");

        _loaderRegistryMock.GetLoaderForFile(filePath).Returns(_loaderMock);
        _loaderMock.LoadAsync(filePath, Arg.Any<CancellationToken>()).Returns([]);

        var optionsWrapper = Options.Create(_options);
        var processor = new TradeDirectoryProcessor(_loggerMock, _loaderRegistryMock, optionsWrapper);

        // Act
        await processor.ProcessFilesAsync(CancellationToken.None);
        // Second attempt to trigger the max extraction attempts
        await processor.ProcessFilesAsync(CancellationToken.None);

        // Assert
        File.Exists(filePath).Should().BeFalse("File should be moved from the input directory");

        var quarantinedFiles = Directory.GetFiles(_quarantineDirectory);
        quarantinedFiles.Should().ContainSingle(f => f.Contains("bad_trades.csv"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_testBaseDirectory))
        {
            Directory.Delete(_testBaseDirectory, true);
        }
    }
}

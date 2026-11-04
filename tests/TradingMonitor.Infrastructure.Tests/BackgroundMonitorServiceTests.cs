using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using TradingMonitor.Infrastructure.Services;
using TradingMonitor.Infrastructure.Settings;

namespace TradingMonitor.Infrastructure.Tests;

public class BackgroundMonitorServiceTests
{
    private readonly ILogger<BackgroundMonitorService> _loggerMock;
    private readonly ITradeDirectoryProcessor _processorMock;
    private readonly MonitorSettings _monitorSettings;
    private readonly IOptionsMonitor<MonitorSettings> _optionsMonitorMock;
    private readonly BackgroundMonitorService _service;

    public BackgroundMonitorServiceTests()
    {
        _loggerMock = Substitute.For<ILogger<BackgroundMonitorService>>();
        _processorMock = Substitute.For<ITradeDirectoryProcessor>();

        _monitorSettings = new MonitorSettings
        {
            PollingIntervalSeconds = 1
        };

        _optionsMonitorMock = Substitute.For<IOptionsMonitor<MonitorSettings>>();
        _optionsMonitorMock.CurrentValue.Returns(_monitorSettings);

        _service = new BackgroundMonitorService(_loggerMock, _processorMock, _optionsMonitorMock);
    }

    [Fact]
    public async Task ExecuteAsync_Should_CallProcessFilesAsync_Periodically()
    {
        // Arrange
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(1500));

        // Act
        await _service.StartAsync(cts.Token);
        await Task.Delay(1200);

        // Assert
        await _processorMock.Received().ProcessFilesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Constructor_Should_SubscribeToOptionsChange()
    {
        // Arrange
        Action<MonitorSettings, string?>? changeCallback = null;

        _optionsMonitorMock
            .When(x => x.OnChange(Arg.Any<Action<MonitorSettings, string?>>()))
            .Do(ci => changeCallback = ci.Arg<Action<MonitorSettings, string?>>());

        // Act
        var service = new BackgroundMonitorService(_loggerMock, _processorMock, _optionsMonitorMock);

        changeCallback.Should().NotBeNull();

        var newSettings = new MonitorSettings { PollingIntervalSeconds = 10 };
        changeCallback(newSettings, null);

        // Assert
        _monitorSettings.PollingIntervalSeconds.Should().Be(10);
    }
}

using FluentAssertions;
using HackerNewsStories.Application.Interfaces;
using HackerNewsStories.Infrastructure.Caching;
using HackerNewsStories.Infrastructure.Options;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace HackerNewsStories.Tests.Infrastructure;

public class HackerNewsCacheWarmupHostedServiceTests
{
    [Fact]
    public async Task StartAsync_ShouldRunWarmup_WhenEnabled()
    {
        var warmup = new Mock<ICacheWarmupService>();
        var sut = CreateHostedService(warmup, new HackerNewsCacheOptions { WarmupOnStartup = true });

        await sut.StartAsync(CancellationToken.None);

        warmup.Verify(w => w.WarmupAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StartAsync_ShouldSkipWarmup_WhenDisabled()
    {
        var warmup = new Mock<ICacheWarmupService>();
        var sut = CreateHostedService(warmup, new HackerNewsCacheOptions { WarmupOnStartup = false });

        await sut.StartAsync(CancellationToken.None);

        warmup.Verify(w => w.WarmupAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task StartAsync_ShouldNotThrow_WhenWarmupFails()
    {
        var warmup = new Mock<ICacheWarmupService>();
        warmup.Setup(w => w.WarmupAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("upstream unavailable"));

        var sut = CreateHostedService(warmup, new HackerNewsCacheOptions { WarmupOnStartup = true });

        var act = () => sut.StartAsync(CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task StartAsync_ShouldNotThrow_WhenWarmupTimesOut()
    {
        var warmup = new Mock<ICacheWarmupService>();
        warmup.Setup(w => w.WarmupAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout"));

        var sut = CreateHostedService(warmup, new HackerNewsCacheOptions { WarmupOnStartup = true });

        var act = () => sut.StartAsync(CancellationToken.None);

        await act.Should().NotThrowAsync();
    }

    private static HackerNewsCacheWarmupHostedService CreateHostedService(
        Mock<ICacheWarmupService> warmup,
        HackerNewsCacheOptions options)
    {
        return new HackerNewsCacheWarmupHostedService(
            warmup.Object,
            Options.Create(options),
            NullLogger<HackerNewsCacheWarmupHostedService>.Instance);
    }
}
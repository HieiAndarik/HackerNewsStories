using FluentAssertions;
using HackerNewsStories.Application.DTOs;
using HackerNewsStories.Application.Interfaces;
using HackerNewsStories.Infrastructure.Caching;
using Moq;

namespace HackerNewsStories.Tests.Infrastructure;

public class CacheWarmupServiceTests
{
    [Fact]
    public async Task WarmupAsync_ShouldFetchAllBestStoryIdsAndDetails()
    {
        var gateway = new Mock<IHackerNewsGateway>();
        gateway.Setup(g => g.GetBestStoryIdsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<int> { 1, 2, 3 });
        gateway.Setup(g => g.GetStoryByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HackerNewsItemDto { Id = 1, Type = "story", Title = "Story" });

        var sut = new CacheWarmupService(gateway.Object);
        await sut.WarmupAsync(CancellationToken.None);

        gateway.Verify(g => g.GetBestStoryIdsAsync(It.IsAny<CancellationToken>()), Times.Once);
        gateway.Verify(g => g.GetStoryByIdAsync(1, It.IsAny<CancellationToken>()), Times.Once);
        gateway.Verify(g => g.GetStoryByIdAsync(2, It.IsAny<CancellationToken>()), Times.Once);
        gateway.Verify(g => g.GetStoryByIdAsync(3, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenGatewayIsNull()
    {
        var act = () => new CacheWarmupService(null!);
        act.Should().Throw<ArgumentNullException>();
    }
}
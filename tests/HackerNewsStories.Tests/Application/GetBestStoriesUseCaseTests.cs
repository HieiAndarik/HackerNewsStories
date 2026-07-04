using FluentAssertions;
using HackerNewsStories.Application.DTOs;
using HackerNewsStories.Application.Interfaces;
using HackerNewsStories.Application.UseCases;
using HackerNewsStories.Domain.Exceptions;
using Moq;

namespace HackerNewsStories.Tests.Application;

public class GetBestStoriesUseCaseTests
{
    private readonly Mock<IHackerNewsGateway> _gateway = new();

    [Fact]
    public async Task ExecuteAsync_ShouldReturnStoriesOrderedByScoreDescending()
    {
        _gateway.Setup(g => g.GetBestStoryIdsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<int> { 1, 2, 3 });
        _gateway.Setup(g => g.GetStoryByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateStory(1, 10));
        _gateway.Setup(g => g.GetStoryByIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateStory(2, 50));
        _gateway.Setup(g => g.GetStoryByIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateStory(3, 30));

        var sut = new GetBestStoriesUseCase(_gateway.Object);
        var result = await sut.ExecuteAsync(2, CancellationToken.None);

        result.Should().HaveCount(2);
        result[0].Score.Should().Be(50);
        result[1].Score.Should().Be(30);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(501)]
    public async Task ExecuteAsync_ShouldThrow_WhenCountIsInvalid(int count)
    {
        var sut = new GetBestStoriesUseCase(_gateway.Object);
        var act = () => sut.ExecuteAsync(count, CancellationToken.None);
        await act.Should().ThrowAsync<InvalidStoryCountException>();
    }

    [Fact]
    public async Task ExecuteAsync_ShouldIgnoreInvalidStories()
    {
        _gateway.Setup(g => g.GetBestStoryIdsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<int> { 1, 2 });
        _gateway.Setup(g => g.GetStoryByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HackerNewsItemDto { Type = "comment", Title = "nope" });
        _gateway.Setup(g => g.GetStoryByIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateStory(2, 5));

        var sut = new GetBestStoriesUseCase(_gateway.Object);
        var result = await sut.ExecuteAsync(5, CancellationToken.None);

        result.Should().ContainSingle();
        result[0].Score.Should().Be(5);
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenGatewayIsNull()
    {
        var act = () => new GetBestStoriesUseCase(null!);
        act.Should().Throw<ArgumentNullException>();
    }

    private static HackerNewsItemDto CreateStory(int id, int score)
    {
        return new HackerNewsItemDto
        {
            Id = id,
            Type = "story",
            Title = $"Story {id}",
            Url = $"https://example.com/{id}",
            By = "author",
            Time = 1570887781,
            Score = score,
            Descendants = 1
        };
    }
}
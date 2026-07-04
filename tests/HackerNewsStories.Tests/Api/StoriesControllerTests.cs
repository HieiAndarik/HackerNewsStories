using FluentAssertions;
using HackerNewsStories.Api.Controllers;
using HackerNewsStories.Application.DTOs;
using HackerNewsStories.Application.Interfaces;
using HackerNewsStories.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Polly.CircuitBreaker;

namespace HackerNewsStories.Tests.Api;

public class StoriesControllerTests
{
    private readonly Mock<IGetBestStoriesUseCase> _useCase = new();

    [Fact]
    public async Task GetBestStories_ShouldReturnOkWithStories()
    {
        var stories = new List<StoryDto>
        {
            new("Title", "https://example.com", "author", DateTimeOffset.UtcNow, 10, 2)
        };
        _useCase.Setup(u => u.ExecuteAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(stories);

        var controller = new StoriesController(_useCase.Object);
        var result = await controller.GetBestStories(1, CancellationToken.None);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().BeEquivalentTo(stories);
    }

    [Fact]
    public async Task GetBestStories_ShouldReturnBadRequest_WhenCountIsInvalid()
    {
        _useCase.Setup(u => u.ExecuteAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidStoryCountException(0));

        var controller = new StoriesController(_useCase.Object);
        var result = await controller.GetBestStories(0, CancellationToken.None);

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task GetBestStories_ShouldReturn502_WhenHackerNewsApiIsUnavailable()
    {
        _useCase.Setup(u => u.ExecuteAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("upstream failure"));

        var controller = new StoriesController(_useCase.Object);
        var result = await controller.GetBestStories(5, CancellationToken.None);

        var status = result.Should().BeOfType<ObjectResult>().Subject;
        status.StatusCode.Should().Be(StatusCodes.Status502BadGateway);
    }

    [Fact]
    public async Task GetBestStories_ShouldReturn503_WhenCircuitBreakerIsOpen()
    {
        _useCase.Setup(u => u.ExecuteAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BrokenCircuitException("circuit open"));

        var controller = new StoriesController(_useCase.Object);
        var result = await controller.GetBestStories(5, CancellationToken.None);

        var status = result.Should().BeOfType<ObjectResult>().Subject;
        status.StatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);
    }

    [Fact]
    public async Task GetBestStories_ShouldReturn504_WhenHackerNewsApiTimesOut()
    {
        _useCase.Setup(u => u.ExecuteAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout"));

        var controller = new StoriesController(_useCase.Object);
        var result = await controller.GetBestStories(5, CancellationToken.None);

        var status = result.Should().BeOfType<ObjectResult>().Subject;
        status.StatusCode.Should().Be(StatusCodes.Status504GatewayTimeout);
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenUseCaseIsNull()
    {
        var act = () => new StoriesController(null!);
        act.Should().Throw<ArgumentNullException>();
    }
}
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HackerNewsStories.Application.DTOs;
using HackerNewsStories.Application.Interfaces;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Polly.CircuitBreaker;

namespace HackerNewsStories.Tests.Api;

public class StoriesApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public StoriesApiIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetBestStories_ShouldReturnOkWithPayload()
    {
        var gateway = new Mock<IHackerNewsGateway>();
        gateway.Setup(g => g.GetBestStoryIdsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<int> { 1 });
        gateway.Setup(g => g.GetStoryByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HackerNewsItemDto
            {
                Id = 1,
                Type = "story",
                Title = "Integration Story",
                Url = "https://example.com/story",
                By = "tester",
                Time = 1570887781,
                Score = 42,
                Descendants = 3
            });

        var client = CreateClient(gateway);

        var response = await client.GetAsync("/api/stories/best?n=1");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var stories = await response.Content.ReadFromJsonAsync<List<StoryDto>>();
        stories.Should().ContainSingle();
        stories![0].Title.Should().Be("Integration Story");
        stories[0].Score.Should().Be(42);
    }

    [Fact]
    public async Task GetBestStories_ShouldReturnBadRequest_WhenCountIsInvalid()
    {
        var gateway = new Mock<IHackerNewsGateway>();
        var client = CreateClient(gateway);

        var response = await client.GetAsync("/api/stories/best?n=0");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetBestStories_ShouldReturn502_WhenBestStoriesRequestFails()
    {
        var gateway = new Mock<IHackerNewsGateway>();
        gateway.Setup(g => g.GetBestStoryIdsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("beststories.json unavailable"));

        var client = CreateClient(gateway);
        var response = await client.GetAsync("/api/stories/best?n=5");

        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);
    }

    [Fact]
    public async Task GetBestStories_ShouldReturn503_WhenCircuitBreakerIsOpen()
    {
        var gateway = new Mock<IHackerNewsGateway>();
        gateway.Setup(g => g.GetBestStoryIdsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new BrokenCircuitException("circuit open"));

        var client = CreateClient(gateway);
        var response = await client.GetAsync("/api/stories/best?n=5");

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task GetBestStories_ShouldReturn504_WhenHackerNewsApiTimesOut()
    {
        var gateway = new Mock<IHackerNewsGateway>();
        gateway.Setup(g => g.GetBestStoryIdsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout"));

        var client = CreateClient(gateway);
        var response = await client.GetAsync("/api/stories/best?n=5");

        response.StatusCode.Should().Be(HttpStatusCode.GatewayTimeout);
    }

    private HttpClient CreateClient(Mock<IHackerNewsGateway> gateway)
    {
        return _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services => ReplaceGateway(services, gateway));
        }).CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    private static void ReplaceGateway(IServiceCollection services, Mock<IHackerNewsGateway> gateway)
    {
        var descriptor = services.Single(d => d.ServiceType == typeof(IHackerNewsGateway));
        services.Remove(descriptor);
        services.AddSingleton(gateway.Object);
    }
}
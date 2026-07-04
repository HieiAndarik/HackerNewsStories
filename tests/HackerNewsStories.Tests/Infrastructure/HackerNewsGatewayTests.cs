using System.Net;
using FluentAssertions;
using HackerNewsStories.Infrastructure.Concurrency;
using HackerNewsStories.Infrastructure.HackerNews;
using HackerNewsStories.Infrastructure.Options;
using HackerNewsStories.Tests.Helpers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace HackerNewsStories.Tests.Infrastructure;

public class HackerNewsGatewayTests
{
    [Fact]
    public async Task GetBestStoryIdsAsync_ShouldCacheIds()
    {
        var handler = new MockHttpMessageHandler(_ =>
            MockHttpMessageHandler.JsonResponse("[1,2,3]"));
        var gateway = CreateGateway(handler);

        var first = await gateway.GetBestStoryIdsAsync(CancellationToken.None);
        var second = await gateway.GetBestStoryIdsAsync(CancellationToken.None);

        first.Should().Equal(1, 2, 3);
        second.Should().Equal(1, 2, 3);
        handler.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task GetStoryByIdAsync_ShouldCacheStory()
    {
        var handler = new MockHttpMessageHandler(request =>
        {
            if (request.RequestUri!.AbsolutePath.Contains("item/10"))
            {
                return MockHttpMessageHandler.JsonResponse("""
                    {"id":10,"type":"story","title":"Cached","url":"https://example.com","by":"a","time":1,"score":1,"descendants":1}
                    """);
            }

            return MockHttpMessageHandler.JsonResponse("[]");
        });

        var gateway = CreateGateway(handler);
        var first = await gateway.GetStoryByIdAsync(10, CancellationToken.None);
        var second = await gateway.GetStoryByIdAsync(10, CancellationToken.None);

        first!.Title.Should().Be("Cached");
        second!.Title.Should().Be("Cached");
        handler.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task GetStoryByIdAsync_ShouldCacheNullResults()
    {
        var handler = new MockHttpMessageHandler(_ =>
            MockHttpMessageHandler.JsonResponse("null"));
        var gateway = CreateGateway(handler);

        await gateway.GetStoryByIdAsync(99, CancellationToken.None);
        await gateway.GetStoryByIdAsync(99, CancellationToken.None);

        handler.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task GetStoryByIdAsync_ShouldCacheDeletedStoriesAsNegative()
    {
        var handler = new MockHttpMessageHandler(_ =>
            MockHttpMessageHandler.JsonResponse("""
                {"id":7,"type":"story","title":"gone","deleted":true}
                """));
        var gateway = CreateGateway(handler);

        var first = await gateway.GetStoryByIdAsync(7, CancellationToken.None);
        var second = await gateway.GetStoryByIdAsync(7, CancellationToken.None);

        first.Should().NotBeNull();
        first!.Deleted.Should().BeTrue();
        handler.CallCount.Should().Be(1);
        second.Should().NotBeNull();
    }

    [Fact]
    public async Task GetStoryByIdAsync_ShouldDeduplicateConcurrentRequestsForSameId()
    {
        var gate = new object();
        var handler = new MockHttpMessageHandler(_ =>
        {
            Thread.Sleep(100);
            return MockHttpMessageHandler.JsonResponse("""
                {"id":5,"type":"story","title":"dedup","url":"https://example.com","by":"a","time":1,"score":1,"descendants":1}
                """);
        });

        var gateway = CreateGateway(handler, maxConcurrentRequests: 5);
        var tasks = Enumerable.Range(0, 10)
            .Select(_ => gateway.GetStoryByIdAsync(5, CancellationToken.None))
            .ToArray();

        await Task.WhenAll(tasks);
        handler.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task GetStoryByIdAsync_ShouldReturnNull_WhenHttpFails()
    {
        var handler = new MockHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var gateway = CreateGateway(handler);

        var result = await gateway.GetStoryByIdAsync(1, CancellationToken.None);
        result.Should().BeNull();
    }


    [Fact]
    public async Task GetBestStoryIdsAsync_ShouldPropagateHttpFailure()
    {
        var handler = new MockHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var gateway = CreateGateway(handler);

        var act = () => gateway.GetBestStoryIdsAsync(CancellationToken.None);

        await act.Should().ThrowAsync<HttpRequestException>();
    }
    private static HackerNewsGateway CreateGateway(MockHttpMessageHandler handler, int maxConcurrentRequests = 15)
    {
        var httpClientFactory = new Mock<IHttpClientFactory>();
        httpClientFactory.Setup(f => f.CreateClient(HackerNewsApiConstants.HttpClientName))
            .Returns(new HttpClient(handler) { BaseAddress = new Uri(HackerNewsApiConstants.BaseAddress) });

        return new HackerNewsGateway(
            httpClientFactory.Object,
            new MemoryCache(new MemoryCacheOptions()),
            new GlobalConcurrencyGate(maxConcurrentRequests),
            Options.Create(new HackerNewsCacheOptions()),
            NullLogger<HackerNewsGateway>.Instance);
    }
}
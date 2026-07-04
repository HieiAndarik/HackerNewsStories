using System.Collections.Concurrent;
using System.Net.Http.Json;
using HackerNewsStories.Application.DTOs;
using HackerNewsStories.Application.Interfaces;
using HackerNewsStories.Infrastructure.Caching;
using HackerNewsStories.Infrastructure.Concurrency;
using HackerNewsStories.Infrastructure.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HackerNewsStories.Infrastructure.HackerNews;

public sealed class HackerNewsGateway : IHackerNewsGateway
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _cache;
    private readonly IGlobalConcurrencyGate _concurrencyGate;
    private readonly HackerNewsCacheOptions _options;
    private readonly ILogger<HackerNewsGateway> _logger;
    private readonly ConcurrentDictionary<int, SemaphoreSlim> _storyLocks = new();

    public HackerNewsGateway(
        IHttpClientFactory httpClientFactory,
        IMemoryCache cache,
        IGlobalConcurrencyGate concurrencyGate,
        IOptions<HackerNewsCacheOptions> options,
        ILogger<HackerNewsGateway> logger)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _concurrencyGate = concurrencyGate ?? throw new ArgumentNullException(nameof(concurrencyGate));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IReadOnlyList<int>> GetBestStoryIdsAsync(CancellationToken cancellationToken)
    {
        if (_cache.TryGetValue(CacheKeys.BestStoryIds, out IReadOnlyList<int>? cachedIds) && cachedIds is not null)
            return cachedIds;

        var client = _httpClientFactory.CreateClient(HackerNewsApiConstants.HttpClientName);
        var ids = await client.GetFromJsonAsync<List<int>>(HackerNewsApiConstants.BestStoriesPath, cancellationToken) ?? [];
        var readOnlyIds = ids.AsReadOnly();
        _cache.Set(CacheKeys.BestStoryIds, readOnlyIds, TimeSpan.FromMinutes(_options.BestStoryIdsTtlMinutes));
        return readOnlyIds;
    }

    public async Task<HackerNewsItemDto?> GetStoryByIdAsync(int id, CancellationToken cancellationToken)
    {
        if (TryGetCachedStory(id, out var cachedItem))
            return cachedItem;

        var storyLock = _storyLocks.GetOrAdd(id, _ => new SemaphoreSlim(1, 1));
        await storyLock.WaitAsync(cancellationToken);
        try
        {
            if (TryGetCachedStory(id, out cachedItem))
                return cachedItem;

            return await _concurrencyGate.ExecuteAsync(async ct =>
            {
                if (TryGetCachedStory(id, out cachedItem))
                    return cachedItem;

                var item = await FetchStoryFromApiAsync(id, ct);
                CacheStory(id, item);
                return item;
            }, cancellationToken);
        }
        finally
        {
            storyLock.Release();
        }
    }

    private bool TryGetCachedStory(int id, out HackerNewsItemDto? item)
    {
        if (_cache.TryGetValue(CacheKeys.Story(id), out StoryCacheEntry? entry) && entry is not null)
        {
            item = entry.Item;
            return true;
        }

        item = null;
        return false;
    }

    private void CacheStory(int id, HackerNewsItemDto? item)
    {
        var isNegative = item is null || item.Deleted == true || item.Dead == true;
        var ttl = isNegative
            ? TimeSpan.FromMinutes(_options.NegativeStoryTtlMinutes)
            : TimeSpan.FromMinutes(_options.StoryTtlMinutes);

        _cache.Set(CacheKeys.Story(id), new StoryCacheEntry(item, isNegative), ttl);
    }

    private async Task<HackerNewsItemDto?> FetchStoryFromApiAsync(int id, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient(HackerNewsApiConstants.HttpClientName);
        try
        {
            return await client.GetFromJsonAsync<HackerNewsItemDto>(HackerNewsApiConstants.ItemPath(id), cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or NotSupportedException or System.Text.Json.JsonException)
        {
            _logger.LogWarning(ex, "Failed to fetch Hacker News story {StoryId}", id);
            return null;
        }
    }
}
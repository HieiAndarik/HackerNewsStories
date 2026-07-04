using HackerNewsStories.Application.Interfaces;

namespace HackerNewsStories.Infrastructure.Caching;

public sealed class CacheWarmupService : ICacheWarmupService
{
    private readonly IHackerNewsGateway _gateway;

    public CacheWarmupService(IHackerNewsGateway gateway)
    {
        _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
    }

    public async Task WarmupAsync(CancellationToken cancellationToken)
    {
        var storyIds = await _gateway.GetBestStoryIdsAsync(cancellationToken);
        await Task.WhenAll(storyIds.Select(id => _gateway.GetStoryByIdAsync(id, cancellationToken)));
    }
}
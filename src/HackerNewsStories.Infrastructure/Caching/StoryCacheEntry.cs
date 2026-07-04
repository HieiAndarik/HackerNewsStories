using HackerNewsStories.Application.DTOs;

namespace HackerNewsStories.Infrastructure.Caching;

public sealed class StoryCacheEntry
{
    public StoryCacheEntry(HackerNewsItemDto? item, bool isNegative)
    {
        Item = item;
        IsNegative = isNegative;
    }

    public HackerNewsItemDto? Item { get; }
    public bool IsNegative { get; }
}
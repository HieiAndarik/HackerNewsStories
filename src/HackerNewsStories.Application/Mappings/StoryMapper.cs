using HackerNewsStories.Application.DTOs;
using HackerNewsStories.Domain.Entities;

namespace HackerNewsStories.Application.Mappings;

public static class StoryMapper
{
    private const string HackerNewsItemBaseUri = "https://news.ycombinator.com/item?id=";

    public static bool IsValidStory(HackerNewsItemDto? item)
    {
        if (item is null) return false;
        if (item.Deleted == true || item.Dead == true) return false;
        return string.Equals(item.Type, "story", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(item.Title);
    }

    public static Story ToDomain(HackerNewsItemDto item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var uri = ResolveUri(item);
        var postedAt = DateTimeOffset.FromUnixTimeSeconds(item.Time ?? 0);
        return new Story(item.Title!, uri, item.By ?? string.Empty, postedAt, item.Score ?? 0, item.Descendants ?? 0);
    }

    public static StoryDto ToDto(Story story)
    {
        ArgumentNullException.ThrowIfNull(story);
        return new StoryDto(story.Title, story.Uri.ToString(), story.PostedBy, story.PostedAt, story.Score, story.CommentCount);
    }

    private static Uri ResolveUri(HackerNewsItemDto item)
    {
        if (!string.IsNullOrWhiteSpace(item.Url) && Uri.TryCreate(item.Url, UriKind.Absolute, out var externalUri))
            return externalUri;
        return new Uri($"{HackerNewsItemBaseUri}{item.Id}");
    }
}
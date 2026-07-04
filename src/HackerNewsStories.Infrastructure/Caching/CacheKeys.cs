namespace HackerNewsStories.Infrastructure.Caching;

internal static class CacheKeys
{
    public const string BestStoryIds = "beststories:ids";
    public static string Story(int id) => $"story:{id}";
}
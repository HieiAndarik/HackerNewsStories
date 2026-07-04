namespace HackerNewsStories.Infrastructure.HackerNews;

internal static class HackerNewsApiConstants
{
    public const string HttpClientName = "HackerNews";
    public const string BaseAddress = "https://hacker-news.firebaseio.com/v0/";
    public const string BestStoriesPath = "beststories.json";
    public static string ItemPath(int id) => $"item/{id}.json";
}
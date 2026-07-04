namespace HackerNewsStories.Infrastructure.Options;

public sealed class HackerNewsCacheOptions
{
    public const string SectionName = "HackerNewsCache";
    public int BestStoryIdsTtlMinutes { get; set; } = 3;
    public int StoryTtlMinutes { get; set; } = 10;
    public int NegativeStoryTtlMinutes { get; set; } = 3;
    public int MaxConcurrentRequests { get; set; } = 15;
    public bool WarmupOnStartup { get; set; } = true;
}
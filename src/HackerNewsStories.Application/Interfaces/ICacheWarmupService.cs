namespace HackerNewsStories.Application.Interfaces;

public interface ICacheWarmupService
{
    Task WarmupAsync(CancellationToken cancellationToken);
}
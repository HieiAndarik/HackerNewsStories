using HackerNewsStories.Application.DTOs;

namespace HackerNewsStories.Application.Interfaces;

public interface IGetBestStoriesUseCase
{
    Task<IReadOnlyList<StoryDto>> ExecuteAsync(int count, CancellationToken cancellationToken);
}
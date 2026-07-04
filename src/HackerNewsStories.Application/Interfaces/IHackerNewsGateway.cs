using HackerNewsStories.Application.DTOs;

namespace HackerNewsStories.Application.Interfaces;

public interface IHackerNewsGateway
{
    Task<IReadOnlyList<int>> GetBestStoryIdsAsync(CancellationToken cancellationToken);
    Task<HackerNewsItemDto?> GetStoryByIdAsync(int id, CancellationToken cancellationToken);
}
using HackerNewsStories.Application.DTOs;
using HackerNewsStories.Application.Interfaces;
using HackerNewsStories.Application.Mappings;
using HackerNewsStories.Domain.Exceptions;

namespace HackerNewsStories.Application.UseCases;

public sealed class GetBestStoriesUseCase : IGetBestStoriesUseCase
{
    private readonly IHackerNewsGateway _gateway;

    public GetBestStoriesUseCase(IHackerNewsGateway gateway)
    {
        _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
    }

    public async Task<IReadOnlyList<StoryDto>> ExecuteAsync(int count, CancellationToken cancellationToken)
    {
        ValidateCount(count);
        var storyIds = await _gateway.GetBestStoryIdsAsync(cancellationToken);
        var items = await Task.WhenAll(storyIds.Select(id => _gateway.GetStoryByIdAsync(id, cancellationToken)));
        return items
            .Where(item => StoryMapper.IsValidStory(item))
            .Select(item => StoryMapper.ToDomain(item!))
            .OrderByDescending(story => story.Score)
            .Take(count)
            .Select(StoryMapper.ToDto)
            .ToList();
    }

    private static void ValidateCount(int count)
    {
        if (count is < 1 or > InvalidStoryCountException.MaxAllowedCount)
            throw new InvalidStoryCountException(count);
    }
}
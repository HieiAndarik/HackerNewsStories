using FluentAssertions;
using HackerNewsStories.Application.DTOs;
using HackerNewsStories.Application.Mappings;

namespace HackerNewsStories.Tests.Application;

public class StoryMapperTests
{
    [Fact]
    public void IsValidStory_ShouldReturnFalse_ForInvalidItems()
    {
        StoryMapper.IsValidStory(null).Should().BeFalse();
        StoryMapper.IsValidStory(new HackerNewsItemDto { Type = "comment", Title = "x" }).Should().BeFalse();
        StoryMapper.IsValidStory(new HackerNewsItemDto { Type = "story", Title = " ", Deleted = false }).Should().BeFalse();
        StoryMapper.IsValidStory(new HackerNewsItemDto { Type = "story", Title = "ok", Deleted = true }).Should().BeFalse();
        StoryMapper.IsValidStory(new HackerNewsItemDto { Type = "story", Title = "ok", Dead = true }).Should().BeFalse();
    }

    [Fact]
    public void IsValidStory_ShouldReturnTrue_ForValidStory()
    {
        var item = new HackerNewsItemDto { Type = "story", Title = "Hello" };
        StoryMapper.IsValidStory(item).Should().BeTrue();
    }

    [Fact]
    public void ToDomain_ShouldMapExternalUrl()
    {
        var item = new HackerNewsItemDto
        {
            Id = 1,
            Type = "story",
            Title = "Title",
            Url = "https://github.com/example",
            By = "user",
            Time = 1570887781,
            Score = 10,
            Descendants = 3
        };

        var story = StoryMapper.ToDomain(item);
        story.Uri.ToString().Should().Be("https://github.com/example");
        story.PostedBy.Should().Be("user");
        story.Score.Should().Be(10);
        story.CommentCount.Should().Be(3);
    }

    [Fact]
    public void ToDomain_ShouldFallbackUri_WhenUrlMissing()
    {
        var item = new HackerNewsItemDto { Id = 42, Type = "story", Title = "Ask HN", Time = 0 };
        var story = StoryMapper.ToDomain(item);
        story.Uri.ToString().Should().Be("https://news.ycombinator.com/item?id=42");
    }

    [Fact]
    public void ToDto_ShouldMapDomainEntity()
    {
        var story = new HackerNewsStories.Domain.Entities.Story(
            "Title",
            new Uri("https://example.com"),
            "author",
            DateTimeOffset.Parse("2019-10-12T13:43:01+00:00"),
            99,
            7);

        var dto = StoryMapper.ToDto(story);
        dto.Title.Should().Be("Title");
        dto.Uri.Should().Be(story.Uri.ToString());
        dto.PostedBy.Should().Be("author");
        dto.Score.Should().Be(99);
        dto.CommentCount.Should().Be(7);
    }

    [Fact]
    public void ToDomain_ShouldThrow_WhenItemIsNull()
    {
        var act = () => StoryMapper.ToDomain(null!);
        act.Should().Throw<ArgumentNullException>();
    }
}
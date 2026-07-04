using FluentAssertions;
using HackerNewsStories.Domain.Entities;

namespace HackerNewsStories.Tests.Domain;

public class StoryTests
{
    [Fact]
    public void Constructor_ShouldAssignProperties()
    {
        var uri = new Uri("https://example.com");
        var postedAt = DateTimeOffset.Parse("2019-10-12T13:43:01+00:00");
        var story = new Story("Title", uri, "author", postedAt, 100, 5);

        story.Title.Should().Be("Title");
        story.Uri.Should().Be(uri);
        story.PostedBy.Should().Be("author");
        story.PostedAt.Should().Be(postedAt);
        story.Score.Should().Be(100);
        story.CommentCount.Should().Be(5);
    }

    [Theory]
    [InlineData(null, "https://example.com", "author")]
    [InlineData("title", null, "author")]
    [InlineData("title", "https://example.com", null)]
    public void Constructor_ShouldThrow_WhenRequiredValueIsNull(string? title, string? uriText, string? postedBy)
    {
        var uri = uriText is null ? null : new Uri(uriText);
        var act = () => new Story(title!, uri!, postedBy!, DateTimeOffset.UtcNow, 1, 1);
        act.Should().Throw<ArgumentNullException>();
    }
}
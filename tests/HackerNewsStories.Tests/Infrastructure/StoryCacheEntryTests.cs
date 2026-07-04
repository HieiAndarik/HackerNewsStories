using FluentAssertions;
using HackerNewsStories.Application.DTOs;
using HackerNewsStories.Infrastructure.Caching;

namespace HackerNewsStories.Tests.Infrastructure;

public class StoryCacheEntryTests
{
    [Fact]
    public void Constructor_ShouldExposeValues()
    {
        var item = new HackerNewsItemDto { Id = 1 };
        var entry = new StoryCacheEntry(item, false);
        entry.Item.Should().BeSameAs(item);
        entry.IsNegative.Should().BeFalse();
    }
}
using FluentAssertions;
using HackerNewsStories.Domain.Exceptions;

namespace HackerNewsStories.Tests.Domain;

public class InvalidStoryCountExceptionTests
{
    [Fact]
    public void Constructor_ShouldExposeCountAndMessage()
    {
        var exception = new InvalidStoryCountException(0);
        exception.Count.Should().Be(0);
        exception.Message.Should().Contain("1");
        exception.Message.Should().Contain("500");
    }
}
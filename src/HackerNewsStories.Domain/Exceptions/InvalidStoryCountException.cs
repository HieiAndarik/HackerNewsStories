namespace HackerNewsStories.Domain.Exceptions;

public sealed class InvalidStoryCountException : Exception
{
    public const int MaxAllowedCount = 500;

    public InvalidStoryCountException(int count)
        : base($"Story count must be between 1 and {MaxAllowedCount}. Received: {count}.")
    {
        Count = count;
    }

    public int Count { get; }
}
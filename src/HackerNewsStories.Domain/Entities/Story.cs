namespace HackerNewsStories.Domain.Entities;

public sealed class Story
{
    public Story(
        string title,
        Uri uri,
        string postedBy,
        DateTimeOffset postedAt,
        int score,
        int commentCount)
    {
        Title = title ?? throw new ArgumentNullException(nameof(title));
        Uri = uri ?? throw new ArgumentNullException(nameof(uri));
        PostedBy = postedBy ?? throw new ArgumentNullException(nameof(postedBy));
        PostedAt = postedAt;
        Score = score;
        CommentCount = commentCount;
    }

    public string Title { get; }
    public Uri Uri { get; }
    public string PostedBy { get; }
    public DateTimeOffset PostedAt { get; }
    public int Score { get; }
    public int CommentCount { get; }
}
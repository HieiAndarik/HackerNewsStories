namespace HackerNewsStories.Infrastructure.Concurrency;

public interface IGlobalConcurrencyGate
{
    Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken);
}
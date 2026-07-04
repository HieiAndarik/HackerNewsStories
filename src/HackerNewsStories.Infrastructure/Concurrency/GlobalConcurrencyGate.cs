namespace HackerNewsStories.Infrastructure.Concurrency;

public sealed class GlobalConcurrencyGate : IGlobalConcurrencyGate
{
    private readonly SemaphoreSlim _globalConcurrency;

    public GlobalConcurrencyGate(int maxConcurrentRequests)
    {
        if (maxConcurrentRequests < 1)
            throw new ArgumentOutOfRangeException(nameof(maxConcurrentRequests));
        _globalConcurrency = new SemaphoreSlim(maxConcurrentRequests, maxConcurrentRequests);
    }

    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);
        await _globalConcurrency.WaitAsync(cancellationToken);
        try { return await operation(cancellationToken); }
        finally { _globalConcurrency.Release(); }
    }
}
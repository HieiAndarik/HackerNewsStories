using FluentAssertions;
using HackerNewsStories.Infrastructure.Concurrency;

namespace HackerNewsStories.Tests.Infrastructure;

public class GlobalConcurrencyGateTests
{
    [Fact]
    public void Constructor_ShouldThrow_WhenMaxConcurrentRequestsIsInvalid()
    {
        var act = () => new GlobalConcurrencyGate(0);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task ExecuteAsync_ShouldRunOperation()
    {
        var gate = new GlobalConcurrencyGate(2);
        var result = await gate.ExecuteAsync(_ => Task.FromResult(42), CancellationToken.None);
        result.Should().Be(42);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldLimitConcurrentOperations()
    {
        var gate = new GlobalConcurrencyGate(1);
        var concurrent = 0;
        var maxObserved = 0;
        var sync = new object();

        IEnumerable<Task<int>> CreateTasks()
        {
            for (var i = 0; i < 5; i++)
            {
                yield return gate.ExecuteAsync(async _ =>
                {
                    lock (sync)
                    {
                        concurrent++;
                        maxObserved = Math.Max(maxObserved, concurrent);
                    }

                    await Task.Delay(50);
                    lock (sync) { concurrent--; }
                    return 1;
                }, CancellationToken.None);
            }
        }

        await Task.WhenAll(CreateTasks().ToArray());
        maxObserved.Should().Be(1);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldThrow_WhenOperationIsNull()
    {
        var gate = new GlobalConcurrencyGate(1);
        var act = () => gate.ExecuteAsync<int>(null!, CancellationToken.None);
        await act.Should().ThrowAsync<ArgumentNullException>();
    }
}
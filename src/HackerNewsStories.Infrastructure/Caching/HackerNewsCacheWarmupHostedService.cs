using HackerNewsStories.Application.Interfaces;
using HackerNewsStories.Infrastructure.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HackerNewsStories.Infrastructure.Caching;

public sealed class HackerNewsCacheWarmupHostedService : IHostedService
{
    private readonly ICacheWarmupService _cacheWarmupService;
    private readonly HackerNewsCacheOptions _options;
    private readonly ILogger<HackerNewsCacheWarmupHostedService> _logger;

    public HackerNewsCacheWarmupHostedService(
        ICacheWarmupService cacheWarmupService,
        IOptions<HackerNewsCacheOptions> options,
        ILogger<HackerNewsCacheWarmupHostedService> logger)
    {
        _cacheWarmupService = cacheWarmupService ?? throw new ArgumentNullException(nameof(cacheWarmupService));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_options.WarmupOnStartup)
        {
            _logger.LogInformation("Hacker News cache warm-up is disabled.");
            return;
        }

        _logger.LogInformation("Starting Hacker News cache warm-up.");

        try
        {
            await _cacheWarmupService.WarmupAsync(cancellationToken);
            _logger.LogInformation("Hacker News cache warm-up completed.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Hacker News cache warm-up failed. The API will populate the cache on demand.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
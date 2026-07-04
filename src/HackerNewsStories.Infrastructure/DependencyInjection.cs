using System.Net;
using HackerNewsStories.Application.Interfaces;
using HackerNewsStories.Application.UseCases;
using HackerNewsStories.Infrastructure.Caching;
using HackerNewsStories.Infrastructure.Concurrency;
using HackerNewsStories.Infrastructure.HackerNews;
using HackerNewsStories.Infrastructure.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;

namespace HackerNewsStories.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<HackerNewsCacheOptions>(configuration.GetSection(HackerNewsCacheOptions.SectionName));
        services.AddMemoryCache();

        services.AddSingleton<IGlobalConcurrencyGate>(sp =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<HackerNewsCacheOptions>>().Value;
            return new GlobalConcurrencyGate(options.MaxConcurrentRequests);
        });

        services.AddSingleton<IHackerNewsGateway, HackerNewsGateway>();
        services.AddSingleton<ICacheWarmupService, CacheWarmupService>();
        services.AddSingleton<IGetBestStoriesUseCase, GetBestStoriesUseCase>();
        services.AddHostedService<HackerNewsCacheWarmupHostedService>();

        services
            .AddHttpClient(HackerNewsApiConstants.HttpClientName, client =>
            {
                client.BaseAddress = new Uri(HackerNewsApiConstants.BaseAddress);
                client.Timeout = TimeSpan.FromSeconds(10);
            })
            .AddPolicyHandler(GetRetryPolicy())
            .AddPolicyHandler(GetCircuitBreakerPolicy());

        return services;
    }

    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(response => response.StatusCode == HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromMilliseconds(200 * Math.Pow(2, retryAttempt)));
    }

    private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30));
    }
}
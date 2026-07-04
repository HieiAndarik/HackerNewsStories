using FluentAssertions;
using HackerNewsStories.Application.Interfaces;
using HackerNewsStories.Infrastructure;
using HackerNewsStories.Infrastructure.Concurrency;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HackerNewsStories.Tests.Infrastructure;

public class DependencyInjectionTests
{
    [Fact]
    public void AddInfrastructure_ShouldRegisterSingletonServices()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();

        services.AddInfrastructure(configuration);
        var provider = services.BuildServiceProvider();

        using var scope1 = provider.CreateScope();
        using var scope2 = provider.CreateScope();

        var gateway1 = scope1.ServiceProvider.GetRequiredService<IHackerNewsGateway>();
        var gateway2 = scope2.ServiceProvider.GetRequiredService<IHackerNewsGateway>();
        gateway1.Should().BeSameAs(gateway2);

        var useCase1 = scope1.ServiceProvider.GetRequiredService<IGetBestStoriesUseCase>();
        var useCase2 = scope2.ServiceProvider.GetRequiredService<IGetBestStoriesUseCase>();
        useCase1.Should().BeSameAs(useCase2);

        var gate1 = scope1.ServiceProvider.GetRequiredService<IGlobalConcurrencyGate>();
        var gate2 = scope2.ServiceProvider.GetRequiredService<IGlobalConcurrencyGate>();
        gate1.Should().BeSameAs(gate2);
    }
}
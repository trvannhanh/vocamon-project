using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly.CircuitBreaker;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Infrastructure.ExternalServices;

namespace WordSoul.Tests.Extensions;

[Trait("Suite", "M12CrossFunctional")]
public sealed class ExternalProviderResilienceExtensionsTests
{
    [Fact]
    public async Task RepeatedTransientFailuresOpenCircuitWithoutAutomaticRetry()
    {
        var handler = new CountingHandler(HttpStatusCode.ServiceUnavailable);
        var services = new ServiceCollection();
        services.AddHttpClient("external-provider")
            .ConfigurePrimaryHttpMessageHandler(() => handler)
            .AddWordSoulExternalProviderResilience("external-provider-test");
        await using var provider = services.BuildServiceProvider();
        var client = provider.GetRequiredService<IHttpClientFactory>()
            .CreateClient("external-provider");

        for (var attempt = 0; attempt < 4; attempt++)
        {
            using var response = await client.GetAsync("https://provider.invalid/test");
            response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        }

        var callsBeforeOpenCircuit = handler.CallCount;
        var act = () => client.GetAsync("https://provider.invalid/test");

        await act.Should().ThrowAsync<BrokenCircuitException>();
        handler.CallCount.Should().Be(callsBeforeOpenCircuit,
            "an open circuit must fail locally without another provider call");
        handler.CallCount.Should().Be(4,
            "the resilience pipeline deliberately contains no automatic retry strategy");
    }

    [Fact]
    public async Task ImageProviderTimeoutIsMappedToSystemGraphicFallback()
    {
        var handler = new DelayingHandler();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Unsplash:AccessKey"] = "test-access-key"
            })
            .Build());
        services.AddHttpClient<UnsplashImageSearchService>()
            .ConfigurePrimaryHttpMessageHandler(() => handler)
            .AddWordSoulExternalProviderResilience("image-timeout-test");
        await using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<UnsplashImageSearchService>()
            .SearchAsync("mountain");

        handler.CallCount.Should().Be(1);
        result.Status.Should().Be(ImageSearchContract.ProviderUnavailable);
        result.DegradationMode.Should().Be(ExternalCapabilityDegradationContract.SystemDefaultGraphic);
        result.FallbackAssetKey.Should().Be("pos-generic");
    }

    private sealed class CountingHandler(HttpStatusCode statusCode) : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(new HttpResponseMessage(statusCode));
        }
    }

    private sealed class DelayingHandler : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new InvalidOperationException("The resilience timeout must cancel this handler.");
        }
    }
}

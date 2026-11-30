using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace WordSoul.Api.Extensions;

public static class ExternalProviderResilienceExtensions
{
    /// <summary>
    /// Adds timeout and circuit breaking only. Deliberately contains no retry strategy:
    /// provider operations may be costly and callers own any bounded user retry.
    /// </summary>
    public static IHttpClientBuilder AddWordSoulExternalProviderResilience(
        this IHttpClientBuilder builder,
        string pipelineName,
        TimeSpan? timeout = null)
    {
        builder.AddResilienceHandler(pipelineName, pipeline =>
        {
            pipeline.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
            {
                ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                    .Handle<HttpRequestException>()
                    .HandleResult(response =>
                        response.StatusCode == System.Net.HttpStatusCode.RequestTimeout ||
                        response.StatusCode == System.Net.HttpStatusCode.TooManyRequests ||
                        (int)response.StatusCode >= 500),
                FailureRatio = 0.5,
                SamplingDuration = TimeSpan.FromSeconds(30),
                MinimumThroughput = 4,
                BreakDuration = TimeSpan.FromMinutes(5)
            });
            pipeline.AddTimeout(timeout ?? TimeSpan.FromSeconds(3));
        });

        return builder;
    }
}

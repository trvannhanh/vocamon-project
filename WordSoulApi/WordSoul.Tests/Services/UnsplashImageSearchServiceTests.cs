using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Polly.CircuitBreaker;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Infrastructure.ExternalServices;

namespace WordSoul.Tests.Services;

public sealed class UnsplashImageSearchServiceTests
{
    [Fact]
    public async Task Search_SuccessReturnsMandatoryAttributionAndNeverPublishesCandidate()
    {
        var handler = new StubHandler(HttpStatusCode.OK, """
            {
              "results": [{
                "id": "photo-1",
                "urls": {
                  "small": "https://images.example/small.jpg",
                  "regular": "https://images.example/regular.jpg",
                  "raw": "https://images.example/raw.jpg"
                },
                "links": {
                  "html": "https://unsplash.example/photos/photo-1",
                  "download_location": "https://api.unsplash.example/photos/photo-1/download"
                },
                "user": {
                  "name": "Licensed Photographer",
                  "links": { "html": "https://unsplash.example/@photographer" }
                }
              }]
            }
            """);
        var service = CreateService(handler);

        var result = await service.SearchAsync("mountain");

        result.Status.Should().Be(ImageSearchContract.Succeeded);
        result.Candidates.Should().ContainSingle();
        var candidate = result.Candidates.Single();
        candidate.RelevanceRank.Should().Be(1);
        candidate.SafetyStatus.Should().Be("PROVIDER_HIGH_FILTER");
        candidate.AuthorName.Should().Be("Licensed Photographer");
        candidate.AuthorProfileUrl.Should().NotBeNullOrWhiteSpace();
        candidate.SourcePlatform.Should().Be("UNSPLASH");
        candidate.LicenseType.Should().Be("Unsplash License");
        candidate.LicenseUrl.Should().Be("https://unsplash.com/license");
        candidate.RightsCleared.Should().BeFalse();
        candidate.RequiresManagedIngestion.Should().BeTrue();
        candidate.CanPublish.Should().BeFalse();
        handler.RequestUri!.Query.Should().Contain("content_filter=high");
        handler.RequestUri.ToString().Should().NotContain("test-access-key");
        handler.AuthorizationScheme.Should().Be("Client-ID");
        handler.AuthorizationParameter.Should().Be("test-access-key");
    }

    [Fact]
    public async Task Search_EmptyProviderResultIsNoResultsNotProviderFailure()
    {
        var service = CreateService(new StubHandler(HttpStatusCode.OK, "{\"results\":[]}"));

        var result = await service.SearchAsync("missing subject");

        result.Status.Should().Be(ImageSearchContract.NoResults);
        result.Retryable.Should().BeFalse();
        result.Candidates.Should().BeEmpty();
        result.DegradationMode.Should().Be(ExternalCapabilityDegradationContract.SystemDefaultGraphic);
        result.FallbackAssetKey.Should().Be("pos-generic");
        result.ManualUploadAllowed.Should().BeTrue();
    }

    [Fact]
    public async Task Search_ProviderFailureIsExplicitAndRetryable()
    {
        var service = CreateService(new StubHandler(HttpStatusCode.ServiceUnavailable, "{}"));

        var result = await service.SearchAsync("mountain");

        result.Status.Should().Be(ImageSearchContract.ProviderUnavailable);
        result.ReasonCode.Should().Be("IMAGE_PROVIDER_HTTP_ERROR");
        result.Retryable.Should().BeTrue();
        result.DegradationMode.Should().Be(ExternalCapabilityDegradationContract.SystemDefaultGraphic);
        result.FallbackAssetKey.Should().Be("pos-generic");
        result.ManualUploadAllowed.Should().BeTrue();
        result.UserMessageCode.Should().Be("IMAGE_SEARCH_TEMPORARILY_UNAVAILABLE");
    }

    [Fact]
    public async Task Search_OpenCircuitIsMappedToFallbackInsteadOfEscapingAsServerError()
    {
        var service = CreateService(new ThrowingHandler(new BrokenCircuitException()));

        var result = await service.SearchAsync("mountain");

        result.Status.Should().Be(ImageSearchContract.ProviderUnavailable);
        result.DegradationMode.Should().Be(ExternalCapabilityDegradationContract.SystemDefaultGraphic);
        result.Retryable.Should().BeTrue();
    }

    [Fact]
    public async Task Search_MissingAttributionIsMalformedAndReturnsNoCandidate()
    {
        var service = CreateService(new StubHandler(HttpStatusCode.OK, """
            { "results": [{
                "id": "photo-1",
                "urls": {
                  "small": "https://images.example/small.jpg",
                  "regular": "https://images.example/regular.jpg",
                  "raw": "https://images.example/raw.jpg"
                },
                "links": {
                  "html": "https://unsplash.example/photos/photo-1",
                  "download_location": "https://api.unsplash.example/photos/photo-1/download"
                },
                "user": { "name": "", "links": { "html": "https://unsplash.example/@unknown" } }
            }]}
            """));

        var result = await service.SearchAsync("mountain");

        result.Status.Should().Be(ImageSearchContract.MalformedResponse);
        result.ReasonCode.Should().Be("IMAGE_ATTRIBUTION_INCOMPLETE");
        result.Candidates.Should().BeEmpty();
    }

    [Fact]
    public async Task DisabledProviderReturnsExplicitStatusWithoutCredential()
    {
        var result = await new DisabledImageSearchService().SearchAsync("mountain");

        result.Status.Should().Be(ImageSearchContract.Disabled);
        result.ReasonCode.Should().Be("IMAGE_SEARCH_LIVE_DISABLED");
        result.Candidates.Should().BeEmpty();
        result.DegradationMode.Should().Be(ExternalCapabilityDegradationContract.SystemDefaultGraphic);
        result.FallbackAssetKey.Should().Be("pos-generic");
        result.ManualUploadAllowed.Should().BeTrue();
    }

    private static UnsplashImageSearchService CreateService(HttpMessageHandler handler)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Unsplash:AccessKey"] = "test-access-key"
        }).Build();
        return new UnsplashImageSearchService(
            new HttpClient(handler),
            configuration,
            NullLogger<UnsplashImageSearchService>.Instance);
    }

    private sealed class StubHandler(HttpStatusCode statusCode, string payload) : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }
        public string? AuthorizationScheme { get; private set; }
        public string? AuthorizationParameter { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            AuthorizationScheme = request.Headers.Authorization?.Scheme;
            AuthorizationParameter = request.Headers.Authorization?.Parameter;
            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class ThrowingHandler(Exception exception) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) => Task.FromException<HttpResponseMessage>(exception);
    }
}

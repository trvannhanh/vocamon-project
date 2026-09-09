using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.ExternalServices;

public sealed class DisabledImageSearchService : IImageSearchService
{
    public Task<ImageSearchResultDto> SearchAsync(
        string query,
        int limit = 5,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(query))
            throw new ArgumentException("Image search query is required.", nameof(query));
        return Task.FromResult(new ImageSearchResultDto
        {
            ProviderCode = "DISABLED_LOCAL",
            ProviderVersion = "1",
            Status = ImageSearchContract.Disabled,
            ReasonCode = "IMAGE_SEARCH_LIVE_DISABLED",
            Retryable = false,
            DegradationMode = ExternalCapabilityDegradationContract.SystemDefaultGraphic,
            FallbackAssetKey = "pos-generic",
            ManualUploadAllowed = true,
            UserMessageCode = "IMAGE_SEARCH_TEMPORARILY_UNAVAILABLE"
        });
    }
}

using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;

namespace WordSoul.Infrastructure.ExternalServices;

/// <summary>Default no-egress implementation until the provider release gate is satisfied.</summary>
public sealed class DisabledAiVocabularyContentService : IAiVocabularyContentService
{
    public AiVocabularyGenerationProfile GenerationProfile { get; } = new(
        "DISABLED_LOCAL",
        "none",
        AiVocabularyContentContract.PromptVersion,
        AiVocabularyContentContract.Version,
        AiVocabularyQualityPolicy.Version);

    public Task<AiVocabularyGenerationResultDto> GenerateVocabularyMetadataAsync(
        IReadOnlyList<AiVocabularyGenerationItemDto> items,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new AiVocabularyGenerationResultDto
        {
            ProviderCode = GenerationProfile.ProviderCode,
            ModelVersion = GenerationProfile.ModelVersion,
            PromptVersion = GenerationProfile.PromptVersion,
            ContractVersion = GenerationProfile.ContractVersion,
            QualityPolicyVersion = GenerationProfile.QualityPolicyVersion,
            Status = AiVocabularyContentContract.Failed,
            IssueCodes = [ExternalCapabilityDegradationContract.TemporarilyUnavailable],
            Items = items.Select(item => new AiVocabularyItemResultDto
            {
                RequestItemId = item.RequestItemId,
                Headword = item.Headword,
                Status = AiVocabularyContentContract.Invalid,
                ReasonCode = ExternalCapabilityDegradationContract.TemporarilyUnavailable
            }).ToList(),
            DegradationMode = ExternalCapabilityDegradationContract.ManualEntryOnly,
            ManualEntryAllowed = true,
            UserMessageCode = ExternalCapabilityDegradationContract.TemporarilyUnavailable
        });
    }
}

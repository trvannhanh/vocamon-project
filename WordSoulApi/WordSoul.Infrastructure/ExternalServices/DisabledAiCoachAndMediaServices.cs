using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.ExternalServices;

public sealed class DisabledAiLanguageCoachService : IAiLanguageCoachService
{
    public AiVocabularyGenerationProfile GenerationProfile { get; } = new(
        "DISABLED_LOCAL",
        "disabled",
        AiLanguageCoachContract.PromptVersion,
        AiLanguageCoachContract.Version,
        AiLanguageCoachContract.QualityPolicyVersion);

    public Task<AiSentenceEvaluationResultDto> EvaluateSentenceAsync(
        AiSentenceEvaluationRequestDto request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new AiSentenceEvaluationResultDto
        {
            ProviderCode = GenerationProfile.ProviderCode,
            ModelVersion = GenerationProfile.ModelVersion,
            Status = AiLanguageCoachContract.Disabled,
            ReasonCode = ExternalCapabilityDegradationContract.TemporarilyUnavailable,
            DegradationMode = ExternalCapabilityDegradationContract.ManualEntryOnly,
            UserMessageCode = ExternalCapabilityDegradationContract.TemporarilyUnavailable
        });

    public Task<AiConfusionExplanationResultDto> ExplainConfusionAsync(
        AiConfusionExplanationRequestDto request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new AiConfusionExplanationResultDto
        {
            ProviderCode = GenerationProfile.ProviderCode,
            ModelVersion = GenerationProfile.ModelVersion,
            Status = AiLanguageCoachContract.Disabled,
            ReasonCode = ExternalCapabilityDegradationContract.TemporarilyUnavailable,
            DegradationMode = ExternalCapabilityDegradationContract.ManualEntryOnly,
            UserMessageCode = ExternalCapabilityDegradationContract.TemporarilyUnavailable
        });
}

public sealed class DisabledAiImageGenerationService : IAiImageGenerationService
{
    public AiVocabularyGenerationProfile GenerationProfile { get; } = new(
        "DISABLED_LOCAL",
        "disabled",
        "IMAGE-GEN-1.0",
        AiMediaContract.Version,
        "MEDIA-SAFETY-1.0");

    public Task<AiImageGenerationResultDto> GenerateImageAsync(
        AiImageGenerationRequestDto request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new AiImageGenerationResultDto
        {
            ProviderCode = GenerationProfile.ProviderCode,
            ModelVersion = GenerationProfile.ModelVersion,
            Status = AiMediaContract.Disabled,
            ReasonCode = ExternalCapabilityDegradationContract.TemporarilyUnavailable,
            DegradationMode = ExternalCapabilityDegradationContract.SystemDefaultGraphic,
            UserMessageCode = ExternalCapabilityDegradationContract.TemporarilyUnavailable
        });
}

public sealed class DisabledAiMusicGenerationService : IAiMusicGenerationService
{
    public AiVocabularyGenerationProfile GenerationProfile { get; } = new(
        "DISABLED_LOCAL",
        "disabled",
        "MUSIC-GEN-1.0",
        AiMediaContract.Version,
        "MEDIA-SAFETY-1.0");

    public Task<AiMusicGenerationResultDto> GenerateMusicAsync(
        AiMusicGenerationRequestDto request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new AiMusicGenerationResultDto
        {
            ProviderCode = GenerationProfile.ProviderCode,
            ModelVersion = GenerationProfile.ModelVersion,
            Status = AiMediaContract.Disabled,
            ReasonCode = ExternalCapabilityDegradationContract.TemporarilyUnavailable,
            DegradationMode = ExternalCapabilityDegradationContract.ManualEntryOnly,
            UserMessageCode = ExternalCapabilityDegradationContract.TemporarilyUnavailable
        });
}

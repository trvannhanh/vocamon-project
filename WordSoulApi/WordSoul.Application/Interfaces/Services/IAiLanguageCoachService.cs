using WordSoul.Application.DTOs.Vocabulary;

namespace WordSoul.Application.Interfaces.Services;

public interface IAiLanguageCoachService
{
    AiVocabularyGenerationProfile GenerationProfile { get; }

    Task<AiSentenceEvaluationResultDto> EvaluateSentenceAsync(
        AiSentenceEvaluationRequestDto request,
        CancellationToken cancellationToken = default);

    Task<AiConfusionExplanationResultDto> ExplainConfusionAsync(
        AiConfusionExplanationRequestDto request,
        CancellationToken cancellationToken = default);
}

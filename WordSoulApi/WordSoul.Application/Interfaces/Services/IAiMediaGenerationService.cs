using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.DTOs.Vocabulary;

namespace WordSoul.Application.Interfaces.Services;

public interface IAiImageGenerationService
{
    AiVocabularyGenerationProfile GenerationProfile { get; }

    Task<AiImageGenerationResultDto> GenerateImageAsync(
        AiImageGenerationRequestDto request,
        CancellationToken cancellationToken = default);
}

public interface IAiMusicGenerationService
{
    AiVocabularyGenerationProfile GenerationProfile { get; }

    Task<AiMusicGenerationResultDto> GenerateMusicAsync(
        AiMusicGenerationRequestDto request,
        CancellationToken cancellationToken = default);
}

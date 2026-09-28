using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.Services;

public sealed class AiBudgetedVocabularyContentService(
    IAiVocabularyContentService inner,
    IAiUsageBudgetService budget) : IAiVocabularyContentService
{
    public AiVocabularyGenerationProfile GenerationProfile => inner.GenerationProfile;

    public async Task<AiVocabularyGenerationResultDto> GenerateVocabularyMetadataAsync(
        IReadOnlyList<AiVocabularyGenerationItemDto> items,
        CancellationToken cancellationToken = default)
    {
        if (items.Count == 0)
            return await inner.GenerateVocabularyMetadataAsync(items, cancellationToken);

        var reservation = await budget.ReserveAsync(GenerationProfile, items.Count, cancellationToken);
        AiVocabularyGenerationResultDto result;
        try
        {
            result = await inner.GenerateVocabularyMetadataAsync(items, cancellationToken);
        }
        catch
        {
            await budget.FailAsync(reservation, CancellationToken.None);
            throw;
        }

        await budget.CompleteAsync(
            reservation, result.GenerationCostTokens, result.Status, cancellationToken);
        return result;
    }
}

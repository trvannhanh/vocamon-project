using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.Services;

public sealed class AiBudgetedLanguageCoachService(
    IAiLanguageCoachService inner,
    IAiUsageBudgetService budget,
    IOptions<AiMetricsOptions> metricsOptions) : IAiLanguageCoachService
{
    private readonly AiMetricsOptions _metrics = metricsOptions.Value;

    public AiVocabularyGenerationProfile GenerationProfile => inner.GenerationProfile;

    public Task<AiSentenceEvaluationResultDto> EvaluateSentenceAsync(
        AiSentenceEvaluationRequestDto request,
        CancellationToken cancellationToken = default) =>
        ExecuteWithBudgetAsync(
            () => inner.EvaluateSentenceAsync(request, cancellationToken),
            result => result.GenerationCostTokens,
            result => result.Status,
            cancellationToken);

    public Task<AiConfusionExplanationResultDto> ExplainConfusionAsync(
        AiConfusionExplanationRequestDto request,
        CancellationToken cancellationToken = default) =>
        ExecuteWithBudgetAsync(
            () => inner.ExplainConfusionAsync(request, cancellationToken),
            result => result.GenerationCostTokens,
            result => result.Status,
            cancellationToken);

    private async Task<TResult> ExecuteWithBudgetAsync<TResult>(
        Func<Task<TResult>> action,
        Func<TResult, int> getTokens,
        Func<TResult, string> getStatus,
        CancellationToken cancellationToken)
    {
        var estimatedMicroUsd = checked((long)_metrics.ReasoningReservedTokensUpperBound * _metrics.ReasoningMicroUsdPerToken);
        var reservation = await budget.ReserveFixedCostAsync(
            GenerationProfile,
            requestedItemCount: 1,
            estimatedMicroUsd,
            _metrics.ReasoningReservedTokensUpperBound,
            cancellationToken);

        TResult result;
        try
        {
            result = await action();
        }
        catch
        {
            await budget.FailAsync(reservation, CancellationToken.None);
            throw;
        }

        var actualTokens = Math.Max(0, getTokens(result));
        var actualMicroUsd = actualTokens > 0
            ? checked((long)actualTokens * _metrics.ReasoningMicroUsdPerToken)
            : 0;
        await budget.CompleteFixedCostAsync(
            reservation,
            actualMicroUsd,
            actualTokens,
            getStatus(result),
            cancellationToken);
        return result;
    }
}

public sealed class CachedAiLanguageCoachService(
    IAiLanguageCoachService inner,
    IDistributedCache cache,
    ILogger<CachedAiLanguageCoachService> logger) : IAiLanguageCoachService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromDays(30);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public AiVocabularyGenerationProfile GenerationProfile => inner.GenerationProfile;

    public Task<AiSentenceEvaluationResultDto> EvaluateSentenceAsync(
        AiSentenceEvaluationRequestDto request,
        CancellationToken cancellationToken = default) =>
        inner.EvaluateSentenceAsync(request, cancellationToken);

    public async Task<AiConfusionExplanationResultDto> ExplainConfusionAsync(
        AiConfusionExplanationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = BuildConfusionCacheKey(request);
        try
        {
            var cachedJson = await cache.GetStringAsync(cacheKey, cancellationToken);
            if (!string.IsNullOrWhiteSpace(cachedJson))
            {
                var cached = JsonSerializer.Deserialize<AiConfusionExplanationResultDto>(cachedJson, JsonOptions);
                if (cached is not null && cached.Status == AiLanguageCoachContract.Succeeded)
                {
                    return new AiConfusionExplanationResultDto
                    {
                        ContractVersion = cached.ContractVersion,
                        ProviderCode = cached.ProviderCode,
                        ModelVersion = cached.ModelVersion,
                        Status = cached.Status,
                        CoreDifferenceVi = cached.CoreDifferenceVi,
                        TargetWordExample = cached.TargetWordExample,
                        ConfusedWordExample = cached.ConfusedWordExample,
                        MemoryTipVi = cached.MemoryTipVi,
                        GenerationCostTokens = 0,
                        CacheHit = true
                    };
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "AI confusion cache read unavailable; falling back to provider.");
        }

        var fresh = await inner.ExplainConfusionAsync(request, cancellationToken);
        if (fresh.Status == AiLanguageCoachContract.Succeeded)
        {
            try
            {
                var json = JsonSerializer.Serialize(fresh, JsonOptions);
                await cache.SetStringAsync(
                    cacheKey,
                    json,
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = CacheTtl },
                    cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "AI confusion cache write failed.");
            }
        }

        return fresh;
    }

    private string BuildConfusionCacheKey(AiConfusionExplanationRequestDto request)
    {
        var normalized = string.Join('|',
            GenerationProfile.ModelVersion,
            GenerationProfile.PromptVersion,
            request.TargetWord.Trim().ToLowerInvariant(),
            request.ConfusedWithWord.Trim().ToLowerInvariant(),
            request.ContextSentence?.Trim().ToLowerInvariant() ?? string.Empty);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
        return $"ai:coach:confusion:v1:{hash}";
    }
}

public sealed class AiBudgetedImageGenerationService(
    IAiImageGenerationService inner,
    IAiUsageBudgetService budget,
    IOptions<AiMetricsOptions> metricsOptions) : IAiImageGenerationService
{
    private readonly AiMetricsOptions _metrics = metricsOptions.Value;

    public AiVocabularyGenerationProfile GenerationProfile => inner.GenerationProfile;

    public async Task<AiImageGenerationResultDto> GenerateImageAsync(
        AiImageGenerationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var reservation = await budget.ReserveFixedCostAsync(
            GenerationProfile,
            requestedItemCount: 1,
            _metrics.ImageGenerationMicroUsd,
            reservedTokens: 0,
            cancellationToken);

        AiImageGenerationResultDto result;
        try
        {
            result = await inner.GenerateImageAsync(request, cancellationToken);
        }
        catch
        {
            await budget.FailAsync(reservation, CancellationToken.None);
            throw;
        }

        var actualMicroUsd = result.Status == AiMediaContract.Succeeded
            ? _metrics.ImageGenerationMicroUsd
            : reservation.ReservedMicroUsd;
        await budget.CompleteFixedCostAsync(
            reservation,
            actualMicroUsd,
            actualTokens: 0,
            result.Status,
            cancellationToken);
        return result;
    }
}

public sealed class AiBudgetedMusicGenerationService(
    IAiMusicGenerationService inner,
    IAiUsageBudgetService budget,
    IOptions<AiMetricsOptions> metricsOptions) : IAiMusicGenerationService
{
    private readonly AiMetricsOptions _metrics = metricsOptions.Value;

    public AiVocabularyGenerationProfile GenerationProfile => inner.GenerationProfile;

    public async Task<AiMusicGenerationResultDto> GenerateMusicAsync(
        AiMusicGenerationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var reservation = await budget.ReserveFixedCostAsync(
            GenerationProfile,
            requestedItemCount: 1,
            _metrics.MusicGenerationMicroUsd,
            reservedTokens: 0,
            cancellationToken);

        AiMusicGenerationResultDto result;
        try
        {
            result = await inner.GenerateMusicAsync(request, cancellationToken);
        }
        catch
        {
            await budget.FailAsync(reservation, CancellationToken.None);
            throw;
        }

        var actualMicroUsd = result.Status == AiMediaContract.Succeeded
            ? _metrics.MusicGenerationMicroUsd
            : reservation.ReservedMicroUsd;
        await budget.CompleteFixedCostAsync(
            reservation,
            actualMicroUsd,
            actualTokens: 0,
            result.Status,
            cancellationToken);
        return result;
    }
}

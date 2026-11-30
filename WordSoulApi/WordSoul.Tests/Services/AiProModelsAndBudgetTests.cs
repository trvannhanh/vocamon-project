using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WordSoul.Application.Common;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Exceptions;
using WordSoul.Infrastructure.ExternalServices;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M12CrossFunctional")]
public sealed class AiProModelsAndBudgetTests
{
    private static readonly DateTime Now = new(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task FixedCostBudget_TracksImageAndMusicWithinSameMonthlyPoolAndBlocksOverflow()
    {
        await using var db = CreateContext();
        var budget = CreateBudgetService(db, monthlyMicroUsd: 120_000);
        var imageProfile = new AiVocabularyGenerationProfile("GOOGLE_GEMINI", "gemini-nano-banana-2.1", "IMAGE-GEN-1.0", AiMediaContract.Version, "MEDIA-SAFETY-1.0");
        var musicProfile = new AiVocabularyGenerationProfile("GOOGLE_GEMINI", "lyria-3.5", "MUSIC-GEN-1.0", AiMediaContract.Version, "MEDIA-SAFETY-1.0");

        // 1 image ($0.0336) + 1 song ($0.08) = $0.1136 (113,600 micro-USD) <= 120,000
        var imgRes = await budget.ReserveFixedCostAsync(imageProfile, 1, 33_600);
        await budget.CompleteFixedCostAsync(imgRes, 33_600, 0, AiMediaContract.Succeeded);

        var songRes = await budget.ReserveFixedCostAsync(musicProfile, 1, 80_000);
        await budget.CompleteFixedCostAsync(songRes, 80_000, 0, AiMediaContract.Succeeded);

        // Next image ($0.0336) would push to 147,200 > 120,000 -> blocked
        await FluentActions.Invoking(() => budget.ReserveFixedCostAsync(imageProfile, 1, 33_600))
            .Should().ThrowAsync<AiMonthlyBudgetExceededException>();
    }

    [Fact]
    public async Task GeminiLanguageCoach_EvaluateSentence_SendsThinkingLevelAndSkipsThoughtParts()
    {
        var payload = JsonSerializer.Serialize(new
        {
            usageMetadata = new { totalTokenCount = 180 },
            candidates = new[]
            {
                new
                {
                    finishReason = "STOP",
                    safetyRatings = new[]
                    {
                        new { category = "HARM_CATEGORY_HARASSMENT", probability = "NEGLIGIBLE" },
                        new { category = "HARM_CATEGORY_HATE_SPEECH", probability = "NEGLIGIBLE" }
                    },
                    content = new
                    {
                        parts = new object[]
                        {
                            new { thought = true, text = "internal reasoning" },
                            new
                            {
                                text = JsonSerializer.Serialize(new
                                {
                                    usedTargetWordCorrectly = true,
                                    grammarScore = 92,
                                    naturalnessScore = 88,
                                    correctedSentence = "Her resilience helped her recover quickly.",
                                    vietnameseFeedback = "Bạn dùng từ đúng ngữ cảnh.",
                                    tip = "Thử kết hợp với động từ build resilience."
                                })
                            }
                        }
                    }
                }
            }
        });
        var handler = new StubHandler(_ => JsonResponse(payload));
        var service = new GeminiLanguageCoachService(
            new HttpClient(handler),
            Options.Create(DefaultGeminiOptions()),
            NullLogger<GeminiLanguageCoachService>.Instance);

        var result = await service.EvaluateSentenceAsync(new AiSentenceEvaluationRequestDto(
            "resilience",
            "Her resilience help her recover quickly.",
            "B2"));

        result.Status.Should().Be(AiLanguageCoachContract.Succeeded);
        result.ModelVersion.Should().Be("gemini-4-neon");
        result.UsedTargetWordCorrectly.Should().BeTrue();
        result.GrammarScore.Should().Be(92);
        result.GenerationCostTokens.Should().Be(180);
        handler.LastRequest!.RequestUri!.ToString().Should().Contain("gemini-4-neon:generateContent");
        handler.LastBody.Should().Contain("thinkingLevel").And.Contain("LOW");
    }

    [Fact]
    public async Task GeminiLanguageCoach_PiiInput_RejectedBeforeNetworkCall()
    {
        var handler = new StubHandler(_ => throw new InvalidOperationException("Should not call network."));
        var service = new GeminiLanguageCoachService(
            new HttpClient(handler),
            Options.Create(DefaultGeminiOptions()),
            NullLogger<GeminiLanguageCoachService>.Instance);

        var result = await service.EvaluateSentenceAsync(new AiSentenceEvaluationRequestDto(
            "resilience",
            "Contact me at learner@example.com for details."));

        handler.CallCount.Should().Be(0);
        result.Status.Should().Be(AiLanguageCoachContract.Rejected);
    }

    [Fact]
    public async Task CachedAndBudgetedLanguageCoach_ExplainConfusion_CachesSecondCallWithoutChargingBudget()
    {
        await using var db = CreateContext();
        var budget = CreateBudgetService(db, monthlyMicroUsd: 9_000_000);
        var metricsOpts = Options.Create(new AiMetricsOptions());
        var providerPayload = JsonSerializer.Serialize(new
        {
            usageMetadata = new { totalTokenCount = 120 },
            candidates = new[]
            {
                new
                {
                    finishReason = "STOP",
                    content = new
                    {
                        parts = new[]
                        {
                            new
                            {
                                text = JsonSerializer.Serialize(new
                                {
                                    coreDifferenceVi = "Affect là động từ (tác động), effect thường là danh từ (kết quả).",
                                    targetWordExample = "Weather can affect your mood.",
                                    confusedWordExample = "The effect was immediate.",
                                    memoryTipVi = "A = Action (Affect), E = End result (Effect)."
                                })
                            }
                        }
                    }
                }
            }
        });
        var handler = new StubHandler(_ => JsonResponse(providerPayload));
        var inner = new GeminiLanguageCoachService(
            new HttpClient(handler),
            Options.Create(DefaultGeminiOptions()),
            NullLogger<GeminiLanguageCoachService>.Instance);
        var budgeted = new AiBudgetedLanguageCoachService(inner, budget, metricsOpts);
        IDistributedCache cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
        var cachedCoach = new CachedAiLanguageCoachService(
            budgeted, cache, NullLogger<CachedAiLanguageCoachService>.Instance);

        var req = new AiConfusionExplanationRequestDto("affect", "effect");
        var first = await cachedCoach.ExplainConfusionAsync(req);
        var second = await cachedCoach.ExplainConfusionAsync(req);

        first.Status.Should().Be(AiLanguageCoachContract.Succeeded);
        first.CacheHit.Should().BeFalse();
        first.GenerationCostTokens.Should().Be(120);

        second.Status.Should().Be(AiLanguageCoachContract.Succeeded);
        second.CacheHit.Should().BeTrue();
        second.GenerationCostTokens.Should().Be(0);
        second.CoreDifferenceVi.Should().Contain("Affect");

        handler.CallCount.Should().Be(1);
        db.AiProviderUsageRecords.Should().HaveCount(1);
        (await db.AiProviderUsageRecords.SingleAsync()).FinalMicroUsd.Should().Be(120 * 15);
    }

    [Fact]
    public async Task GeminiImageGeneration_WithReferenceImage_DecodesPngAndChargesFixedCost()
    {
        await using var db = CreateContext();
        var budget = CreateBudgetService(db, monthlyMicroUsd: 9_000_000);
        var metricsOpts = Options.Create(new AiMetricsOptions());
        var expectedBytes = Encoding.UTF8.GetBytes("fake-png-bytes");
        var responseJson = JsonSerializer.Serialize(new
        {
            candidates = new[]
            {
                new
                {
                    finishReason = "STOP",
                    content = new
                    {
                        parts = new[]
                        {
                            new
                            {
                                inlineData = new
                                {
                                    mimeType = "image/png",
                                    data = Convert.ToBase64String(expectedBytes)
                                }
                            }
                        }
                    }
                }
            }
        });
        var handler = new StubHandler(_ => JsonResponse(responseJson));
        var inner = new GeminiImageGenerationService(
            new HttpClient(handler),
            Options.Create(DefaultGeminiOptions()),
            metricsOpts,
            NullLogger<GeminiImageGenerationService>.Instance);
        var budgeted = new AiBudgetedImageGenerationService(inner, budget, metricsOpts);

        var result = await budgeted.GenerateImageAsync(new AiImageGenerationRequestDto(
            "Evolve this fire fox pet into stage 2 with glowing golden armor, 16-bit pixel art",
            AspectRatio: "1:1",
            ImageSize: "1K",
            ReferenceImages: [new AiImageReferenceDto(Convert.ToBase64String(expectedBytes), "image/png")]));

        result.Status.Should().Be(AiMediaContract.Succeeded);
        result.ModelVersion.Should().Be("gemini-nano-banana-2.1");
        result.ImageBytes.Should().Equal(expectedBytes);
        result.EstimatedCostMicroUsd.Should().Be(33_600);
        handler.LastRequest!.RequestUri!.ToString().Should().Contain("gemini-nano-banana-2.1:generateContent");
        handler.LastBody.Should().Contain("inlineData").And.Contain("IMAGE");
        (await db.AiProviderUsageRecords.SingleAsync()).FinalMicroUsd.Should().Be(33_600);
    }

    [Fact]
    public async Task GeminiMusicGeneration_CallsInteractionsApiAndParsesMp3AndLyrics()
    {
        await using var db = CreateContext();
        var budget = CreateBudgetService(db, monthlyMicroUsd: 9_000_000);
        var metricsOpts = Options.Create(new AiMetricsOptions());
        var expectedMp3 = Encoding.UTF8.GetBytes("fake-mp3-bytes");
        var responseJson = JsonSerializer.Serialize(new
        {
            output_audio = new
            {
                mimeType = "audio/mp3",
                data = Convert.ToBase64String(expectedMp3)
            },
            output_text = "[Instrumental Lo-Fi Loop]"
        });
        var handler = new StubHandler(_ => JsonResponse(responseJson));
        var inner = new GeminiMusicGenerationService(
            new HttpClient(handler),
            Options.Create(DefaultGeminiOptions()),
            metricsOpts,
            NullLogger<GeminiMusicGenerationService>.Instance);
        var budgeted = new AiBudgetedMusicGenerationService(inner, budget, metricsOpts);

        var result = await budgeted.GenerateMusicAsync(new AiMusicGenerationRequestDto(
            "Calm medieval lo-fi study music for fantasy library",
            UseClipPreview: false));

        result.Status.Should().Be(AiMediaContract.Succeeded);
        result.ModelVersion.Should().Be("lyria-3.5");
        result.MimeType.Should().Be("audio/mp3");
        result.AudioBytes.Should().Equal(expectedMp3);
        result.LyricsText.Should().Be("[Instrumental Lo-Fi Loop]");
        result.EstimatedCostMicroUsd.Should().Be(80_000);
        handler.LastRequest!.RequestUri!.ToString().Should().EndWith("/v1beta/interactions");
        (await db.AiProviderUsageRecords.SingleAsync()).FinalMicroUsd.Should().Be(80_000);
    }

    [Fact]
    public async Task DisabledServices_ReturnDisabledContractWithoutNetwork()
    {
        var coach = new DisabledAiLanguageCoachService();
        var image = new DisabledAiImageGenerationService();
        var music = new DisabledAiMusicGenerationService();

        (await coach.EvaluateSentenceAsync(new("test", "This is a test."))).Status.Should().Be(AiLanguageCoachContract.Disabled);
        (await image.GenerateImageAsync(new("pixel fox"))).Status.Should().Be(AiMediaContract.Disabled);
        (await music.GenerateMusicAsync(new("lofi study"))).Status.Should().Be(AiMediaContract.Disabled);
    }

    private static GeminiOptions DefaultGeminiOptions() => new()
    {
        ApiKey = "test-key",
        Model = "gemini-3.5-flash-lite",
        ReasoningModel = "gemini-4-neon",
        ReasoningThinkingLevel = "LOW",
        ImageModel = "gemini-nano-banana-2.1",
        MusicModel = "lyria-3.5",
        MusicClipModel = "lyria-3-clip-preview",
        SafetyThreshold = "BLOCK_LOW_AND_ABOVE"
    };

    private static AiUsageBudgetService CreateBudgetService(WordSoulDbContext db, long monthlyMicroUsd) => new(
        db,
        new FixedTimeProvider(Now),
        Options.Create(new AiMetricsOptions
        {
            MonthlyBudgetMicroUsd = monthlyMicroUsd,
            WarningThresholdPercent = 80,
            ReservedTokensPerItemUpperBound = 20_000,
            MicroUsdPerToken = 1,
            ReasoningMicroUsdPerToken = 15,
            ReasoningReservedTokensUpperBound = 4_000,
            ImageGenerationMicroUsd = 33_600,
            MusicGenerationMicroUsd = 80_000,
            PricingVersion = "AI_PRO_10USD_V1"
        }));

    private static WordSoulDbContext CreateContext() => new(
        new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase($"ai-pro-{Guid.NewGuid():N}")
            .Options);

    private static HttpResponseMessage JsonResponse(string json) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
    };

    private sealed class FixedTimeProvider(DateTime utcNow) : ITimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> response) : HttpMessageHandler
    {
        public int CallCount { get; private set; }
        public HttpRequestMessage? LastRequest { get; private set; }
        public string LastBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            LastRequest = request;
            LastBody = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);
            return response(request);
        }
    }
}

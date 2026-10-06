using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using WordSoul.Application.Common;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M02CrossFunctional")]
public sealed class AiUsageBudgetServiceTests
{
    private static readonly DateTime Now = new(2026, 9, 28, 12, 0, 0, DateTimeKind.Utc);
    private static readonly AiVocabularyGenerationProfile Profile = new(
        "GOOGLE_GEMINI", "model-v1", "prompt-v1", "contract-v1", "quality-v1");

    [Fact]
    public async Task Reserve_WhenMonthlyBudgetIsExhausted_PersistsBlockedAuditAndThrows()
    {
        await using var db = CreateContext();
        db.AiProviderUsageRecords.Add(new()
        {
            PeriodMonth = "2026-09",
            ProviderCode = Profile.ProviderCode,
            ModelVersion = Profile.ModelVersion,
            PromptVersion = Profile.PromptVersion,
            QualityPolicyVersion = Profile.QualityPolicyVersion,
            PricingVersion = "test-pricing",
            RequestedItemCount = 1,
            ReservedTokens = 100,
            ActualTokens = 90_000,
            ReservedMicroUsd = 90_000,
            FinalMicroUsd = 90_000,
            Status = AiVocabularyContentContract.Succeeded,
            StartedAtUtc = Now
        });
        await db.SaveChangesAsync();
        var service = Service(db, budget: 100_000, microUsdPerToken: 1);

        var action = () => service.ReserveAsync(Profile, 1);

        var error = await action.Should().ThrowAsync<AiMonthlyBudgetExceededException>();
        error.Which.Code.Should().Be(ErrorCodes.AiMonthlyBudgetExceeded);
        db.AiProviderUsageRecords.Should().ContainSingle(record =>
            record.Status == "BLOCKED" && record.ThresholdCode == ErrorCodes.AiMonthlyBudgetExceeded);
    }

    [Fact]
    public async Task BudgetedProvider_WhenReservationIsBlocked_DoesNotCallProvider()
    {
        await using var db = CreateContext();
        db.AiProviderUsageRecords.Add(new()
        {
            PeriodMonth = "2026-09", ProviderCode = Profile.ProviderCode,
            ModelVersion = "v", PromptVersion = "p", QualityPolicyVersion = "q",
            PricingVersion = "test-pricing", RequestedItemCount = 1, ReservedTokens = 1,
            ActualTokens = 100_000, ReservedMicroUsd = 100_000, FinalMicroUsd = 100_000,
            Status = AiVocabularyContentContract.Succeeded, StartedAtUtc = Now
        });
        await db.SaveChangesAsync();
        var budget = Service(db, budget: 100_000, microUsdPerToken: 1);
        var provider = new Mock<IAiVocabularyContentService>();
        provider.SetupGet(item => item.GenerationProfile).Returns(Profile);
        var wrapper = new AiBudgetedVocabularyContentService(provider.Object, budget);

        await FluentActions.Invoking(() => wrapper.GenerateVocabularyMetadataAsync([
                new AiVocabularyGenerationItemDto("item-001", "hello")]))
            .Should().ThrowAsync<AiMonthlyBudgetExceededException>();

        provider.Verify(item => item.GenerateVocabularyMetadataAsync(
            It.IsAny<IReadOnlyList<AiVocabularyGenerationItemDto>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Reserve_UsesOneMonthlyBudgetAcrossProviders()
    {
        await using var db = CreateContext();
        db.AiProviderUsageRecords.Add(new()
        {
            PeriodMonth = "2026-09", ProviderCode = "ANOTHER_PROVIDER",
            ModelVersion = "v", PromptVersion = "p", QualityPolicyVersion = "q",
            PricingVersion = "test-pricing", RequestedItemCount = 1, ReservedTokens = 1,
            ActualTokens = 90_000, ReservedMicroUsd = 90_000, FinalMicroUsd = 90_000,
            Status = AiVocabularyContentContract.Succeeded, StartedAtUtc = Now
        });
        await db.SaveChangesAsync();
        var service = Service(db, budget: 100_000, microUsdPerToken: 1);

        await FluentActions.Invoking(() => service.ReserveAsync(Profile, 1))
            .Should().ThrowAsync<AiMonthlyBudgetExceededException>();
    }

    [Fact]
    public async Task Complete_ReconcilesReservationWithActualTokensAndKeepsNoContentOrUserData()
    {
        await using var db = CreateContext();
        var service = Service(db, budget: 100_000, microUsdPerToken: 2);

        var reservation = await service.ReserveAsync(Profile, 2);
        await service.CompleteAsync(reservation, 42, AiVocabularyContentContract.Succeeded);

        var record = await db.AiProviderUsageRecords.SingleAsync();
        record.ReservedTokens.Should().Be(40_000);
        record.ActualTokens.Should().Be(42);
        record.FinalMicroUsd.Should().Be(84);
        record.GetType().GetProperties().Select(property => property.Name)
            .Should().NotContain(name => name.Contains("User", StringComparison.OrdinalIgnoreCase) ||
                                         name.Contains("Content", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Complete_WhenProviderUsageIsUnknown_KeepsReservedEstimate()
    {
        await using var db = CreateContext();
        var service = Service(db, budget: 100_000, microUsdPerToken: 2);

        var reservation = await service.ReserveAsync(Profile, 2);
        await service.CompleteAsync(reservation, 0, AiVocabularyContentContract.Failed);

        var record = await db.AiProviderUsageRecords.SingleAsync();
        record.ActualTokens.Should().Be(0);
        record.FinalMicroUsd.Should().Be(80_000);
        record.Status.Should().Be(AiVocabularyContentContract.Failed);
    }

    [Fact]
    public async Task Reserve_CrossingEightyPercent_RecordsSingleWarningThreshold()
    {
        await using var db = CreateContext();
        db.AiProviderUsageRecords.Add(new()
        {
            PeriodMonth = "2026-09", ProviderCode = Profile.ProviderCode,
            ModelVersion = "v", PromptVersion = "p", QualityPolicyVersion = "q",
            PricingVersion = "test-pricing", RequestedItemCount = 1, ReservedTokens = 1,
            ActualTokens = 70_000, ReservedMicroUsd = 70_000, FinalMicroUsd = 70_000,
            Status = AiVocabularyContentContract.Succeeded, StartedAtUtc = Now
        });
        await db.SaveChangesAsync();
        var service = Service(db, budget: 100_000, microUsdPerToken: 1);

        var first = await service.ReserveAsync(Profile, 1);
        await service.CompleteAsync(first, 5_000, AiVocabularyContentContract.Succeeded);
        var second = await service.ReserveAsync(Profile, 1);

        first.WarningThresholdCrossed.Should().BeTrue();
        second.WarningThresholdCrossed.Should().BeFalse();
        db.AiProviderUsageRecords.Count(record =>
            record.ThresholdCode == AiMetricsPolicy.BudgetWarningCode).Should().Be(1);
    }

    [Fact]
    public async Task Complete_WhenActualCostCrossesEightyPercent_RecordsWarning()
    {
        await using var db = CreateContext();
        db.AiProviderUsageRecords.Add(new()
        {
            PeriodMonth = "2026-09", ProviderCode = Profile.ProviderCode,
            ModelVersion = "v", PromptVersion = "p", QualityPolicyVersion = "q",
            PricingVersion = "test-pricing", RequestedItemCount = 1, ReservedTokens = 1,
            ActualTokens = 700_000, ReservedMicroUsd = 700_000, FinalMicroUsd = 700_000,
            Status = AiVocabularyContentContract.Succeeded, StartedAtUtc = Now
        });
        await db.SaveChangesAsync();
        var service = Service(db, budget: 1_000_000, microUsdPerToken: 1);

        var reservation = await service.ReserveAsync(Profile, 1);
        await service.CompleteAsync(reservation, 150_000, AiVocabularyContentContract.Succeeded);

        db.AiProviderUsageRecords.Count(record =>
            record.ThresholdCode == AiMetricsPolicy.BudgetWarningCode).Should().Be(1);
    }

    private static AiUsageBudgetService Service(
        WordSoulDbContext db,
        long budget,
        long microUsdPerToken) => new(
        db,
        new FixedTimeProvider(Now),
        Options.Create(new AiMetricsOptions
        {
            MonthlyBudgetMicroUsd = budget,
            WarningThresholdPercent = 80,
            ReservedTokensPerItemUpperBound = AiMetricsPolicy.MinimumReservedTokensPerItemUpperBound,
            MicroUsdPerToken = microUsdPerToken,
            PricingVersion = "test-pricing"
        }));

    private static WordSoulDbContext CreateContext() => new(
        new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase($"ai-budget-{Guid.NewGuid():N}")
            .Options);

    private sealed class FixedTimeProvider(DateTime utcNow) : ITimeProvider
    {
        public DateTime UtcNow { get; } = utcNow;
    }
}

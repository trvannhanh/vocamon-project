using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M02CrossFunctional")]
public sealed class AiMetricsServiceTests
{
    private static readonly DateTime Start = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Get_CalculatesBalancedFinalizedRatesAndAggregateCostWithoutPersonalData()
    {
        await using var db = CreateContext();
        for (var index = 0; index < 70; index++) db.AiVocabularyContentRecords.Add(Record(AiContentModerationStatus.Approved));
        for (var index = 0; index < 20; index++) db.AiVocabularyContentRecords.Add(Record(AiContentModerationStatus.Approved, edited: true));
        for (var index = 0; index < 8; index++) db.AiVocabularyContentRecords.Add(Record(AiContentModerationStatus.Rejected, reason: "QUALITY"));
        for (var index = 0; index < 2; index++) db.AiVocabularyContentRecords.Add(Record(AiContentModerationStatus.Rejected, reason: "HALLUCINATION"));
        db.AiProviderUsageRecords.Add(new AiProviderUsageRecord
        {
            PeriodMonth = "2026-09", ProviderCode = "GOOGLE_GEMINI", ModelVersion = "model-v1",
            PromptVersion = "prompt-v1", QualityPolicyVersion = "quality-v1", PricingVersion = "price-v1",
            RequestedItemCount = 100, ReservedTokens = 2_000, ActualTokens = 1_500,
            ReservedMicroUsd = 2_000, FinalMicroUsd = 1_500,
            Status = AiVocabularyContentContract.Succeeded, StartedAtUtc = Start.AddDays(1)
        });
        await db.SaveChangesAsync();
        var service = new AiMetricsService(db, Options.Create(OptionsValue()));

        var result = await service.GetAsync(Start, Start.AddMonths(1));

        result.FinalizedDrafts.Should().Be(100);
        result.DirectApprovalRate.Should().Be(70m);
        result.HumanEditRate.Should().Be(20m);
        result.QualityRejectionRate.Should().Be(8m);
        result.SafetyRejectionRate.Should().Be(2m);
        (result.DirectApprovalRate + result.HumanEditRate + result.QualityRejectionRate + result.SafetyRejectionRate)
            .Should().Be(100m);
        result.TotalTokensConsumed.Should().Be(1_500);
        result.EstimatedCostMicroUsd.Should().Be(1_500);
        result.PricingVersion.Should().Be("price-v1");
        result.AlertCodes.Should().NotContain(AiMetricsPolicy.QualityAlertCode);
    }

    [Fact]
    public async Task Get_HighQualityRejectionRate_ReturnsDegradationAlert()
    {
        await using var db = CreateContext();
        for (var index = 0; index < 8; index++) db.AiVocabularyContentRecords.Add(Record(AiContentModerationStatus.Approved));
        for (var index = 0; index < 2; index++) db.AiVocabularyContentRecords.Add(Record(AiContentModerationStatus.Rejected, reason: "QUALITY"));
        await db.SaveChangesAsync();
        var service = new AiMetricsService(db, Options.Create(OptionsValue()));

        var result = await service.GetAsync(Start, Start.AddMonths(1));

        result.QualityRejectionRate.Should().Be(20m);
        result.AlertCodes.Should().Contain(AiMetricsPolicy.QualityAlertCode);
    }

    [Fact]
    public async Task Get_WithPartialMonth_RejectsMisleadingBudgetWindow()
    {
        await using var db = CreateContext();
        var service = new AiMetricsService(db, Options.Create(OptionsValue()));

        await FluentActions.Invoking(() => service.GetAsync(Start.AddDays(1), Start.AddMonths(1)))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("AI_METRICS_PERIOD_INVALID");
    }

    private static AiVocabularyContentRecord Record(
        AiContentModerationStatus status,
        bool edited = false,
        string? reason = null)
    {
        var id = Guid.NewGuid();
        var revisions = new List<AiVocabularyContentRevision>
        {
            new() { AiVocabularyContentRecordId = id, RevisionNumber = 0, Action = "GENERATED", ActorUserId = 1,
                CreatedAtUtc = Start.AddDays(1), ContentSnapshotJson = "{}", ContentSha256 = new string('A', 64) }
        };
        if (edited)
            revisions.Add(new() { AiVocabularyContentRecordId = id, RevisionNumber = 1, Action = "EDITED", ActorUserId = 2,
                CreatedAtUtc = Start.AddDays(1), ContentSnapshotJson = "{}", ContentSha256 = new string('A', 64) });
        if (status == AiContentModerationStatus.Rejected)
            revisions.Add(new() { AiVocabularyContentRecordId = id, RevisionNumber = revisions.Count, Action = "REJECTED", ActorUserId = 2,
                CreatedAtUtc = Start.AddDays(1), ContentSnapshotJson = "{}", ContentSha256 = new string('A', 64), Reason = reason });
        return new AiVocabularyContentRecord
        {
            Id = id, RequestedByUserId = 1, RequestItemId = id.ToString("N"), Headword = "word",
            PartOfSpeech = "noun", OriginalContentJson = "{}", CurrentContentJson = "{}",
            OriginalContentSha256 = new string('A', 64), CurrentContentSha256 = new string('A', 64),
            ContractVersion = "contract", ModelName = "provider", ModelVersion = "model",
            PromptTemplateId = "prompt", QualityPolicyVersion = "quality", GeneratedAtUtc = Start.AddDays(1),
            ExpiresAtUtc = Start.AddDays(15), GenerationCostTokens = 10, ModerationStatus = status,
            CurrentRevision = revisions.Count - 1, Revisions = revisions
        };
    }

    private static AiMetricsOptions OptionsValue() => new()
    {
        MonthlyBudgetMicroUsd = 10_000,
        WarningThresholdPercent = 80,
        ReservedTokensPerItemUpperBound = AiMetricsPolicy.MinimumReservedTokensPerItemUpperBound,
        MicroUsdPerToken = 1,
        PricingVersion = "test-price"
    };

    private static WordSoulDbContext CreateContext() => new(
        new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase($"ai-metrics-{Guid.NewGuid():N}").Options);
}

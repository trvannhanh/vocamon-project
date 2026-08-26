using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using WordSoul.Application.DTOs.SRS;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Services;
using WordSoul.Application.Services.SRS;
using WordSoul.Domain.Entities;

namespace WordSoul.Tests.Acceptance;

[Trait("Suite", "M04CrossFunctional")]
public sealed class M04CrossFunctionalAcceptanceTests
{
    private static readonly DateTime Now =
        new(2026, 8, 26, 8, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void Golden_grade_range_produces_bounded_versioned_utc_schedule(int grade)
    {
        var settings = SrsAlgorithmSettings.Default with { PolicyVersion = 17 };

        var result = new SRSAlgorithm().CalculateNext(
            grade, 2.5, 6, 2, Now, settings);

        result.NewEaseFactor.Should().BeInRange(
            settings.MinEaseFactor, settings.MaxEaseFactor);
        result.NewInterval.Should().BeGreaterThanOrEqualTo(0);
        result.NextReviewDate.Kind.Should().Be(DateTimeKind.Utc);
        result.NextReviewDate.Should().Be(Now.AddDays(result.NewInterval));
    }

    [Fact]
    public async Task Invalid_policy_configuration_falls_back_to_safe_defaults_and_alerts()
    {
        var configurations = new Mock<ISystemConfigurationService>();
        configurations.Setup(x => x.GetAllConfigurationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new SystemConfiguration
                {
                    Key = SrsAlgorithmSettings.DefaultEaseFactorKey,
                    Value = "0.50", DataType = "Double"
                }
            ]);
        var logger = new Mock<ILogger<SrsAlgorithmSettingsProvider>>();
        var provider = new SrsAlgorithmSettingsProvider(configurations.Object, logger.Object);

        var settings = await provider.GetSettingsAsync();

        settings.Should().Be(SrsAlgorithmSettings.Default);
        logger.Verify(x => x.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((_, _) => true),
            It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Fact]
    public void Queue_handoff_is_bounded_recall_safe_and_replay_immutable()
    {
        var token = Guid.NewGuid();
        var candidates = Enumerable.Range(1, 35)
            .Select(id => Due(id, Now.AddMinutes(id)))
            .Append(Due(2, Now.AddMinutes(-1)))
            .ToArray();
        var policy = new ReviewQueueHandoffPolicy();

        var snapshot = policy.Create(token, 7, Now, candidates, new HashSet<int> { 3, 4 });
        var replay = policy.Replay(snapshot, token, 7, Now.AddMinutes(1));

        snapshot.Items.Should().HaveCount(30);
        snapshot.Items.Select(x => x.VocabularyId).Should().OnlyHaveUniqueItems();
        snapshot.Items.Should().NotContain(x => x.VocabularyId == 3);
        snapshot.Items.Should().NotContain(x => x.VocabularyId == 4);
        snapshot.Items.First().VocabularyId.Should().Be(2);
        snapshot.ReservationExpiresAtUtc.Should().Be(Now.AddMinutes(15));
        replay.Should().BeSameAs(snapshot);
    }

    [Fact]
    public void Schedule_signal_drops_out_of_order_and_cancels_phantom_reminders()
    {
        var policy = new ReviewScheduleSignalPolicy();
        var activeAt = Now.AddMinutes(5);
        var stale = policy.Evaluate(Signal(Now, 10, Now.AddHours(1)), activeAt);
        var empty = policy.Evaluate(Signal(Now.AddMinutes(6), 0, null), activeAt);

        stale.Disposition.Should().Be("STALE_DROP");
        stale.ActivateSnapshot.Should().BeFalse();
        empty.Disposition.Should().Be("ACTIVATE_AND_CANCEL_PENDING");
        empty.CancelPendingReminders.Should().BeTrue();
        empty.DeduplicationKey.Should().Be("sched_change_7_202608260806");
    }

    [Theory]
    [InlineData(35.0, 5.0, "CONTINUE_CURRENT_POLICY")]
    [InlineData(35.1, 0.0, "ROLLBACK_SAFE_DEFAULT")]
    [InlineData(0.0, 5.1, "ROLLBACK_SAFE_DEFAULT")]
    public void Policy_health_threshold_is_deterministic_and_preserves_history(
        decimal relapseRate, decimal errorRate, string disposition)
    {
        var decision = new SrsPolicyRecoveryPolicy().Evaluate(relapseRate, errorRate);

        decision.Disposition.Should().Be(disposition);
        decision.PreserveHistory.Should().BeTrue();
        if (disposition == "ROLLBACK_SAFE_DEFAULT")
        {
            decision.AlertCode.Should().Be("CRITICAL_SRS_POLICY_ROLLBACK");
            decision.EffectiveSettings.Should().Be(SrsAlgorithmSettings.Default);
        }
    }

    [Theory]
    [InlineData("MASTERED")]
    [InlineData("GOOD")]
    [InlineData("NEEDS_PRACTICE")]
    [InlineData("SUBSTANDARD")]
    public void Pronunciation_never_mutates_memory_or_srs(string classification)
    {
        var impact = new PronunciationMemoryImpactPolicy().Evaluate(classification);

        impact.ImpactDisposition.Should().Be("PROFILE_ONLY");
        impact.MemoryMutationAllowed.Should().BeFalse();
        impact.MaxIntervalDeltaDays.Should().Be(0);
        impact.MaxEasinessFactorDelta.Should().Be(0);
    }

    private static VocabularyDueDto Due(int id, DateTime dueAtUtc) => new()
    {
        VocabularyId = id,
        Word = $"word-{id}",
        NextReviewDate = dueAtUtc
    };

    private static ReviewScheduleChangedSignal Signal(
        DateTime snapshotAtUtc, int dueCount, DateTime? nextDueAtUtc) => new(
            Guid.NewGuid(), 7, snapshotAtUtc, dueCount,
            dueCount == 0 ? 0 : Math.Min(2, dueCount), nextDueAtUtc);
}

using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using WordSoul.Application.Common;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Services.SRS;
using WordSoul.Domain.Entities;

namespace WordSoul.Tests.Services.SRS;

[Trait("Suite", "M04CrossFunctional")]
public class FsrsPhase2ATests
{
    private static readonly DateTime BaseTime = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    private sealed class FixedTime(DateTime now) : ITimeProvider
    {
        public DateTime UtcNow => now;
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    [InlineData(4, 3)]
    [InlineData(5, 4)]
    public void MapGradeToRating_MapsNearMissAndGradesCorrectly(int sm2Grade, int expectedRating)
    {
        FsrsAlgorithm.MapGradeToRating(sm2Grade).Should().Be(expectedRating);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(6)]
    public void MapGradeToRating_OutOfRange_Throws(int invalidGrade)
    {
        var act = () => FsrsAlgorithm.MapGradeToRating(invalidGrade);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void PowerLawForgettingCurve_AtElapsedEqualStability_EqualsNinetyPercent()
    {
        var fsrs = new FsrsAlgorithm();

        var r = fsrs.CalculateRetrievability(elapsedDays: 12.0, stabilityDays: 12.0);
        var optimal = fsrs.CalculateOptimalIntervalDays(stabilityDays: 12.0, desiredRetention: 0.90);

        r.Should().BeApproximately(0.90, 1e-6);
        optimal.Should().BeApproximately(12.0, 1e-9);
    }

    [Fact]
    public void CalculateShadow_FirstObservation_UsesPreTrainedWeightsW0ToW5()
    {
        var fsrs = new FsrsAlgorithm();

        var good = fsrs.CalculateShadow(
            sm2Grade: 4,
            currentDifficulty: null,
            currentStability: null,
            lastAnchorUtc: null,
            reviewTimeUtc: BaseTime);

        good.Rating.Should().Be(3);
        good.ParameterVersion.Should().Be(FsrsAlgorithm.DefaultParameterVersion);
        good.DifficultyBefore.Should().BeNull();
        good.StabilityBefore.Should().BeNull();
        good.PredictedRetrievability.Should().Be(1.0);
        good.StabilityAfter.Should().BeApproximately(FsrsAlgorithm.DefaultWeights[2], 1e-5);
        good.DifficultyAfter.Should().BeInRange(1.0, 10.0);
        good.ScheduledIntervalDays.Should().BeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public void CalculateShadow_SameDayBranch_AppliesShortTermFormulaAndRespectsRatingOrder()
    {
        var fsrs = new FsrsAlgorithm();
        var anchor = BaseTime.AddHours(-6);

        var again = fsrs.CalculateShadow(
            sm2Grade: 0,
            currentDifficulty: 5.0,
            currentStability: 10.0,
            lastAnchorUtc: anchor,
            reviewTimeUtc: BaseTime);

        var easy = fsrs.CalculateShadow(
            sm2Grade: 5,
            currentDifficulty: 5.0,
            currentStability: 10.0,
            lastAnchorUtc: anchor,
            reviewTimeUtc: BaseTime);

        again.ElapsedDays.Should().BeApproximately(0.25, 1e-6);
        again.StabilityAfter.Should().BeLessThan(10.0);
        easy.StabilityAfter.Should().BeGreaterThan(10.0);
    }

    [Fact]
    public void CalculateShadow_PostLapse_RetainsBoundedNonZeroStabilityAndDecaysDifficulty()
    {
        var fsrs = new FsrsAlgorithm();

        var lapse = fsrs.CalculateShadow(
            sm2Grade: 2, // NearMiss maps to Again (1)
            currentDifficulty: 4.5,
            currentStability: 25.0,
            lastAnchorUtc: BaseTime.AddDays(-30),
            reviewTimeUtc: BaseTime);

        lapse.Rating.Should().Be(1);
        lapse.PredictedRetrievability.Should().BeLessThan(0.90);
        lapse.StabilityAfter.Should().BeGreaterThanOrEqualTo(0.01);
        lapse.StabilityAfter.Should().BeLessThan(25.0);
        lapse.DifficultyAfter.Should().BeGreaterThan(4.5);
    }

    [Fact]
    public void CalculateShadow_RecallRatingsOrderStabilityAndInvertDifficultyProperly()
    {
        var fsrs = new FsrsAlgorithm();
        var anchor = BaseTime.AddDays(-10);

        var hard = fsrs.CalculateShadow(3, 5.0, 10.0, anchor, BaseTime);
        var good = fsrs.CalculateShadow(4, 5.0, 10.0, anchor, BaseTime);
        var easy = fsrs.CalculateShadow(5, 5.0, 10.0, anchor, BaseTime);

        hard.StabilityAfter.Should().BeLessThan(good.StabilityAfter);
        good.StabilityAfter.Should().BeLessThan(easy.StabilityAfter);
        easy.DifficultyAfter.Should().BeLessThan(good.DifficultyAfter);
        good.DifficultyAfter.Should().BeLessThan(hard.DifficultyAfter);
    }

    [Fact]
    public void CalculateScheduledIntervalDays_HigherDesiredRetention_ProducesShorterIntervals()
    {
        var fsrs = new FsrsAlgorithm();

        var loose = fsrs.CalculateScheduledIntervalDays(stabilityDays: 20.0, desiredRetention: 0.85);
        var balanced = fsrs.CalculateScheduledIntervalDays(stabilityDays: 20.0, desiredRetention: 0.90);
        var strict = fsrs.CalculateScheduledIntervalDays(stabilityDays: 20.0, desiredRetention: 0.95);

        strict.Should().BeLessThan(balanced);
        balanced.Should().BeLessThan(loose);
    }

    [Fact]
    public void PropertySimulation_ConsecutiveGoodAndRandomTrajectories_MaintainAllInvariants()
    {
        var fsrs = new FsrsAlgorithm();
        double? d = null;
        double? s = null;
        var current = BaseTime;

        // 12 consecutive Good reviews at scheduled intervals: stability grows monotonically within DateTime bounds
        var previousStability = 0.0;
        for (var step = 0; step < 12; step++)
        {
            DateTime? anchor = step == 0 ? null : current;
            if (anchor.HasValue)
            {
                current = anchor.Value.AddDays(Math.Max(1, fsrs.CalculateScheduledIntervalDays(s!.Value)));
            }

            var shadow = fsrs.CalculateShadow(
                sm2Grade: 4,
                currentDifficulty: d,
                currentStability: s,
                lastAnchorUtc: anchor,
                reviewTimeUtc: current);

            shadow.DifficultyAfter.Should().BeInRange(1.0, 10.0);
            shadow.StabilityAfter.Should().BeGreaterThanOrEqualTo(previousStability);
            shadow.PredictedRetrievability.Should().BeInRange(0.0, 1.0);
            shadow.ScheduledIntervalDays.Should().BeGreaterThanOrEqualTo(1);

            previousStability = shadow.StabilityAfter;
            d = shadow.DifficultyAfter;
            s = shadow.StabilityAfter;
        }

        // Mixed deterministic pseudo-random sequence (including same-day and severe overdue lapses)
        var grades = new[] { 4, 5, 2, 3, 4, 0, 4, 5, 4, 2, 5, 3, 4, 0, 5 };
        var dayOffsets = new[] { 0.25, 1.0, 4.0, 0.5, 3.0, 15.0, 2.0, 7.0, 12.0, 40.0, 1.5, 5.0, 9.0, 30.0, 2.0 };

        DateTime? last = null;
        d = null;
        s = null;
        var clock = BaseTime;

        for (var i = 0; i < grades.Length; i++)
        {
            clock = clock.AddDays(dayOffsets[i]);
            var stepShadow = fsrs.CalculateShadow(
                sm2Grade: grades[i],
                currentDifficulty: d,
                currentStability: s,
                lastAnchorUtc: last,
                reviewTimeUtc: clock);

            stepShadow.DifficultyAfter.Should().BeInRange(1.0, 10.0);
            stepShadow.StabilityAfter.Should().BeGreaterThanOrEqualTo(0.01);
            stepShadow.PredictedRetrievability.Should().BeInRange(0.0, 1.0);
            stepShadow.ScheduledIntervalDays.Should().BeGreaterThanOrEqualTo(stepShadow.Rating == 1 ? 0 : 1);

            d = stepShadow.DifficultyAfter;
            s = stepShadow.StabilityAfter;
            last = clock;
        }
    }

    [Fact]
    public void ResolveEffectiveLastReviewUtc_PrioritizesExplicitLastReviewedAtOverFallbacks()
    {
        var explicitLastReviewed = BaseTime.AddDays(-3);
        var historyLast = BaseTime.AddDays(-7);

        var resolved = SRSAlgorithm.ResolveEffectiveLastReviewUtc(
            nextReviewTimeUtc: BaseTime.AddDays(5),
            intervalDays: 10,
            firstLearnedAtUtc: BaseTime.AddDays(-20),
            lastUpdatedUtc: BaseTime.AddDays(-1),
            latestHistoryReviewTimeUtc: historyLast,
            asOfUtc: BaseTime,
            explicitLastReviewedAtUtc: explicitLastReviewed);

        resolved.Should().Be(explicitLastReviewed);
    }

    [Fact]
    public void SrsAlgorithmSettings_ParsesAndValidatesPhase2AConfigs()
    {
        var configs = new[]
        {
            new SystemConfiguration
            {
                Key = SrsAlgorithmSettings.DesiredRetentionKey,
                Value = "0.85",
                DataType = "Float"
            },
            new SystemConfiguration
            {
                Key = SrsAlgorithmSettings.FsrsShadowEnabledKey,
                Value = "false",
                DataType = "Boolean"
            }
        };

        var parsed = SrsAlgorithmSettings.FromConfigurations(configs);

        parsed.DesiredRetention.Should().Be(0.85);
        parsed.FsrsShadowEnabled.Should().BeFalse();

        var act = () => (parsed with { DesiredRetention = 1.0 }).Validate();
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public async Task SrsService_ShadowModeEnabled_PreservesSm2ScheduleAndPopulatesFsrsMetrics()
    {
        var progressForBaseline = BuildProgress();
        var progressForShadow = BuildProgress();

        var baselineService = CreateSrsService(
            progressForBaseline,
            SrsAlgorithmSettings.Default with { FsrsShadowEnabled = false });
        var shadowService = CreateSrsService(
            progressForShadow,
            SrsAlgorithmSettings.Default with { FsrsShadowEnabled = true, DesiredRetention = 0.90 });

        var baseline = await baselineService.UpdateAfterReviewAsync(1, 10, grade: 4);
        var shadow = await shadowService.UpdateAfterReviewAsync(1, 10, grade: 4);

        // SM-2 primary schedule stays 100% invariant
        shadow.NewInterval.Should().Be(baseline.NewInterval);
        shadow.NewEaseFactor.Should().Be(baseline.NewEaseFactor);
        shadow.MemoryState.Should().Be(baseline.MemoryState);
        shadow.NextReviewDate.Should().Be(baseline.NextReviewDate);
        progressForShadow.Repetition.Should().Be(progressForBaseline.Repetition);

        // Phase 2A timestamps and FSRS shadow state
        shadow.LastReviewedAt.Should().Be(BaseTime);
        shadow.FsrsShadow.Should().NotBeNull();
        shadow.FsrsShadow!.Rating.Should().Be(3);
        shadow.FsrsShadow.ParameterVersion.Should().Be(FsrsAlgorithm.DefaultParameterVersion);
        progressForShadow.LastReviewedAt.Should().Be(BaseTime);
        progressForShadow.Difficulty.Should().Be(shadow.FsrsShadow.DifficultyAfter);
        progressForShadow.Stability.Should().Be(shadow.FsrsShadow.StabilityAfter);
        progressForShadow.Retrievability.Should().Be(shadow.FsrsShadow.PredictedRetrievability);

        baseline.FsrsShadow.Should().BeNull();
        progressForBaseline.LastReviewedAt.Should().Be(BaseTime);
        progressForBaseline.Difficulty.Should().Be(5.0);
        progressForBaseline.Stability.Should().Be(6.0);
    }

    private static UserVocabularyProgress BuildProgress() => new()
    {
        UserId = 1,
        VocabularyId = 10,
        EasinessFactor = 2.5,
        Interval = 6,
        Repetition = 2,
        MemoryState = "Review",
        FirstLearnedAt = BaseTime.AddDays(-12),
        LastReviewedAt = BaseTime.AddDays(-6),
        NextReviewTime = BaseTime,
        Difficulty = 5.0,
        Stability = 6.0
    };

    private static SRSService CreateSrsService(
        UserVocabularyProgress progress,
        SrsAlgorithmSettings settings)
    {
        var uowMock = new Mock<IUnitOfWork>();
        var progressRepoMock = new Mock<IUserVocabularyProgressRepository>();

        uowMock.SetupGet(x => x.UserVocabularyProgress).Returns(progressRepoMock.Object);
        progressRepoMock
            .Setup(r => r.GetUserVocabularyProgressAsync(progress.UserId, progress.VocabularyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(progress);
        progressRepoMock
            .Setup(r => r.UpdateSrsParametersAsync(It.IsAny<UserVocabularyProgress>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserVocabularyProgress p, CancellationToken _) => p);

        var settingsProvider = new Mock<ISrsAlgorithmSettingsProvider>();
        settingsProvider
            .Setup(x => x.GetSettingsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(settings);

        return new SRSService(
            uowMock.Object,
            new SRSAlgorithm(),
            new Mock<ILogger<SRSService>>().Object,
            new FixedTime(BaseTime),
            settingsProvider.Object,
            fsrsAlgorithm: new FsrsAlgorithm());
    }
}

using FluentAssertions;
using WordSoul.Application.Policies;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Policies;

[Trait("Suite", "M07CrossFunctional")]
public class AchievementRetrospectivePolicyTests
{
    private static readonly DateTime AccountCreated = new(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Cutoff = new(2026, 9, 4, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Evaluate_ReturnsEligible_FromCompleteTrustedHistory()
    {
        var result = AchievementRetrospectivePolicy.Evaluate(Input(evidenceCount: 12, targetCount: 10));

        result.Status.Should().Be(AchievementRetrospectiveStatus.Eligible);
        result.VerifiedCount.Should().Be(12);
        result.PolicyVersion.Should().Be(AchievementRetrospectivePolicy.Version);
    }

    [Fact]
    public void Evaluate_ReturnsNotEligible_OnlyWhenWholeWindowIsVerified()
    {
        var result = AchievementRetrospectivePolicy.Evaluate(Input(evidenceCount: 9, targetCount: 10));

        result.Status.Should().Be(AchievementRetrospectiveStatus.NotEligible);
        result.VerifiedCount.Should().Be(9);
    }

    [Fact]
    public void Evaluate_DoesNotTreatIncompleteHistoryAsZero()
    {
        var input = Input(evidenceCount: 0, targetCount: 10) with
        {
            CoverageStartedAtUtc = AccountCreated.AddMonths(3)
        };

        var result = AchievementRetrospectivePolicy.Evaluate(input);

        result.Status.Should().Be(AchievementRetrospectiveStatus.Indeterminate);
        result.VerifiedCount.Should().BeNull();
        result.ReasonCode.Should().Be("INCOMPLETE_HISTORY_WINDOW");
    }

    [Fact]
    public void Evaluate_RejectsAggregateFromWrongDomainSource()
    {
        var input = Input(evidenceCount: 50, targetCount: 10) with
        {
            Source = AchievementRetrospectiveSource.PetAcquisitionReceipt
        };

        var result = AchievementRetrospectivePolicy.Evaluate(input);

        result.Status.Should().Be(AchievementRetrospectiveStatus.Indeterminate);
        result.ReasonCode.Should().Be("UNTRUSTED_SOURCE");
    }

    [Fact]
    public void Evaluate_ReportsUnavailableSourceFairly()
    {
        var input = Input(evidenceCount: 0, targetCount: 10) with { SourceAvailable = false };

        var result = AchievementRetrospectivePolicy.Evaluate(input);

        result.Status.Should().Be(AchievementRetrospectiveStatus.Indeterminate);
        result.LearnerMessage.Should().Contain("enough reliable history");
    }

    private static AchievementRetrospectiveInput Input(int evidenceCount, int targetCount) => new(
        ConditionType.MasterWords,
        AchievementRetrospectiveSource.VocabularyFirstLearnedLedger,
        evidenceCount,
        targetCount,
        AccountCreated,
        AccountCreated,
        Cutoff,
        Cutoff,
        true,
        "M04-PROGRESS-HISTORY-1");
}

using FluentAssertions;
using WordSoul.Application.Policies;

namespace WordSoul.Tests.Policies;

[Trait("Suite", "M07CrossFunctional")]
public class QuestPostCompletionCorrectionPolicyTests
{
    [Fact]
    public void TechnicalError_PreservesEntitlementAndOriginalHistory()
    {
        var result = QuestPostCompletionCorrectionPolicy.Approve(Input(
            QuestCorrectionCause.ConfirmedTechnicalError,
            isClaimed: true));

        result.RewardAction.Should().Be(QuestCorrectionRewardAction.PreserveEntitlement);
        result.PreserveOriginalCompletionRecord.Should().BeTrue();
        result.RequiresM06CompensationRequest.Should().BeFalse();
    }

    [Fact]
    public void ConfirmedAbuse_BlocksReward_WhenNotClaimed()
    {
        var result = QuestPostCompletionCorrectionPolicy.Approve(Input(
            QuestCorrectionCause.ConfirmedAbuse,
            isClaimed: false));

        result.RewardAction.Should().Be(QuestCorrectionRewardAction.BlockUnclaimedEntitlement);
        result.ReconciliationState.Should().Be("NOT_REQUIRED");
    }

    [Fact]
    public void ConfirmedAbuse_DelegatesClaimedRewardReviewToM06()
    {
        var result = QuestPostCompletionCorrectionPolicy.Approve(Input(
            QuestCorrectionCause.ConfirmedAbuse,
            isClaimed: true));

        result.RewardAction.Should().Be(QuestCorrectionRewardAction.RequestM06Reconciliation);
        result.RequiresM06CompensationRequest.Should().BeTrue();
        result.ReconciliationState.Should().Be("PENDING_M06_REVIEW");
    }

    [Fact]
    public void RequesterCannotApproveOwnCorrection()
    {
        var input = Input(QuestCorrectionCause.ConfirmedAbuse, true) with { ApprovedByUserId = 10 };

        var approve = () => QuestPostCompletionCorrectionPolicy.Approve(input);

        approve.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void UnauthorizedApproverIsRejected()
    {
        var input = Input(QuestCorrectionCause.ConfirmedAbuse, true) with { ApproverHasPermission = false };

        var approve = () => QuestPostCompletionCorrectionPolicy.Approve(input);

        approve.Should().Throw<UnauthorizedAccessException>();
    }

    [Fact]
    public void IncompleteQuestCannotUsePostCompletionFlow()
    {
        var input = Input(QuestCorrectionCause.ConfirmedTechnicalError, false) with { IsCompleted = false };

        var approve = () => QuestPostCompletionCorrectionPolicy.Approve(input);

        approve.Should().Throw<InvalidOperationException>();
    }

    private static QuestPostCompletionCorrectionInput Input(QuestCorrectionCause cause, bool isClaimed) => new(
        Guid.Parse("f20c9028-90bd-4b79-9fcf-78639c34eacd"),
        42,
        true,
        isClaimed,
        10,
        20,
        true,
        cause,
        "quest-event:synthetic-001",
        "Verified correction fixture",
        new DateTime(2026, 9, 4, 8, 0, 0, DateTimeKind.Utc),
        new DateTime(2026, 9, 4, 8, 5, 0, DateTimeKind.Utc));
}

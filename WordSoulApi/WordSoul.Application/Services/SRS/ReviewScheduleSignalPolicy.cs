using WordSoul.Application.DTOs.SRS;

namespace WordSoul.Application.Services.SRS;

public sealed class ReviewScheduleSignalPolicy
{
    public ReviewScheduleSignalDecision Evaluate(
        ReviewScheduleChangedSignal candidate,
        DateTime? activeSnapshotCreatedAtUtc)
    {
        Validate(candidate, activeSnapshotCreatedAtUtc);
        var deduplicationKey = FormattableString.Invariant(
            $"sched_change_{candidate.UserId}_{candidate.SnapshotCreatedAtUtc:yyyyMMddHHmm}");
        if (activeSnapshotCreatedAtUtc is not null &&
            candidate.SnapshotCreatedAtUtc <= activeSnapshotCreatedAtUtc.Value)
        {
            return new ReviewScheduleSignalDecision(
                "STALE_DROP", deduplicationKey, false, false);
        }

        return new ReviewScheduleSignalDecision(
            candidate.CurrentDueCount == 0
                ? "ACTIVATE_AND_CANCEL_PENDING"
                : "ACTIVATE_AND_SCHEDULE",
            deduplicationKey,
            true,
            candidate.CurrentDueCount == 0);
    }

    private static void Validate(
        ReviewScheduleChangedSignal candidate,
        DateTime? activeSnapshotCreatedAtUtc)
    {
        if (candidate.EventId == Guid.Empty || candidate.UserId <= 0 ||
            candidate.SnapshotCreatedAtUtc.Kind != DateTimeKind.Utc ||
            candidate.CurrentDueCount < 0 || candidate.OverdueCount < 0 ||
            candidate.OverdueCount > candidate.CurrentDueCount ||
            candidate.NextDueAtUtc?.Kind is not (null or DateTimeKind.Utc) ||
            activeSnapshotCreatedAtUtc?.Kind is not (null or DateTimeKind.Utc))
            throw new ArgumentException("Review schedule signal is invalid or not UTC.");
        if (candidate.CurrentDueCount == 0 && candidate.NextDueAtUtc is not null)
            throw new ArgumentException("An empty due queue cannot have a next due timestamp.");
    }
}

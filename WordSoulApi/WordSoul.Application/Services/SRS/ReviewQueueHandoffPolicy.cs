using WordSoul.Application.DTOs.SRS;

namespace WordSoul.Application.Services.SRS;

public sealed class ReviewQueueHandoffPolicy
{
    public const int MaximumItems = 30;
    public static readonly TimeSpan ReservationLifetime = TimeSpan.FromMinutes(15);

    public ReviewQueueHandoffSnapshot Create(
        Guid handoffToken,
        int userId,
        DateTime createdAtUtc,
        IEnumerable<VocabularyDueDto> candidates,
        IReadOnlySet<int> recalledVocabularyIds)
    {
        ValidateIdentity(handoffToken, userId, createdAtUtc);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(recalledVocabularyIds);

        var items = candidates
            .Where(x => !recalledVocabularyIds.Contains(x.VocabularyId))
            .GroupBy(x => x.VocabularyId)
            .Select(x => x
                .OrderBy(item => item.EstimatedRetrievability ?? double.MaxValue)
                .ThenBy(item => item.NextReviewDate)
                .First())
            .OrderBy(x => x.EstimatedRetrievability ?? double.MaxValue)
            .ThenBy(x => x.NextReviewDate)
            .ThenBy(x => x.VocabularyId)
            .Take(MaximumItems)
            .ToArray();
        return new ReviewQueueHandoffSnapshot(
            handoffToken,
            userId,
            createdAtUtc,
            createdAtUtc.Add(ReservationLifetime),
            items);
    }

    public ReviewQueueHandoffSnapshot Replay(
        ReviewQueueHandoffSnapshot snapshot,
        Guid handoffToken,
        int userId,
        DateTime replayedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ValidateIdentity(handoffToken, userId, replayedAtUtc);
        if (snapshot.HandoffToken != handoffToken || snapshot.UserId != userId)
            throw new InvalidOperationException("Review queue handoff identity does not match.");
        if (replayedAtUtc >= snapshot.ReservationExpiresAtUtc)
            throw new InvalidOperationException("Review queue handoff reservation has expired.");
        return snapshot;
    }

    private static void ValidateIdentity(Guid token, int userId, DateTime timestamp)
    {
        if (token == Guid.Empty || userId <= 0 || timestamp.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Review queue handoff identity must use valid IDs and UTC time.");
    }
}

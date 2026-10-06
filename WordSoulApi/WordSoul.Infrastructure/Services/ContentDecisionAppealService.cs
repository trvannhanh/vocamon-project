using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

public sealed class ContentDecisionAppealService(WordSoulDbContext db)
    : IContentDecisionAppealService
{
    public async Task<IReadOnlyList<ContentDecisionAppealDto>> GetQueueAsync(
        int actorUserId, CancellationToken cancellationToken = default)
    {
        await EnsureContentAdminAsync(actorUserId, cancellationToken);
        var appeals = await db.ContentDecisionAppeals.AsNoTracking()
            .Where(x => x.State == ContentAppealRecordState.Submitted ||
                        x.State == ContentAppealRecordState.UnderReview ||
                        x.State == ContentAppealRecordState.EvidenceRequested)
            .OrderBy(x => x.SubmittedAtUtc)
            .ToListAsync(cancellationToken);
        return appeals.Select(Map).ToList();
    }

    public async Task<ContentDecisionAppealDto> GetAsync(
        Guid appealId, int actorUserId, CancellationToken cancellationToken = default)
    {
        var appeal = await LoadAsync(appealId, cancellationToken);
        if (appeal.OwnerUserId != actorUserId)
            await EnsureContentAdminAsync(actorUserId, cancellationToken);
        return Map(appeal);
    }

    public async Task<ContentDecisionAppealDto> SubmitAsync(
        Guid contentRecordId,
        int actorUserId,
        SubmitContentDecisionAppealRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var record = await db.AiVocabularyContentRecords
            .Include(x => x.Revisions)
            .SingleOrDefaultAsync(x => x.Id == contentRecordId, cancellationToken)
            ?? throw new KeyNotFoundException("AI_CONTENT_RECORD_NOT_FOUND");
        if (record.RequestedByUserId != actorUserId)
            throw new UnauthorizedAccessException("CONTENT_OWNER_REQUIRED");
        if (record.ModerationStatus != AiContentModerationStatus.Rejected ||
            record.ReviewedAtUtc is null)
            throw new InvalidOperationException("APPEAL_REQUIRES_REJECTED_DECISION");

        var decisionRevision = record.Revisions
            .SingleOrDefault(x => x.Action == "REJECTED" &&
                                  x.RevisionNumber == record.CurrentRevision)
            ?? throw new InvalidOperationException("REJECTION_AUDIT_MISSING");
        var reason = request.Reason.Trim();
        var evidence = NormalizeOptional(request.RightsEvidenceId);
        var existing = await db.ContentDecisionAppeals.SingleOrDefaultAsync(x =>
                x.AiVocabularyContentRecordId == contentRecordId &&
                x.DecisionRevision == decisionRevision.RevisionNumber,
                cancellationToken);
        if (existing is not null)
        {
            if (existing.OwnerUserId == actorUserId && existing.Reason == reason &&
                existing.RightsEvidenceId == evidence)
                return Map(existing);
            throw new InvalidOperationException("APPEAL_ALREADY_EXISTS_FOR_VERSION");
        }

        var now = DateTime.UtcNow;
        var isCopyrightDecision = IsCopyrightDecision(decisionRevision);
        var decision = ContentDecisionAppealPolicy.ValidateSubmission(new AppealSubmission(
            ActorIsContentOwner: true,
            DecisionAtUtc: decisionRevision.CreatedAtUtc,
            SubmittedAtUtc: now,
            ExistingAppealForVersion: false,
            Reason: reason,
            IsCopyrightDecision: isCopyrightDecision,
            RightsEvidenceId: evidence));
        EnsureAllowed(decision);

        var appeal = new ContentDecisionAppeal
        {
            AiVocabularyContentRecordId = contentRecordId,
            DecisionRevision = decisionRevision.RevisionNumber,
            OwnerUserId = actorUserId,
            OriginalModeratorId = decisionRevision.ActorUserId,
            Reason = reason,
            RightsEvidenceId = evidence,
            State = ContentAppealRecordState.Submitted,
            SubmittedAtUtc = now,
            Version = 1
        };
        db.ContentDecisionAppeals.Add(appeal);
        AppendEvent(appeal, "SUBMITTED", null,
            ContentAppealRecordState.Submitted, actorUserId, now,
            evidence is null ? null : $"rightsEvidence:{evidence}");
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Map(appeal);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            var winner = await db.ContentDecisionAppeals.AsNoTracking()
                .SingleOrDefaultAsync(x =>
                    x.AiVocabularyContentRecordId == contentRecordId &&
                    x.DecisionRevision == decisionRevision.RevisionNumber,
                    cancellationToken);
            if (winner is not null && winner.OwnerUserId == actorUserId &&
                winner.Reason == reason && winner.RightsEvidenceId == evidence)
                return Map(winner);
            if (winner is not null)
                throw new InvalidOperationException("APPEAL_ALREADY_EXISTS_FOR_VERSION");
            throw;
        }
    }

    public async Task<ContentDecisionAppealDto> AssignAsync(
        Guid appealId,
        int actorUserId,
        AssignContentDecisionAppealRequestDto request,
        CancellationToken cancellationToken = default)
    {
        await EnsureContentAdminAsync(actorUserId, cancellationToken);
        await EnsureContentAdminAsync(request.ReviewerUserId, cancellationToken);
        var appeal = await LoadAsync(appealId, cancellationToken);
        if (appeal.State == ContentAppealRecordState.UnderReview &&
            appeal.AssignedReviewerId == request.ReviewerUserId)
            return Map(appeal);
        EnsureVersion(appeal, request.ExpectedVersion);
        if (request.ReviewerUserId == appeal.OwnerUserId)
            throw new InvalidOperationException("INDEPENDENT_REVIEWER_REQUIRED");

        var decision = ContentDecisionAppealPolicy.AssignReviewer(
            ToPolicyState(appeal.State), appeal.OriginalModeratorId, request.ReviewerUserId);
        EnsureAllowed(decision);
        var now = DateTime.UtcNow;
        var previous = appeal.State;
        appeal.State = ContentAppealRecordState.UnderReview;
        appeal.AssignedReviewerId = request.ReviewerUserId;
        appeal.Version++;
        AppendEvent(appeal, "REVIEWER_ASSIGNED", previous,
            appeal.State, actorUserId, now, $"reviewer:{request.ReviewerUserId}");
        await SaveAsync(cancellationToken);
        return Map(appeal);
    }

    public async Task<ContentDecisionAppealDto> DecideAsync(
        Guid appealId,
        int actorUserId,
        DecideContentDecisionAppealRequestDto request,
        CancellationToken cancellationToken = default)
    {
        await EnsureContentAdminAsync(actorUserId, cancellationToken);
        if (!Enum.IsDefined(request.Resolution) ||
            request.Resolution == ContentDecisionAppealResolution.Unknown)
            throw new InvalidOperationException("INVALID_APPEAL_RESOLUTION");
        var appeal = await LoadAsync(appealId, cancellationToken);
        var notes = request.ReviewerNotes.Trim();
        var requestedState = request.Resolution switch
        {
            ContentDecisionAppealResolution.Approve => ContentAppealRecordState.AppealApproved,
            ContentDecisionAppealResolution.Reject => ContentAppealRecordState.AppealRejected,
            ContentDecisionAppealResolution.RequestEvidence => ContentAppealRecordState.EvidenceRequested,
            _ => throw new InvalidOperationException("INVALID_APPEAL_RESOLUTION")
        };
        if (appeal.State == requestedState && appeal.AssignedReviewerId == actorUserId &&
            appeal.ReviewerNotes == notes)
            return Map(appeal);
        if (appeal.AssignedReviewerId != actorUserId)
            throw new UnauthorizedAccessException("ASSIGNED_REVIEWER_REQUIRED");
        EnsureVersion(appeal, request.ExpectedVersion);
        if (appeal.State == ContentAppealRecordState.EvidenceRequested &&
            appeal.EvidenceDueAtUtc < DateTime.UtcNow &&
            request.Resolution != ContentDecisionAppealResolution.Reject)
            throw new InvalidOperationException("APPEAL_EVIDENCE_WINDOW_EXPIRED");

        var now = DateTime.UtcNow;
        var decision = ContentDecisionAppealPolicy.Decide(
            ToPolicyState(appeal.State), reviewerIsPrivileged: true,
            appeal.OriginalModeratorId, actorUserId, notes,
            request.Resolution switch
            {
                ContentDecisionAppealResolution.RequestEvidence => AppealResolution.RequestEvidence,
                ContentDecisionAppealResolution.Approve => AppealResolution.Approve,
                ContentDecisionAppealResolution.Reject => AppealResolution.Reject,
                _ => throw new InvalidOperationException("INVALID_APPEAL_RESOLUTION")
            }, now);
        EnsureAllowed(decision);

        var previous = appeal.State;
        appeal.State = requestedState;
        appeal.ReviewerNotes = notes;
        appeal.EvidenceDueAtUtc = decision.EvidenceDueAtUtc;
        appeal.ResolvedAtUtc = requestedState is ContentAppealRecordState.AppealApproved
            or ContentAppealRecordState.AppealRejected ? now : null;
        appeal.Version++;
        AppendEvent(appeal, request.Resolution.ToString().ToUpperInvariant(),
            previous, appeal.State, actorUserId, now, notes);
        await SaveAsync(cancellationToken);
        return Map(appeal);
    }

    public async Task<ContentDecisionAppealDto> ProvideEvidenceAsync(
        Guid appealId,
        int actorUserId,
        ProvideContentDecisionAppealEvidenceRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var appeal = await LoadAsync(appealId, cancellationToken);
        if (appeal.OwnerUserId != actorUserId)
            throw new UnauthorizedAccessException("CONTENT_OWNER_REQUIRED");
        if (appeal.State != ContentAppealRecordState.EvidenceRequested)
            throw new InvalidOperationException("APPEAL_NOT_AWAITING_EVIDENCE");
        if (request.OperationId == Guid.Empty)
            throw new InvalidOperationException("EVIDENCE_OPERATION_ID_REQUIRED");
        var evidenceId = request.EvidenceId.Trim();
        if (string.IsNullOrWhiteSpace(evidenceId))
            throw new InvalidOperationException("RIGHTS_EVIDENCE_REQUIRED_REL04");
        var replay = await db.ContentDecisionAppealEvents.AsNoTracking()
            .SingleOrDefaultAsync(x => x.AppealId == appealId &&
                                       x.OperationId == request.OperationId,
                cancellationToken);
        if (replay is not null)
        {
            if (replay.Action == "EVIDENCE_PROVIDED" && replay.Detail == evidenceId &&
                string.Equals(appeal.RightsEvidenceId, evidenceId, StringComparison.Ordinal))
                return Map(appeal);
            throw new InvalidOperationException("EVIDENCE_OPERATION_ID_CONFLICT");
        }
        EnsureVersion(appeal, request.ExpectedVersion);
        var now = DateTime.UtcNow;
        if (appeal.EvidenceDueAtUtc is null || appeal.EvidenceDueAtUtc < now)
            throw new InvalidOperationException("APPEAL_EVIDENCE_WINDOW_EXPIRED");

        appeal.RightsEvidenceId = evidenceId;
        appeal.Version++;
        AppendEvent(appeal, "EVIDENCE_PROVIDED", appeal.State,
            appeal.State, actorUserId, now, evidenceId, request.OperationId);
        await SaveAsync(cancellationToken);
        return Map(appeal);
    }

    private async Task<ContentDecisionAppeal> LoadAsync(Guid id, CancellationToken ct) =>
        await db.ContentDecisionAppeals.SingleOrDefaultAsync(x => x.Id == id, ct)
        ?? throw new KeyNotFoundException("CONTENT_APPEAL_NOT_FOUND");

    private async Task EnsureContentAdminAsync(int userId, CancellationToken ct)
    {
        var role = await db.Users.AsNoTracking()
            .Where(x => x.Id == userId && x.IsActive)
            .Select(x => (UserRole?)x.Role)
            .SingleOrDefaultAsync(ct);
        if (role is not (UserRole.Admin or UserRole.SuperAdmin))
            throw new UnauthorizedAccessException("APPEAL_REVIEW_ROLE_REQUIRED");
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("CONTENT_APPEAL_VERSION_CONFLICT");
        }
    }

    private void AppendEvent(
        ContentDecisionAppeal appeal,
        string action,
        ContentAppealRecordState? previous,
        ContentAppealRecordState result,
        int actorUserId,
        DateTime occurredAtUtc,
        string? detail = null,
        Guid? operationId = null) => db.ContentDecisionAppealEvents.Add(new()
        {
            AppealId = appeal.Id,
            OperationId = operationId,
            Action = action,
            PreviousState = previous,
            ResultState = result,
            ActorUserId = actorUserId,
            OccurredAtUtc = occurredAtUtc,
            Detail = detail,
            PolicyVersion = ContentDecisionAppealPolicy.Version
        });

    private static void EnsureVersion(ContentDecisionAppeal appeal, int expectedVersion)
    {
        if (appeal.Version != expectedVersion)
            throw new InvalidOperationException("CONTENT_APPEAL_VERSION_CONFLICT");
    }

    private static ContentAppealState ToPolicyState(
        ContentAppealRecordState state) => state switch
        {
            ContentAppealRecordState.Submitted => ContentAppealState.Submitted,
            ContentAppealRecordState.UnderReview => ContentAppealState.UnderReview,
            ContentAppealRecordState.EvidenceRequested => ContentAppealState.EvidenceRequested,
            ContentAppealRecordState.AppealApproved => ContentAppealState.AppealApproved,
            ContentAppealRecordState.AppealRejected => ContentAppealState.AppealRejected,
            _ => throw new InvalidOperationException("INVALID_APPEAL_STATE")
        };

    private static void EnsureAllowed(AppealPolicyDecision decision)
    {
        if (!decision.Allowed)
            throw new InvalidOperationException(decision.IssueCode ?? "CONTENT_APPEAL_INVALID");
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsCopyrightDecision(AiVocabularyContentRevision revision)
    {
        if (string.Equals(revision.DecisionCategory, "COPYRIGHT", StringComparison.OrdinalIgnoreCase))
            return true;

        // Compatibility for decisions created before DecisionCategory was introduced.
        var legacyReason = revision.Reason ?? string.Empty;
        return legacyReason.Contains("COPYRIGHT", StringComparison.OrdinalIgnoreCase) ||
               legacyReason.Contains("RIGHTS", StringComparison.OrdinalIgnoreCase) ||
               legacyReason.Contains("LICENSE", StringComparison.OrdinalIgnoreCase);
    }

    private static ContentDecisionAppealDto Map(ContentDecisionAppeal appeal) => new(
        appeal.Id, appeal.AiVocabularyContentRecordId, appeal.DecisionRevision,
        appeal.OwnerUserId, appeal.OriginalModeratorId, appeal.State,
        appeal.SubmittedAtUtc, appeal.AssignedReviewerId, appeal.EvidenceDueAtUtc,
        appeal.ResolvedAtUtc, appeal.Reason, appeal.RightsEvidenceId,
        appeal.ReviewerNotes, appeal.Version);
}

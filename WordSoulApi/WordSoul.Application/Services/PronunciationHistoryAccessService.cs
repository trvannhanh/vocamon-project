using System.Data;
using System.Text.RegularExpressions;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.Application.Services;

public sealed partial class PronunciationHistoryAccessService(IUnitOfWork uow)
    : IPronunciationHistoryAccessService
{
    public const string SupportPermission = PronunciationHistoryAccessPolicy.Permission;
    public const string SupportAction = "M05.PRONUNCIATION_HISTORY.READ_SUPPORT";
    public const string SupportDataProfile = "NORMALIZED_HISTORY_V1";

    [GeneratedRegex("^[A-Z0-9][A-Z0-9-]{5,49}$", RegexOptions.CultureInvariant)]
    private static partial Regex CaseReferencePattern();

    public async Task<PronunciationSupportAccessGrantDto> GrantAsync(
        int subjectUserId, int vocabularyId, string caseReference, PronunciationSupportPurpose purpose,
        int durationMinutes, CancellationToken ct = default)
    {
        if (subjectUserId <= 0 || vocabularyId <= 0 || durationMinutes is < 5 or > 1440 ||
            !Enum.IsDefined(purpose))
            throw new BadRequestException("Pronunciation support access grant is invalid.");
        var normalizedCaseReference = NormalizeCaseReference(caseReference);
        if (await uow.Vocabulary.GetVocabularyByIdAsync(vocabularyId, ct) == null)
            throw new NotFoundException("Vocabulary", vocabularyId);
        var now = DateTime.UtcNow;
        var grant = new PronunciationSupportAccessGrant
        {
            Id = Guid.NewGuid(),
            SubjectUserId = subjectUserId,
            VocabularyId = vocabularyId,
            CaseReference = normalizedCaseReference,
            Purpose = purpose.ToString(),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(durationMinutes)
        };
        await uow.PronunciationHistoryAccess.AddGrantAsync(grant, ct);
        await uow.SaveChangesAsync(ct);
        return MapGrant(grant, now);
    }

    public async Task<PronunciationSupportAccessGrantDto> RevokeAsync(
        int subjectUserId, Guid grantId, CancellationToken ct = default)
    {
        if (subjectUserId <= 0 || grantId == Guid.Empty)
            throw new BadRequestException("Pronunciation support access grant is invalid.");
        var grant = await uow.PronunciationHistoryAccess.GetOwnedGrantAsync(subjectUserId, grantId, ct)
            ?? throw new NotFoundException("PronunciationSupportAccessGrant", grantId);
        var now = DateTime.UtcNow;
        grant.RevokedAtUtc ??= now;
        await uow.SaveChangesAsync(ct);
        return MapGrant(grant, now);
    }

    public async Task<PronunciationSupportHistoryDto> GetForSupportAsync(
        int actorUserId, int subjectUserId, int vocabularyId, Guid grantId, string caseReference,
        PronunciationHistoryKind kind, int pageNumber, int pageSize, CancellationToken ct = default)
    {
        if (actorUserId <= 0 || subjectUserId <= 0 || vocabularyId <= 0 || grantId == Guid.Empty ||
            pageNumber <= 0 || pageNumber > 100000 || pageSize <= 0 || pageSize > 50 || !Enum.IsDefined(kind))
            throw new BadRequestException("Pronunciation support history request is invalid.");
        var normalizedCaseReference = NormalizeCaseReference(caseReference);
        var now = DateTime.UtcNow;
        await using var transaction = await uow.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var grant = await uow.PronunciationHistoryAccess.GetActiveGrantAsync(
            grantId, subjectUserId, vocabularyId, normalizedCaseReference, now, ct);
        if (grant == null)
            throw new ForbiddenException("Active case-scoped user consent is required.");

        var page = await uow.PronunciationAttempt.GetHistoryPageAsync(
            subjectUserId, vocabularyId, kind, pageNumber, pageSize, ct);
        var response = new PronunciationSupportHistoryDto
        {
            GrantId = grantId,
            SubjectUserId = subjectUserId,
            History = MapHistoryPage(vocabularyId, kind, pageNumber, pageSize, page)
        };
        await uow.PronunciationHistoryAccess.AppendAuditAsync(new PronunciationHistoryAccessAudit
        {
            EventId = Guid.NewGuid(),
            OccurredAtUtc = now,
            ActorUserId = actorUserId,
            SubjectUserId = subjectUserId,
            VocabularyId = vocabularyId,
            GrantId = grantId,
            ActionId = SupportAction,
            PermissionId = SupportPermission,
            CaseReference = normalizedCaseReference,
            Purpose = grant.Purpose,
            DataProfile = SupportDataProfile,
            HistoryKind = kind.ToString(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            ReturnedCount = page.Items.Count,
            Outcome = "GRANTED",
            PreviousEventHash = "",
            EventHash = ""
        }, ct);
        await uow.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return response;
    }

    private static string NormalizeCaseReference(string caseReference)
    {
        var normalized = caseReference?.Trim().ToUpperInvariant() ?? "";
        if (!CaseReferencePattern().IsMatch(normalized))
            throw new BadRequestException("CaseReference must be an opaque 6-50 character A-Z, 0-9 or hyphen identifier.");
        return normalized;
    }

    private static PronunciationSupportAccessGrantDto MapGrant(
        PronunciationSupportAccessGrant grant, DateTime nowUtc) => new()
        {
            GrantId = grant.Id,
            VocabularyId = grant.VocabularyId,
            CaseReference = grant.CaseReference,
            Purpose = Enum.Parse<PronunciationSupportPurpose>(grant.Purpose),
            CreatedAtUtc = grant.CreatedAtUtc,
            ExpiresAtUtc = grant.ExpiresAtUtc,
            RevokedAtUtc = grant.RevokedAtUtc,
            IsActive = grant.RevokedAtUtc == null && grant.ExpiresAtUtc > nowUtc
        };

    private static PronunciationHistoryPageDto MapHistoryPage(
        int vocabularyId, PronunciationHistoryKind kind, int pageNumber, int pageSize,
        Interfaces.Repositories.PronunciationHistoryPageData page) => new()
        {
            VocabularyId = vocabularyId,
            Kind = kind,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = page.TotalCount,
            TotalPages = (int)Math.Ceiling((double)page.TotalCount / pageSize),
            TotalScoredCount = page.TotalScoredCount,
            TotalTechnicalFailureCount = page.TotalTechnicalFailureCount,
            TotalSubstandardAudioCount = page.TotalSubstandardAudioCount,
            Items = page.Items.Select(a => new PronunciationHistoryDto
            {
                AudioAttemptId = a.AudioAttemptId,
                AttemptTime = a.AttemptTime,
                CompletedAt = a.CompletedAt,
                EntryType = a.Status switch
                {
                    Domain.Enums.PronunciationAttemptStatus.Completed => "SCORED_RESULT",
                    Domain.Enums.PronunciationAttemptStatus.SubstandardAudio => "SUBSTANDARD_AUDIO",
                    _ => "TECHNICAL_FAULT"
                },
                Status = a.Status.ToString(),
                OutcomeNature = PronunciationOutcomePolicy.Classify(
                    a.Status, a.Classification)?.ToString(),
                AccuracyScore = a.AccuracyScore,
                FluencyScore = a.FluencyScore,
                CompletenessScore = a.CompletenessScore,
                PronunciationScore = a.PronunciationScore,
                Result = a.Result?.ToString(),
                Classification = a.Classification,
                TargetAccent = a.TargetAccent,
                PolicyVersion = a.PolicyVersion,
                ProviderVersion = a.ProviderVersion,
                FailureCode = a.FailureCode,
                ConsecutiveMasteredCount = a.Status == Domain.Enums.PronunciationAttemptStatus.Completed
                    ? a.ConsecutivePerfectCount : null,
                StreakDisposition = a.StreakDisposition
            }).ToList()
        };
}

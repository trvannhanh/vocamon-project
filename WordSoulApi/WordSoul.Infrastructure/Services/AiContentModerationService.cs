using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

public sealed class AiContentModerationService(
    WordSoulDbContext dbContext,
    IAiContentCollaborationService collaboration) : IAiContentModerationService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<Guid> StageAsync(
        int requestedByUserId,
        string requestItemId,
        VocabularyPreviewDto preview,
        CancellationToken cancellationToken = default)
    {
        if (!preview.IsAiGenerated || preview.AiStatus != AiVocabularyContentContract.Succeeded)
            throw new InvalidOperationException("AI_CONTENT_NOT_ELIGIBLE_FOR_STAGING");
        if (string.IsNullOrWhiteSpace(preview.AiContractVersion) ||
            string.IsNullOrWhiteSpace(preview.AiProviderCode) ||
            string.IsNullOrWhiteSpace(preview.AiModelVersion) ||
            string.IsNullOrWhiteSpace(preview.AiPromptVersion) ||
            string.IsNullOrWhiteSpace(preview.AiQualityPolicyVersion) ||
            preview.AiGeneratedAtUtc is null || preview.AiGeneratedAtUtc == default ||
            preview.AiGenerationCostTokens is null or < 0)
            throw new InvalidOperationException("AI_PROVENANCE_INCOMPLETE");

        var content = AiContentEditorPolicy.ValidateAndNormalize(ToContent(preview));
        var json = Serialize(content);
        var digest = Hash(json);
        var now = DateTime.UtcNow;
        var record = new AiVocabularyContentRecord
        {
            RequestedByUserId = requestedByUserId,
            RequestItemId = requestItemId,
            Headword = content.Word,
            PartOfSpeech = content.PartOfSpeech,
            OriginalContentJson = json,
            CurrentContentJson = json,
            OriginalContentSha256 = digest,
            CurrentContentSha256 = digest,
            ContractVersion = preview.AiContractVersion,
            ModelName = preview.AiProviderCode,
            ModelVersion = preview.AiModelVersion,
            PromptTemplateId = preview.AiPromptVersion,
            QualityPolicyVersion = preview.AiQualityPolicyVersion,
            GeneratedAtUtc = preview.AiGeneratedAtUtc.Value,
            ExpiresAtUtc = now.AddDays(AiStagingGovernancePolicy.DraftExpirationDays),
            GenerationCostTokens = preview.AiGenerationCostTokens.Value,
            ModerationStatus = AiContentModerationStatus.PendingReview,
            Revisions =
            [
                new AiVocabularyContentRevision
                {
                    RevisionNumber = 0,
                    Action = "GENERATED",
                    ActorUserId = requestedByUserId,
                    CreatedAtUtc = now,
                    ContentSnapshotJson = json,
                    ContentSha256 = digest
                }
            ]
        };
        dbContext.AiVocabularyContentRecords.Add(record);
        await dbContext.SaveChangesAsync(cancellationToken);
        return record.Id;
    }

    public async Task<IReadOnlyList<AiContentModerationDto>> GetPendingAsync(
        int actorUserId,
        CancellationToken cancellationToken = default)
    {
        await EnsureContentAdminAsync(actorUserId, cancellationToken);
        var records = await dbContext.AiVocabularyContentRecords.AsNoTracking()
            .Include(record => record.Revisions)
            .Where(record => record.ModerationStatus == AiContentModerationStatus.PendingReview)
            .OrderBy(record => record.GeneratedAtUtc)
            .ToListAsync(cancellationToken);
        return records.Select(Map).ToList();
    }

    public async Task<AiContentModerationDto> EditAsync(
        Guid id,
        int actorUserId,
        AiContentMutationContext mutation,
        AiGeneratedVocabularyDto content,
        CancellationToken cancellationToken = default)
    {
        await EnsureContentAdminAsync(actorUserId, cancellationToken);
        var record = await GetRecordAsync(id, cancellationToken);
        await collaboration.EnsureMutationAllowedAsync(id, actorUserId, mutation.EditLeaseToken, cancellationToken);
        await EnsureVersionAsync(record, mutation, actorUserId, content, cancellationToken);
        EnsurePending(record);
        EnsureSnapshotIntegrity(record);
        if (record.RequestedByUserId == actorUserId)
            throw new UnauthorizedAccessException("AI_SELF_EDIT_FORBIDDEN");
        var normalizedContent = AiContentEditorPolicy.ValidateAndNormalize(content);

        var json = Serialize(normalizedContent);
        record.CurrentRevision++;
        record.CurrentContentJson = json;
        record.CurrentContentSha256 = Hash(json);
        record.Headword = normalizedContent.Word;
        record.PartOfSpeech = normalizedContent.PartOfSpeech;
        record.ExpiresAtUtc = DateTime.UtcNow.AddDays(AiStagingGovernancePolicy.DraftExpirationDays);
        record.ModerationStatus = AiContentModerationStatus.PendingReview;
        record.RightsCleared = false;
        record.ApprovedByUserId = null;
        record.ReviewedAtUtc = null;
        AppendRevision(record, "EDITED", actorUserId, false, null);
        AppendGovernanceAudit(record.Id, "REFRESHED_BY_EDIT", actorUserId, DateTime.UtcNow);
        AppendRebaseCommit(record, mutation, actorUserId, normalizedContent);
        await SaveMutationAsync(record, mutation, actorUserId, normalizedContent, cancellationToken);
        await collaboration.ReleaseAsync(id, actorUserId, mutation.EditLeaseToken, cancellationToken);
        return Map(record);
    }

    public async Task<AiContentModerationDto> ApproveAsync(
        Guid id,
        int actorUserId,
        AiContentMutationContext mutation,
        bool rightsCleared,
        string? approvalNotes,
        CancellationToken cancellationToken = default)
    {
        await EnsureContentAdminAsync(actorUserId, cancellationToken);
        if (!rightsCleared)
            throw new InvalidOperationException("AI_RIGHTS_CLEARANCE_REQUIRED");
        var record = await GetRecordAsync(id, cancellationToken);
        await collaboration.EnsureMutationAllowedAsync(id, actorUserId, mutation.EditLeaseToken, cancellationToken);
        await EnsureVersionAsync(record, mutation, actorUserId, Deserialize(record.CurrentContentJson), cancellationToken);
        EnsurePending(record);
        if (record.RequestedByUserId == actorUserId)
            throw new UnauthorizedAccessException("AI_SELF_APPROVAL_FORBIDDEN");
        EnsureSnapshotIntegrity(record);
        AiContentEditorPolicy.ValidateAndNormalize(Deserialize(record.CurrentContentJson));
        var normalizedNotes = AiContentEditorPolicy.NormalizeApprovalNotes(approvalNotes);

        record.CurrentRevision++;
        record.ModerationStatus = AiContentModerationStatus.Approved;
        record.RightsCleared = true;
        record.ApprovedByUserId = actorUserId;
        record.ReviewedAtUtc = DateTime.UtcNow;
        AppendRevision(record, "APPROVED", actorUserId, true, normalizedNotes);
        await SaveMutationAsync(record, mutation, actorUserId, Deserialize(record.CurrentContentJson), cancellationToken);
        await collaboration.ReleaseAsync(id, actorUserId, mutation.EditLeaseToken, cancellationToken);
        return Map(record);
    }

    public async Task<AiContentModerationDto> RejectAsync(
        Guid id,
        int actorUserId,
        AiContentMutationContext mutation,
        string reason,
        string decisionCategory = "OTHER",
        CancellationToken cancellationToken = default)
    {
        await EnsureContentAdminAsync(actorUserId, cancellationToken);
        var record = await GetRecordAsync(id, cancellationToken);
        await collaboration.EnsureMutationAllowedAsync(id, actorUserId, mutation.EditLeaseToken, cancellationToken);
        await EnsureVersionAsync(record, mutation, actorUserId, Deserialize(record.CurrentContentJson), cancellationToken);
        EnsurePending(record);
        EnsureSnapshotIntegrity(record);
        var normalizedReason = AiContentEditorPolicy.ValidateReason(reason);
        var normalizedCategory = NormalizeDecisionCategory(decisionCategory);
        record.CurrentRevision++;
        record.ModerationStatus = AiContentModerationStatus.Rejected;
        record.RightsCleared = false;
        record.ApprovedByUserId = null;
        record.ReviewedAtUtc = DateTime.UtcNow;
        record.ArchivedAtUtc = record.ReviewedAtUtc;
        AppendRevision(record, "REJECTED", actorUserId, false, normalizedReason, normalizedCategory);
        if (AiStagingGovernancePolicy.CreatesRejectionBlock(normalizedReason))
        {
            dbContext.AiContentRejectionBlocks.Add(new AiContentRejectionBlock
            {
                SourceRecordId = record.Id,
                NormalizedHeadword = AiStagingGovernancePolicy.NormalizeIdentity(record.Headword),
                PartOfSpeech = AiStagingGovernancePolicy.NormalizeIdentity(record.PartOfSpeech),
                ReasonCode = AiStagingGovernancePolicy.RejectionReasonCode(normalizedReason),
                CreatedAtUtc = record.ReviewedAtUtc.Value,
                PolicyVersion = AiStagingGovernancePolicy.Version
            });
        }
        await SaveMutationAsync(record, mutation, actorUserId, Deserialize(record.CurrentContentJson), cancellationToken);
        await collaboration.ReleaseAsync(id, actorUserId, mutation.EditLeaseToken, cancellationToken);
        return Map(record);
    }

    public async Task<AiContentModerationDto> RefreshAsync(
        Guid id,
        int actorUserId,
        AiContentMutationContext mutation,
        CancellationToken cancellationToken = default)
    {
        await EnsureContentAdminAsync(actorUserId, cancellationToken);
        var record = await GetRecordAsync(id, cancellationToken);
        await collaboration.EnsureMutationAllowedAsync(id, actorUserId, mutation.EditLeaseToken, cancellationToken);
        await EnsureVersionAsync(record, mutation, actorUserId, Deserialize(record.CurrentContentJson), cancellationToken);
        EnsurePending(record);
        EnsureSnapshotIntegrity(record);

        var now = DateTime.UtcNow;
        record.CurrentRevision++;
        record.ExpiresAtUtc = now.AddDays(AiStagingGovernancePolicy.DraftExpirationDays);
        AppendRevision(record, "REFRESHED", actorUserId, false, null);
        AppendGovernanceAudit(record.Id, "REFRESHED", actorUserId, now);
        await SaveMutationAsync(record, mutation, actorUserId, Deserialize(record.CurrentContentJson), cancellationToken);
        await collaboration.ReleaseAsync(id, actorUserId, mutation.EditLeaseToken, cancellationToken);
        return Map(record);
    }

    public Task<bool> IsGenerationBlockedAsync(
        string headword,
        string? partOfSpeech,
        CancellationToken cancellationToken = default)
    {
        var normalizedHeadword = AiStagingGovernancePolicy.NormalizeIdentity(headword);
        var normalizedPartOfSpeech = AiStagingGovernancePolicy.NormalizeIdentity(partOfSpeech ?? string.Empty);
        return dbContext.AiContentRejectionBlocks.AsNoTracking().AnyAsync(block =>
            block.NormalizedHeadword == normalizedHeadword &&
            (normalizedPartOfSpeech == string.Empty || block.PartOfSpeech == normalizedPartOfSpeech),
            cancellationToken);
    }

    public async Task<AiGeneratedVocabularyDto> ResolveApprovedContentAsync(
        Guid id,
        int requestedByUserId,
        CancellationToken cancellationToken = default)
    {
        var record = await dbContext.AiVocabularyContentRecords.AsNoTracking()
            .Include(item => item.Revisions)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("AI_CONTENT_RECORD_NOT_FOUND");
        if (record.RequestedByUserId != requestedByUserId ||
            record.ModerationStatus != AiContentModerationStatus.Approved ||
            !record.RightsCleared || record.ApprovedByUserId is null)
            throw new UnauthorizedAccessException("UNAUTHORIZED_AI_PUBLISH");
        if (record.VocabularyId is not null)
            throw new InvalidOperationException("AI_CONTENT_ALREADY_CONSUMED");
        EnsureSnapshotIntegrity(record);
        return Deserialize(record.CurrentContentJson);
    }

    public async Task LinkVocabularyAsync(Guid id, int vocabularyId, CancellationToken cancellationToken = default)
    {
        var record = await GetRecordAsync(id, cancellationToken);
        if (record.ModerationStatus != AiContentModerationStatus.Approved || !record.RightsCleared)
            throw new UnauthorizedAccessException("UNAUTHORIZED_AI_PUBLISH");
        if (record.VocabularyId is not null && record.VocabularyId != vocabularyId)
            throw new InvalidOperationException("AI_CONTENT_ALREADY_CONSUMED");
        record.VocabularyId = vocabularyId;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task EnsureVocabularyIsNotAiManagedAsync(
        int vocabularyId,
        CancellationToken cancellationToken = default)
    {
        if (await dbContext.AiVocabularyContentRecords.AsNoTracking()
            .AnyAsync(record => record.VocabularyId == vocabularyId, cancellationToken))
            throw new UnauthorizedAccessException("AI_CONTENT_EDIT_REQUIRES_MODERATION");
    }

    private async Task EnsureContentAdminAsync(int actorUserId, CancellationToken cancellationToken)
    {
        var role = await dbContext.Users.AsNoTracking()
            .Where(user => user.Id == actorUserId && user.IsActive)
            .Select(user => (UserRole?)user.Role)
            .SingleOrDefaultAsync(cancellationToken);
        if (role is not (UserRole.Admin or UserRole.SuperAdmin))
            throw new UnauthorizedAccessException("UNAUTHORIZED_AI_MODERATION");
    }

    private async Task<AiVocabularyContentRecord> GetRecordAsync(Guid id, CancellationToken cancellationToken) =>
        await dbContext.AiVocabularyContentRecords.Include(record => record.Revisions)
            .SingleOrDefaultAsync(record => record.Id == id, cancellationToken)
        ?? throw new KeyNotFoundException("AI_CONTENT_RECORD_NOT_FOUND");

    private async Task EnsureVersionAsync(
        AiVocabularyContentRecord record,
        AiContentMutationContext mutation,
        int actorUserId,
        AiGeneratedVocabularyDto attemptedContent,
        CancellationToken cancellationToken)
    {
        var currentDigest = VersionDigest(record);
        if (record.CurrentRevision == mutation.ExpectedRevision &&
            string.Equals(currentDigest, mutation.ExpectedVersionDigest, StringComparison.Ordinal))
            return;

        var conflict = BuildConflict(record, mutation, attemptedContent);
        AppendGovernanceAudit(record.Id, "CONCURRENCY_CONFLICT", actorUserId, conflict.CreatedAtUtc);
        await dbContext.SaveChangesAsync(cancellationToken);
        throw new AiContentConcurrencyConflictException(conflict);
    }

    private async Task SaveMutationAsync(
        AiVocabularyContentRecord record,
        AiContentMutationContext mutation,
        int actorUserId,
        AiGeneratedVocabularyDto attemptedContent,
        CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            dbContext.ChangeTracker.Clear();
            var current = await GetRecordAsync(record.Id, cancellationToken);
            var conflict = BuildConflict(current, mutation, attemptedContent);
            AppendGovernanceAudit(current.Id, "CONCURRENCY_CONFLICT", actorUserId, conflict.CreatedAtUtc);
            await dbContext.SaveChangesAsync(cancellationToken);
            throw new AiContentConcurrencyConflictException(conflict);
        }
    }

    private static void EnsurePending(AiVocabularyContentRecord record)
    {
        if (record.ModerationStatus != AiContentModerationStatus.PendingReview)
            throw new InvalidOperationException("AI_CONTENT_NOT_PENDING");
    }

    private static void EnsureSnapshotIntegrity(AiVocabularyContentRecord record)
    {
        var generatedRevision = record.Revisions
            .SingleOrDefault(revision => revision.RevisionNumber == 0 && revision.Action == "GENERATED");
        var latestRevision = record.Revisions
            .OrderByDescending(revision => revision.RevisionNumber)
            .FirstOrDefault();
        if (generatedRevision is null ||
            !string.Equals(Hash(record.OriginalContentJson), record.OriginalContentSha256,
                StringComparison.Ordinal) ||
            !string.Equals(generatedRevision.ContentSha256, record.OriginalContentSha256,
                StringComparison.Ordinal) ||
            !string.Equals(generatedRevision.ContentSnapshotJson, record.OriginalContentJson,
                StringComparison.Ordinal) ||
            !string.Equals(Hash(record.CurrentContentJson), record.CurrentContentSha256,
                StringComparison.Ordinal) ||
            latestRevision is null ||
            latestRevision.RevisionNumber != record.CurrentRevision ||
            !string.Equals(latestRevision.ContentSha256, record.CurrentContentSha256,
                StringComparison.Ordinal) ||
            !string.Equals(latestRevision.ContentSnapshotJson, record.CurrentContentJson,
                StringComparison.Ordinal))
            throw new InvalidOperationException("AI_CONTENT_SNAPSHOT_INTEGRITY_FAILED");
    }

    private static void AppendRevision(
        AiVocabularyContentRecord record,
        string action,
        int actorUserId,
        bool rightsCleared,
        string? reason,
        string decisionCategory = "OTHER") => record.Revisions.Add(new AiVocabularyContentRevision
        {
            RevisionNumber = record.CurrentRevision,
            Action = action,
            ActorUserId = actorUserId,
            CreatedAtUtc = DateTime.UtcNow,
            ContentSnapshotJson = record.CurrentContentJson,
            ContentSha256 = record.CurrentContentSha256,
            RightsCleared = rightsCleared,
            Reason = reason,
            DecisionCategory = decisionCategory
        });

    private static string NormalizeDecisionCategory(string? value)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        return normalized is "OTHER" or "COPYRIGHT" or "PEDAGOGY" or "SAFETY"
            ? normalized
            : throw new InvalidOperationException("AI_DECISION_CATEGORY_INVALID");
    }

    private void AppendRebaseCommit(
        AiVocabularyContentRecord record,
        AiContentMutationContext mutation,
        int actorUserId,
        AiGeneratedVocabularyDto resolvedContent)
    {
        var hasConflictId = mutation.RebaseConflictId.HasValue;
        var hasBaseDigest = !string.IsNullOrWhiteSpace(mutation.RebaseFromVersionDigest);
        if (hasConflictId != hasBaseDigest)
            throw new InvalidOperationException("AI_CONTENT_REBASE_CONTEXT_INCOMPLETE");
        if (!hasConflictId) return;

        var expectedConflictId = ConflictId(
            record.Id, mutation.RebaseFromVersionDigest!, mutation.ExpectedVersionDigest);
        var baseRevision = record.Revisions.FirstOrDefault(revision =>
            revision.RevisionNumber < record.CurrentRevision &&
            string.Equals(
                VersionDigest(record.Id, revision.RevisionNumber,
                    AiContentModerationStatus.PendingReview, revision.ContentSha256),
                mutation.RebaseFromVersionDigest,
                StringComparison.Ordinal));
        if (baseRevision is null || mutation.RebaseConflictId != expectedConflictId ||
            string.Equals(mutation.RebaseFromVersionDigest, mutation.ExpectedVersionDigest,
                StringComparison.Ordinal))
            throw new InvalidOperationException("AI_CONTENT_REBASE_CONTEXT_INVALID");

        var previousRevision = record.Revisions
            .Where(revision => revision.RevisionNumber < record.CurrentRevision)
            .OrderByDescending(revision => revision.RevisionNumber)
            .FirstOrDefault();
        var previousContent = previousRevision is null
            ? Deserialize(record.OriginalContentJson)
            : Deserialize(previousRevision.ContentSnapshotJson);
        var resolvedFields = ContentFields(previousContent, resolvedContent)
            .Where(field => !string.Equals(field.CurrentValue, field.AttemptedValue, StringComparison.Ordinal))
            .ToList();
        dbContext.AiContentRebaseCommitRecords.Add(new AiContentRebaseCommitRecord
        {
            AiVocabularyContentRecordId = record.Id,
            ConflictId = mutation.RebaseConflictId!.Value,
            BaseVersionDigest = mutation.RebaseFromVersionDigest!,
            TargetVersionDigest = VersionDigest(record),
            RebasedByUserId = actorUserId,
            ResolvedFieldsJson = JsonSerializer.Serialize(resolvedFields, JsonOptions),
            CommittedAtUtc = DateTime.UtcNow
        });
        AppendGovernanceAudit(record.Id, "REBASE_COMMITTED", actorUserId, DateTime.UtcNow);
    }

    private static AiContentConcurrencyConflictDto BuildConflict(
        AiVocabularyContentRecord record,
        AiContentMutationContext mutation,
        AiGeneratedVocabularyDto attemptedContent)
    {
        var baseRevision = record.Revisions.SingleOrDefault(
            revision => revision.RevisionNumber == mutation.ExpectedRevision);
        var baseContent = baseRevision is null ? null : Deserialize(baseRevision.ContentSnapshotJson);
        var currentContent = Deserialize(record.CurrentContentJson);
        var fields = ContentFields(currentContent, attemptedContent, baseContent).ToList();
        fields.Add(new AiContentStructuralDiffFieldDto
        {
            Field = "revision",
            BaseValue = mutation.ExpectedRevision.ToString(),
            CurrentValue = record.CurrentRevision.ToString(),
            AttemptedValue = mutation.ExpectedRevision.ToString(),
            Kind = record.CurrentRevision == mutation.ExpectedRevision ? "UNCHANGED" : "SERVER_ONLY"
        });
        return new AiContentConcurrencyConflictDto
        {
            ConflictId = ConflictId(record.Id, mutation.ExpectedVersionDigest, VersionDigest(record)),
            RecordId = record.Id,
            AttemptedVersionDigest = mutation.ExpectedVersionDigest,
            CurrentVersionDigest = VersionDigest(record),
            CreatedAtUtc = DateTime.UtcNow,
            Fields = fields,
            Current = Map(record)
        };
    }

    private static IEnumerable<AiContentStructuralDiffFieldDto> ContentFields(
        AiGeneratedVocabularyDto current,
        AiGeneratedVocabularyDto attempted,
        AiGeneratedVocabularyDto? @base = null)
    {
        yield return Diff("word", @base?.Word, current.Word, attempted.Word);
        yield return Diff("meaning", @base?.Meaning, current.Meaning, attempted.Meaning);
        yield return Diff("pronunciation", @base?.Pronunciation, current.Pronunciation, attempted.Pronunciation);
        yield return Diff("partOfSpeech", @base?.PartOfSpeech, current.PartOfSpeech, attempted.PartOfSpeech);
        yield return Diff("cefrLevel", @base?.CefrLevel, current.CefrLevel, attempted.CefrLevel);
        yield return Diff("description", @base?.Description, current.Description, attempted.Description);
        yield return Diff("exampleSentence", @base?.ExampleSentence, current.ExampleSentence, attempted.ExampleSentence);
    }

    private static AiContentStructuralDiffFieldDto Diff(
        string field, string? baseValue, string? currentValue, string? attemptedValue)
    {
        var kind = string.Equals(currentValue, attemptedValue, StringComparison.Ordinal)
            ? "SAME_CHANGE"
            : string.Equals(baseValue, currentValue, StringComparison.Ordinal)
                ? "CLIENT_ONLY"
                : string.Equals(baseValue, attemptedValue, StringComparison.Ordinal)
                    ? "SERVER_ONLY"
                    : "HARD_CONFLICT";
        return new AiContentStructuralDiffFieldDto
        {
            Field = field,
            BaseValue = baseValue,
            CurrentValue = currentValue,
            AttemptedValue = attemptedValue,
            Kind = kind
        };
    }

    private static string VersionDigest(AiVocabularyContentRecord record) => VersionDigest(
        record.Id, record.CurrentRevision, record.ModerationStatus, record.CurrentContentSha256);

    private static string VersionDigest(
        Guid recordId, int revision, AiContentModerationStatus status, string contentSha256) =>
        Hash($"{recordId:N}|{revision}|{status}|{contentSha256}");

    private static Guid ConflictId(Guid recordId, string attemptedDigest, string currentDigest)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(
            $"M02-AI-CONFLICT-1|{recordId:N}|{attemptedDigest}|{currentDigest}"));
        return new Guid(bytes.AsSpan(0, 16));
    }

    private static AiContentModerationDto Map(AiVocabularyContentRecord record)
    {
        var revisions = record.Revisions.OrderBy(revision => revision.RevisionNumber).ToList();
        var lastEdit = revisions.LastOrDefault(revision => revision.Action == "EDITED");
        var rejection = revisions.LastOrDefault(revision => revision.Action == "REJECTED");
        return new AiContentModerationDto
        {
            Id = record.Id,
            RequestedByUserId = record.RequestedByUserId,
            Headword = record.Headword,
            Content = Deserialize(record.CurrentContentJson),
            ContractVersion = record.ContractVersion,
            ModelName = record.ModelName,
            ModelVersion = record.ModelVersion,
            PromptTemplateId = record.PromptTemplateId,
            QualityPolicyVersion = record.QualityPolicyVersion,
            GeneratedAtUtc = record.GeneratedAtUtc,
            ExpiresAtUtc = record.ExpiresAtUtc,
            ArchivedAtUtc = record.ArchivedAtUtc,
            GovernancePolicyVersion = AiStagingGovernancePolicy.Version,
            GenerationCostTokens = record.GenerationCostTokens,
            ModerationStatus = record.ModerationStatus.ToString(),
            CurrentRevision = record.CurrentRevision,
            VersionDigest = VersionDigest(record),
            RightsCleared = record.RightsCleared,
            ApprovedByUserId = record.ApprovedByUserId,
            ReviewedAtUtc = record.ReviewedAtUtc,
            IsHumanEdited = lastEdit is not null,
            EditedByUserId = lastEdit?.ActorUserId,
            EditedAtUtc = lastEdit?.CreatedAtUtc,
            RejectionReason = rejection?.Reason,
            Revisions = revisions.Select(revision => new AiContentRevisionDto
            {
                RevisionNumber = revision.RevisionNumber,
                Action = revision.Action,
                ActorUserId = revision.ActorUserId,
                CreatedAtUtc = revision.CreatedAtUtc,
                RightsCleared = revision.RightsCleared,
                Reason = revision.Reason,
                DecisionCategory = revision.DecisionCategory
            }).ToList()
        };
    }

    private static AiGeneratedVocabularyDto ToContent(VocabularyPreviewDto preview) => new()
    {
        Word = preview.Word,
        Meaning = preview.Meaning ?? string.Empty,
        Pronunciation = preview.Pronunciation ?? string.Empty,
        PartOfSpeech = preview.PartOfSpeech ?? string.Empty,
        CefrLevel = preview.CefrLevel ?? string.Empty,
        Description = preview.Description ?? string.Empty,
        ExampleSentence = preview.ExampleSentence ?? string.Empty
    };

    private static string Serialize(AiGeneratedVocabularyDto content) => JsonSerializer.Serialize(content, JsonOptions);
    private static AiGeneratedVocabularyDto Deserialize(string json) =>
        JsonSerializer.Deserialize<AiGeneratedVocabularyDto>(json, JsonOptions)
        ?? throw new InvalidOperationException("AI_CONTENT_SNAPSHOT_INVALID");
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private void AppendGovernanceAudit(Guid recordId, string action, int actorUserId, DateTime occurredAtUtc) =>
        dbContext.AiContentGovernanceAuditLogs.Add(new AiContentGovernanceAuditLog
        {
            AiVocabularyContentRecordId = recordId,
            Action = action,
            ActorUserId = actorUserId,
            OccurredAtUtc = occurredAtUtc,
            AffectedRecords = 1,
            PolicyVersion = AiStagingGovernancePolicy.Version
        });
}

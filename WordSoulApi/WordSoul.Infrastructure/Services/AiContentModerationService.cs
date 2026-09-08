using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

public sealed class AiContentModerationService(WordSoulDbContext dbContext) : IAiContentModerationService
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

        var content = ToContent(preview);
        EnsureContentAccepted(content);
        var json = Serialize(content);
        var digest = Hash(json);
        var now = DateTime.UtcNow;
        var record = new AiVocabularyContentRecord
        {
            RequestedByUserId = requestedByUserId,
            RequestItemId = requestItemId,
            Headword = content.Word,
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
            .Where(record => record.ModerationStatus == AiContentModerationStatus.PendingReview)
            .OrderBy(record => record.GeneratedAtUtc)
            .ToListAsync(cancellationToken);
        return records.Select(Map).ToList();
    }

    public async Task<AiContentModerationDto> EditAsync(
        Guid id,
        int actorUserId,
        int expectedRevision,
        AiGeneratedVocabularyDto content,
        CancellationToken cancellationToken = default)
    {
        await EnsureContentAdminAsync(actorUserId, cancellationToken);
        EnsureContentAccepted(content);
        var record = await GetRecordAsync(id, cancellationToken);
        EnsureRevision(record, expectedRevision);

        var json = Serialize(content);
        record.CurrentRevision++;
        record.CurrentContentJson = json;
        record.CurrentContentSha256 = Hash(json);
        record.Headword = content.Word;
        record.ModerationStatus = AiContentModerationStatus.PendingReview;
        record.RightsCleared = false;
        record.ApprovedByUserId = null;
        record.ReviewedAtUtc = null;
        AppendRevision(record, "EDITED", actorUserId, false);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(record);
    }

    public async Task<AiContentModerationDto> ApproveAsync(
        Guid id,
        int actorUserId,
        int expectedRevision,
        bool rightsCleared,
        CancellationToken cancellationToken = default)
    {
        await EnsureContentAdminAsync(actorUserId, cancellationToken);
        if (!rightsCleared)
            throw new InvalidOperationException("AI_RIGHTS_CLEARANCE_REQUIRED");
        var record = await GetRecordAsync(id, cancellationToken);
        EnsureRevision(record, expectedRevision);
        if (record.RequestedByUserId == actorUserId)
            throw new UnauthorizedAccessException("AI_SELF_APPROVAL_FORBIDDEN");

        record.CurrentRevision++;
        record.ModerationStatus = AiContentModerationStatus.Approved;
        record.RightsCleared = true;
        record.ApprovedByUserId = actorUserId;
        record.ReviewedAtUtc = DateTime.UtcNow;
        AppendRevision(record, "APPROVED", actorUserId, true);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(record);
    }

    public async Task<AiContentModerationDto> RejectAsync(
        Guid id,
        int actorUserId,
        int expectedRevision,
        CancellationToken cancellationToken = default)
    {
        await EnsureContentAdminAsync(actorUserId, cancellationToken);
        var record = await GetRecordAsync(id, cancellationToken);
        EnsureRevision(record, expectedRevision);
        record.CurrentRevision++;
        record.ModerationStatus = AiContentModerationStatus.Rejected;
        record.RightsCleared = false;
        record.ApprovedByUserId = null;
        record.ReviewedAtUtc = DateTime.UtcNow;
        AppendRevision(record, "REJECTED", actorUserId, false);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(record);
    }

    public async Task<AiGeneratedVocabularyDto> ResolveApprovedContentAsync(
        Guid id,
        int requestedByUserId,
        CancellationToken cancellationToken = default)
    {
        var record = await dbContext.AiVocabularyContentRecords.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("AI_CONTENT_RECORD_NOT_FOUND");
        if (record.RequestedByUserId != requestedByUserId ||
            record.ModerationStatus != AiContentModerationStatus.Approved ||
            !record.RightsCleared || record.ApprovedByUserId is null)
            throw new UnauthorizedAccessException("UNAUTHORIZED_AI_PUBLISH");
        if (record.VocabularyId is not null)
            throw new InvalidOperationException("AI_CONTENT_ALREADY_CONSUMED");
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

    private static void EnsureRevision(AiVocabularyContentRecord record, int expectedRevision)
    {
        if (record.CurrentRevision != expectedRevision)
            throw new InvalidOperationException("AI_CONTENT_REVISION_CONFLICT");
    }

    private static void EnsureContentAccepted(AiGeneratedVocabularyDto content)
    {
        var quality = AiVocabularyQualityPolicy.EvaluateOutput(content.Word, content);
        if (!quality.IsAccepted)
            throw new InvalidOperationException(quality.ReasonCode ?? "AI_CONTENT_QUALITY_REJECTED");
    }

    private static void AppendRevision(
        AiVocabularyContentRecord record,
        string action,
        int actorUserId,
        bool rightsCleared) => record.Revisions.Add(new AiVocabularyContentRevision
        {
            RevisionNumber = record.CurrentRevision,
            Action = action,
            ActorUserId = actorUserId,
            CreatedAtUtc = DateTime.UtcNow,
            ContentSnapshotJson = record.CurrentContentJson,
            ContentSha256 = record.CurrentContentSha256,
            RightsCleared = rightsCleared
        });

    private static AiContentModerationDto Map(AiVocabularyContentRecord record) => new()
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
        GenerationCostTokens = record.GenerationCostTokens,
        ModerationStatus = record.ModerationStatus.ToString(),
        CurrentRevision = record.CurrentRevision,
        RightsCleared = record.RightsCleared,
        ApprovedByUserId = record.ApprovedByUserId,
        ReviewedAtUtc = record.ReviewedAtUtc
    };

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
}

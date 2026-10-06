using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Models;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

public sealed class VocabularyAssetReplacementService(
    WordSoulDbContext dbContext,
    IDistributedCache cache) : IVocabularyAssetReplacementService
{
    private static readonly SemaphoreSlim[] MutationGates =
        Enumerable.Range(0, 256).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    private static readonly HashSet<string> AudioMimeTypes =
        ["audio/mpeg", "audio/wav", "audio/x-wav", "audio/ogg", "audio/webm"];
    private static readonly HashSet<string> ImageMimeTypes =
        ["image/jpeg", "image/png", "image/webp", "image/gif"];

    public async Task<VocabularyAssetReplacementResultDto> ReplaceAsync(
        int vocabularyId,
        int actorUserId,
        ReplaceVocabularyAssetDto request,
        CancellationToken cancellationToken = default)
    {
        var gate = MutationGates[(int)((uint)vocabularyId % MutationGates.Length)];
        await gate.WaitAsync(cancellationToken);
        try
        {
            return await ReplaceUnderGateAsync(vocabularyId, actorUserId, request, cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("VOCABULARY_ASSET_VERSION_CONFLICT");
        }
        catch (DbUpdateException)
        {
            dbContext.ChangeTracker.Clear();
            var committed = await dbContext.VocabularyAssetReplacementOperations.AsNoTracking()
                .SingleOrDefaultAsync(item => item.OperationId == request.OperationId, cancellationToken);
            if (committed is not null)
                return await ReplayAsync(committed, Fingerprint(vocabularyId, actorUserId, request), cancellationToken);
            var currentVersion = await dbContext.Vocabularies.AsNoTracking()
                .Where(item => item.Id == vocabularyId)
                .Select(item => (int?)item.AssetRevisionVersion)
                .SingleOrDefaultAsync(cancellationToken);
            if (currentVersion.HasValue && currentVersion.Value != request.ExpectedRevisionVersion)
                throw new InvalidOperationException("VOCABULARY_ASSET_VERSION_CONFLICT");
            throw;
        }
        catch (InvalidOperationException exception) when (
            exception.Message is "ASSET_RIGHTS_NOT_CLEARED" or "ASSET_MIME_TYPE_MISMATCH")
        {
            await RecordRejectedAuditAsync(vocabularyId, actorUserId, request, exception.Message);
            throw;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<VocabularyAssetReplacementResultDto> ReplaceUnderGateAsync(
        int vocabularyId,
        int actorUserId,
        ReplaceVocabularyAssetDto request,
        CancellationToken cancellationToken)
    {
        if (actorUserId <= 0) throw new UnauthorizedAccessException("CONTENT_ADMIN_REQUIRED");
        ValidateRequest(request);
        var fingerprint = Fingerprint(vocabularyId, actorUserId, request);
        var existing = await dbContext.VocabularyAssetReplacementOperations.AsNoTracking()
            .SingleOrDefaultAsync(item => item.OperationId == request.OperationId, cancellationToken);
        if (existing is not null)
            return await ReplayAsync(existing, fingerprint, cancellationToken);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        var vocabulary = await dbContext.Vocabularies
            .SingleOrDefaultAsync(item => item.Id == vocabularyId, cancellationToken)
            ?? throw new KeyNotFoundException("VOCABULARY_NOT_FOUND");
        if (vocabulary.AssetRevisionVersion != request.ExpectedRevisionVersion)
            throw new InvalidOperationException("VOCABULARY_ASSET_VERSION_CONFLICT");
        if (vocabulary.PublicationStatus is not VocabularyPublicationStatus.Draft and
            not VocabularyPublicationStatus.Published)
            throw new InvalidOperationException("VOCABULARY_ASSET_REPLACEMENT_NOT_ALLOWED");

        var isPublished = vocabulary.PublicationStatus == VocabularyPublicationStatus.Published;
        if (isPublished)
            await PinLegacyActiveSessionsAsync(vocabulary, cancellationToken);

        var currentSnapshot = VocabularyContentSnapshot.From(vocabulary);
        var currentVersion = vocabulary.AssetRevisionVersion;
        var currentDigest = vocabulary.AssetRevisionDigest ?? currentSnapshot.Digest();
        var hasRevision = await dbContext.VocabularyRevisions.AnyAsync(
            item => item.VocabularyId == vocabulary.Id, cancellationToken);
        if (isPublished && !hasRevision)
        {
            currentVersion = checked(currentVersion + 1);
            currentDigest = currentSnapshot.Digest();
            dbContext.VocabularyRevisions.Add(new VocabularyRevision
            {
                VocabularyId = vocabulary.Id,
                Version = currentVersion,
                Digest = currentDigest,
                SnapshotJson = currentSnapshot.Serialize(),
                AudioAssetId = vocabulary.PronunciationAssetId,
                ImageAssetId = vocabulary.ImageAssetId,
                ActorUserId = actorUserId,
                ChangeSummary = "Baseline created before first managed asset replacement.",
                PolicyVersion = VocabularyAssetReplacementPolicy.Version
            });
        }

        var oldAssetId = request.AssetKind == LearningAssetKind.Audio
            ? vocabulary.PronunciationAssetId
            : vocabulary.ImageAssetId;
        var newAsset = await GetVerifiedAssetAsync(request, cancellationToken);
        var decision = VocabularyAssetReplacementPolicy.Evaluate(new AssetReplacementRequest(
            request.AssetKind == LearningAssetKind.Audio ? LearningAssetType.Audio : LearningAssetType.Image,
            oldAssetId?.ToString("D"), newAsset.Id.ToString("D"),
            newAsset.RightsCleared, newAsset.LicenseType, true,
            currentVersion, currentDigest, vocabulary.QualityScore,
            string.IsNullOrWhiteSpace(vocabulary.PronunciationUrl)));
        if (!decision.Allowed) throw new InvalidOperationException(decision.IssueCode);

        if (oldAssetId.HasValue)
        {
            var oldAsset = await dbContext.LearningAssets
                .SingleOrDefaultAsync(asset => asset.Id == oldAssetId.Value, cancellationToken);
            if (oldAsset is null)
                throw new InvalidOperationException("CURRENT_ASSET_METADATA_NOT_FOUND");
            if (oldAsset.ActiveReferenceCount <= 0)
                throw new InvalidOperationException("ASSET_REFERENCE_COUNT_INVALID");
            oldAsset.ActiveReferenceCount--;
        }
        newAsset.ActiveReferenceCount = checked(newAsset.ActiveReferenceCount + 1);

        var previousQuality = vocabulary.QualityScore;
        if (request.AssetKind == LearningAssetKind.Audio)
        {
            vocabulary.PronunciationAssetId = newAsset.Id;
            vocabulary.PronunciationUrl = newAsset.Uri;
            vocabulary.PronunciationAudioRightsCleared = newAsset.RightsCleared;
            vocabulary.PronunciationAudioSourceUrl = newAsset.Uri;
            vocabulary.PronunciationAudioLicense = newAsset.LicenseType;
            vocabulary.PronunciationAudioAttribution = newAsset.Attribution;
            vocabulary.PronunciationAudioSourceSha1 = null;
        }
        else
        {
            vocabulary.ImageAssetId = newAsset.Id;
            vocabulary.ImageUrl = newAsset.Uri;
        }
        vocabulary.QualityScore = decision.NewQualityScore;
        vocabulary.AssetRevisionVersion = decision.NewRevision;

        var replacementSnapshot = VocabularyContentSnapshot.From(vocabulary);
        var replacementDigest = replacementSnapshot.Digest();
        vocabulary.AssetRevisionDigest = replacementDigest;
        if (isPublished)
        {
            dbContext.VocabularyRevisions.Add(new VocabularyRevision
            {
                VocabularyId = vocabulary.Id,
                Version = decision.NewRevision,
                Digest = replacementDigest,
                SnapshotJson = replacementSnapshot.Serialize(),
                AudioAssetId = vocabulary.PronunciationAssetId,
                ImageAssetId = vocabulary.ImageAssetId,
                ActorUserId = actorUserId,
                ChangeSummary = $"Replaced {request.AssetKind.ToString().ToLowerInvariant()} asset.",
                PolicyVersion = VocabularyAssetReplacementPolicy.Version
            });
        }

        var operation = new VocabularyAssetReplacementOperation
        {
            OperationId = request.OperationId,
            VocabularyId = vocabulary.Id,
            ActorUserId = actorUserId,
            AssetKind = request.AssetKind,
            OldAssetId = oldAssetId,
            NewAssetId = newAsset.Id,
            PayloadFingerprint = fingerprint,
            ResultingRevisionVersion = decision.NewRevision,
            ResultingRevisionDigest = replacementDigest,
            PreviousQualityScore = previousQuality,
            ResultingQualityScore = decision.NewQualityScore,
            PolicyVersion = VocabularyAssetReplacementPolicy.Version
        };
        dbContext.VocabularyAssetReplacementOperations.Add(operation);
        dbContext.VocabularyAssetReplacementAudits.Add(new VocabularyAssetReplacementAudit
        {
            OperationId = request.OperationId,
            VocabularyId = vocabulary.Id,
            ActorUserId = actorUserId,
            AssetKind = request.AssetKind,
            OldAssetId = oldAssetId,
            NewAssetId = newAsset.Id,
            EventCode = "ACT-M11-02-REPLACE",
            ReasonCode = "REPLACED",
            PayloadFingerprint = fingerprint
        });
        dbContext.ActivityLogs.Add(new ActivityLog
        {
            UserId = actorUserId,
            Action = "ACT-M11-02-REPLACE",
            Details = $"v={vocabulary.Id};o={oldAssetId?.ToString("D") ?? "-"};n={newAsset.Id:D};r={decision.NewRevision}"
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await InvalidateAsync(vocabulary.Id, CancellationToken.None);
        return ToResult(operation, replayed: false);
    }

    private async Task RecordRejectedAuditAsync(
        int vocabularyId,
        int actorUserId,
        ReplaceVocabularyAssetDto request,
        string reasonCode)
    {
        dbContext.ChangeTracker.Clear();
        var eventCode = reasonCode == "ASSET_RIGHTS_NOT_CLEARED"
            ? "ACT-M11-02-REJECT_RIGHTS"
            : "ACT-M11-02-REJECT_MIME";
        if (await dbContext.VocabularyAssetReplacementAudits.AsNoTracking().AnyAsync(
                audit => audit.OperationId == request.OperationId && audit.EventCode == eventCode))
            return;
        dbContext.VocabularyAssetReplacementAudits.Add(new VocabularyAssetReplacementAudit
        {
            OperationId = request.OperationId,
            VocabularyId = vocabularyId,
            ActorUserId = actorUserId,
            AssetKind = request.AssetKind,
            NewAssetId = request.NewAssetId,
            EventCode = eventCode,
            ReasonCode = reasonCode,
            PayloadFingerprint = Fingerprint(vocabularyId, actorUserId, request)
        });
        try
        {
            await dbContext.SaveChangesAsync(CancellationToken.None);
        }
        catch (DbUpdateException)
        {
            dbContext.ChangeTracker.Clear();
            if (!await dbContext.VocabularyAssetReplacementAudits.AsNoTracking().AnyAsync(
                    audit => audit.OperationId == request.OperationId && audit.EventCode == eventCode))
                throw;
        }
    }

    private async Task PinLegacyActiveSessionsAsync(Vocabulary vocabulary, CancellationToken cancellationToken)
    {
        var snapshot = VocabularyContentSnapshot.From(vocabulary);
        var json = snapshot.Serialize();
        var digest = vocabulary.AssetRevisionDigest ?? snapshot.Digest();
        var rows = await dbContext.SessionVocabularies
            .Where(item => item.VocabularyId == vocabulary.Id &&
                           !item.LearningSession!.IsCompleted &&
                           item.ContentSnapshotJson == null)
            .ToListAsync(cancellationToken);
        foreach (var row in rows)
        {
            row.ContentSnapshotJson = json;
            row.ContentRevisionDigest = digest;
        }
    }

    private async Task<LearningAsset> GetVerifiedAssetAsync(
        ReplaceVocabularyAssetDto request, CancellationToken cancellationToken)
    {
        var asset = await dbContext.LearningAssets
            .SingleOrDefaultAsync(item => item.Id == request.NewAssetId, cancellationToken)
            ?? throw new KeyNotFoundException("VERIFIED_ASSET_NOT_FOUND");
        if (asset.Kind != request.AssetKind)
            throw new InvalidOperationException("ASSET_MIME_TYPE_MISMATCH");
        ValidateVerifiedAsset(asset);
        return asset;
    }

    private static void ValidateRequest(ReplaceVocabularyAssetDto request)
    {
        if (request.OperationId == Guid.Empty) throw new InvalidOperationException("OPERATION_ID_REQUIRED");
        if (!Enum.IsDefined(request.AssetKind)) throw new InvalidOperationException("INVALID_ASSET_KIND");
        if (request.NewAssetId == Guid.Empty) throw new InvalidOperationException("ASSET_ID_REQUIRED");
    }

    private static void ValidateVerifiedAsset(LearningAsset asset)
    {
        if (!asset.RightsCleared || string.IsNullOrWhiteSpace(asset.LicenseType))
            throw new InvalidOperationException("ASSET_RIGHTS_NOT_CLEARED");
        if (!Uri.TryCreate(asset.Uri, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("INVALID_ASSET_URI");
        if (asset.Sha256.Length != 64 || asset.Sha256.Any(character => !Uri.IsHexDigit(character)))
            throw new InvalidOperationException("INVALID_ASSET_SHA256");
        var mime = asset.MimeType.ToLowerInvariant();
        var allowed = asset.Kind == LearningAssetKind.Audio ? AudioMimeTypes : ImageMimeTypes;
        if (!allowed.Contains(mime)) throw new InvalidOperationException("ASSET_MIME_TYPE_MISMATCH");
    }

    private async Task<VocabularyAssetReplacementResultDto> ReplayAsync(
        VocabularyAssetReplacementOperation operation,
        string fingerprint,
        CancellationToken cancellationToken)
    {
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(operation.PayloadFingerprint),
                Encoding.ASCII.GetBytes(fingerprint)))
            throw new InvalidOperationException("IDEMPOTENCY_CONFLICT");
        await InvalidateAsync(operation.VocabularyId, cancellationToken);
        return ToResult(operation, replayed: true);
    }

    private async Task InvalidateAsync(int vocabularyId, CancellationToken cancellationToken)
    {
        await cache.RemoveAsync($"wordsoul:vocab:{vocabularyId}", cancellationToken);
        var setIds = await dbContext.SetVocabularies.AsNoTracking()
            .Where(link => link.VocabularyId == vocabularyId)
            .Select(link => link.VocabularySetId)
            .Distinct().ToListAsync(cancellationToken);
        foreach (var setId in setIds)
            await cache.RemoveAsync($"lesson_payload:{setId}", cancellationToken);
    }

    private static string Fingerprint(int vocabularyId, int actorUserId, ReplaceVocabularyAssetDto request)
    {
        var source = string.Join('|', vocabularyId, actorUserId, request.ExpectedRevisionVersion,
            request.AssetKind, request.NewAssetId);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source))).ToLowerInvariant();
    }

    private static VocabularyAssetReplacementResultDto ToResult(
        VocabularyAssetReplacementOperation operation, bool replayed) => new(
        operation.OperationId, operation.VocabularyId, operation.AssetKind,
        operation.OldAssetId, operation.NewAssetId, operation.ResultingRevisionVersion,
        operation.ResultingRevisionDigest, operation.ResultingQualityScore,
        replayed, operation.PolicyVersion);
}

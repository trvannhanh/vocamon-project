using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

public sealed class AiContentCollaborationService(
    IConnectionMultiplexer redis,
    WordSoulDbContext dbContext,
    ILogger<AiContentCollaborationService> logger) : IAiContentCollaborationService
{
    private static readonly TimeSpan LeaseTtl = TimeSpan.FromMinutes(AiContentCollaborationPolicy.LeaseMinutes);
    private const string AcquireScript = """
        if redis.call('EXISTS', KEYS[1]) == 0 then
          redis.call('HSET', KEYS[1],
            'token', ARGV[1], 'actor', ARGV[2], 'display', ARGV[3],
            'issued', ARGV[4], 'expires', ARGV[5])
          redis.call('PEXPIRE', KEYS[1], ARGV[6])
          return 1
        end
        return 0
        """;
    private const string HeartbeatScript = """
        if redis.call('HGET', KEYS[1], 'actor') == ARGV[1]
           and redis.call('HGET', KEYS[1], 'token') == ARGV[2] then
          redis.call('HSET', KEYS[1], 'expires', ARGV[3])
          redis.call('PEXPIRE', KEYS[1], ARGV[4])
          return 1
        end
        return 0
        """;
    private const string ReleaseScript = """
        if redis.call('HGET', KEYS[1], 'actor') == ARGV[1]
           and redis.call('HGET', KEYS[1], 'token') == ARGV[2] then
          return redis.call('DEL', KEYS[1])
        end
        return 0
        """;

    public async Task<AiContentCollaborationSnapshotDto> GetAsync(
        Guid recordId, int actorUserId, string? leaseToken = null, CancellationToken cancellationToken = default)
    {
        await EnsureRecordAndEditorAsync(recordId, actorUserId, cancellationToken);
        return await ReadOrDegradeAsync(recordId, actorUserId, leaseToken, cancellationToken);
    }

    public async Task<AiContentCollaborationSnapshotDto> AcquireAsync(
        Guid recordId, int actorUserId, string? leaseToken = null, CancellationToken cancellationToken = default)
    {
        var displayName = await EnsureRecordAndEditorAsync(recordId, actorUserId, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var existing = await ReadCoreAsync(recordId, actorUserId, leaseToken);
            if (existing is { IsLeaseOwner: true })
                return await HeartbeatAsync(recordId, actorUserId, leaseToken, cancellationToken);
            if (existing is not null)
                return existing;

            var now = DateTime.UtcNow;
            var expires = now.Add(LeaseTtl);
            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var acquired = (long)await redis.GetDatabase().ScriptEvaluateAsync(
                AcquireScript,
                [LeaseKey(recordId)],
                [token, actorUserId, displayName, Format(now), Format(expires), (long)LeaseTtl.TotalMilliseconds]);
            if (acquired == 0)
                return await ReadCoreAsync(recordId, actorUserId, leaseToken)
                       ?? Degraded(recordId, AiContentCollaborationPolicy.LeaseHeldCode);
            return new AiContentCollaborationSnapshotDto
            {
                RecordId = recordId,
                CollaborationAvailable = true,
                CanEdit = true,
                IsLeaseOwner = true,
                LeaseToken = token,
                EditorUserId = actorUserId,
                EditorDisplayName = displayName,
                IssuedAtUtc = now,
                ExpiresAtUtc = expires
            };
        }
        catch (RedisException exception)
        {
            return LogAndDegrade(recordId, exception);
        }
    }

    public async Task<AiContentCollaborationSnapshotDto> HeartbeatAsync(
        Guid recordId, int actorUserId, string? leaseToken, CancellationToken cancellationToken = default)
    {
        await EnsureRecordAndEditorAsync(recordId, actorUserId, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            if (string.IsNullOrWhiteSpace(leaseToken))
                throw new InvalidOperationException(AiContentCollaborationPolicy.LeaseInvalidCode);
            var expires = DateTime.UtcNow.Add(LeaseTtl);
            var renewed = (long)await redis.GetDatabase().ScriptEvaluateAsync(
                HeartbeatScript,
                [LeaseKey(recordId)],
                [actorUserId, leaseToken, Format(expires), (long)LeaseTtl.TotalMilliseconds]);
            if (renewed == 0)
                throw new InvalidOperationException(AiContentCollaborationPolicy.LeaseInvalidCode);
            return await ReadCoreAsync(recordId, actorUserId, leaseToken)
                   ?? throw new InvalidOperationException(AiContentCollaborationPolicy.LeaseInvalidCode);
        }
        catch (RedisException exception)
        {
            return LogAndDegrade(recordId, exception);
        }
    }

    public async Task<AiContentCollaborationSnapshotDto> ReleaseAsync(
        Guid recordId, int actorUserId, string? leaseToken, CancellationToken cancellationToken = default)
    {
        await EnsureRecordAndEditorAsync(recordId, actorUserId, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            if (!string.IsNullOrWhiteSpace(leaseToken))
                await redis.GetDatabase().ScriptEvaluateAsync(
                    ReleaseScript,
                    [LeaseKey(recordId)],
                    [actorUserId, leaseToken]);
            return await ReadCoreAsync(recordId, actorUserId, null)
                   ?? AvailableWithoutLease(recordId);
        }
        catch (RedisException exception)
        {
            return LogAndDegrade(recordId, exception);
        }
    }

    public async Task<AiContentCollaborationSnapshotDto> ForceReleaseAsync(
        Guid recordId, int actorUserId, string reason, CancellationToken cancellationToken = default)
    {
        var normalizedReason = reason.Trim();
        if (normalizedReason.Length is < 10 or > 500)
            throw new InvalidOperationException("AI_EDIT_LEASE_FORCE_RELEASE_REASON_INVALID");
        var role = await dbContext.Users.AsNoTracking()
            .Where(user => user.Id == actorUserId && user.IsActive)
            .Select(user => (UserRole?)user.Role)
            .SingleOrDefaultAsync(cancellationToken);
        if (role != UserRole.SuperAdmin)
            throw new UnauthorizedAccessException("AI_EDIT_LEASE_FORCE_RELEASE_FORBIDDEN");
        if (!await dbContext.AiVocabularyContentRecords.AsNoTracking()
                .AnyAsync(record => record.Id == recordId, cancellationToken))
            throw new KeyNotFoundException("AI_CONTENT_RECORD_NOT_FOUND");
        dbContext.AiContentGovernanceAuditLogs.Add(new AiContentGovernanceAuditLog
        {
            AiVocabularyContentRecordId = recordId,
            Action = "LEASE_FORCE_RELEASE_REQUESTED",
            ActorUserId = actorUserId,
            OccurredAtUtc = DateTime.UtcNow,
            AffectedRecords = 0,
            PolicyVersion = AiContentCollaborationPolicy.Version,
            Details = JsonSerializer.Serialize(new { Reason = normalizedReason })
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        AiContentCollaborationSnapshotDto result;
        string auditAction;
        var affectedRecords = 0;
        AiContentCollaborationSnapshotDto? previous = null;
        try
        {
            previous = await ReadCoreAsync(recordId, actorUserId, null);
            var deleted = await redis.GetDatabase().KeyDeleteAsync(LeaseKey(recordId));
            result = AvailableWithoutLease(recordId);
            auditAction = deleted ? "LEASE_FORCE_RELEASED" : "LEASE_FORCE_RELEASE_NOOP";
            affectedRecords = deleted ? 1 : 0;
        }
        catch (RedisException exception)
        {
            logger.LogWarning(exception,
                "AI collaboration Redis unavailable during force release | RecordId={RecordId}", recordId);
            result = Degraded(recordId, AiContentCollaborationPolicy.RedisUnavailableWarning);
            auditAction = "LEASE_FORCE_RELEASE_FAILED";
        }

        dbContext.AiContentGovernanceAuditLogs.Add(new AiContentGovernanceAuditLog
        {
            AiVocabularyContentRecordId = recordId,
            Action = auditAction,
            ActorUserId = actorUserId,
            OccurredAtUtc = DateTime.UtcNow,
            AffectedRecords = affectedRecords,
            PolicyVersion = AiContentCollaborationPolicy.Version,
            Details = JsonSerializer.Serialize(new
            {
                Reason = normalizedReason,
                PreviousEditorUserId = previous?.EditorUserId,
                PreviousEditorDisplayName = previous?.EditorDisplayName
            })
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return result;
    }

    public async Task EnsureMutationAllowedAsync(
        Guid recordId, int actorUserId, string? leaseToken, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var snapshot = await ReadCoreAsync(recordId, actorUserId, leaseToken);
            if (snapshot is null)
                throw new InvalidOperationException(AiContentCollaborationPolicy.LeaseRequiredCode);
            if (!snapshot.IsLeaseOwner || string.IsNullOrWhiteSpace(leaseToken) ||
                !CryptographicOperations.FixedTimeEquals(
                    Convert.FromHexString(snapshot.LeaseToken!), Convert.FromHexString(leaseToken)))
                throw new InvalidOperationException(AiContentCollaborationPolicy.LeaseInvalidCode);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException(AiContentCollaborationPolicy.LeaseInvalidCode);
        }
        catch (RedisException exception)
        {
            logger.LogWarning(exception,
                "AI collaboration Redis unavailable; relying on SQL CAS | RecordId={RecordId}", recordId);
        }
    }

    private async Task<AiContentCollaborationSnapshotDto> ReadOrDegradeAsync(
        Guid recordId, int actorUserId, string? leaseToken, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            return await ReadCoreAsync(recordId, actorUserId, leaseToken) ?? AvailableWithoutLease(recordId);
        }
        catch (RedisException exception)
        {
            return LogAndDegrade(recordId, exception);
        }
    }

    private async Task<AiContentCollaborationSnapshotDto?> ReadCoreAsync(
        Guid recordId, int actorUserId, string? leaseToken)
    {
        var database = redis.GetDatabase();
        var key = LeaseKey(recordId);
        var values = await database.HashGetAllAsync(key);
        if (values.Length == 0) return null;
        var map = values.ToDictionary(item => item.Name.ToString(), item => item.Value.ToString(), StringComparer.Ordinal);
        if (!map.TryGetValue("actor", out var actorValue) ||
            !int.TryParse(actorValue, NumberStyles.None, CultureInfo.InvariantCulture, out var editorId) ||
            !map.TryGetValue("token", out var storedToken) || !IsValidToken(storedToken) ||
            !map.TryGetValue("display", out var displayName) ||
            !map.TryGetValue("issued", out var issuedValue) ||
            !DateTime.TryParse(issuedValue, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var issuedAtUtc) ||
            !map.TryGetValue("expires", out var expiresValue) ||
            !DateTime.TryParse(expiresValue, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var expiresAtUtc))
        {
            logger.LogWarning("Discarding malformed AI edit lease | RecordId={RecordId}", recordId);
            await database.KeyDeleteAsync(key);
            return null;
        }
        var owner = editorId == actorUserId && TokensMatch(storedToken, leaseToken);
        return new AiContentCollaborationSnapshotDto
        {
            RecordId = recordId,
            CollaborationAvailable = true,
            CanEdit = owner,
            IsLeaseOwner = owner,
            LeaseToken = owner ? storedToken : null,
            EditorUserId = editorId,
            EditorDisplayName = displayName,
            IssuedAtUtc = issuedAtUtc,
            ExpiresAtUtc = expiresAtUtc,
            WarningCode = owner ? null : AiContentCollaborationPolicy.LeaseHeldCode
        };
    }

    private async Task<string> EnsureRecordAndEditorAsync(
        Guid recordId, int actorUserId, CancellationToken cancellationToken)
    {
        if (!await dbContext.AiVocabularyContentRecords.AsNoTracking()
                .AnyAsync(record => record.Id == recordId, cancellationToken))
            throw new KeyNotFoundException("AI_CONTENT_RECORD_NOT_FOUND");
        var editor = await dbContext.Users.AsNoTracking()
            .Where(user => user.Id == actorUserId && user.IsActive &&
                           (user.Role == UserRole.Admin || user.Role == UserRole.SuperAdmin))
            .Select(user => new { user.Id, user.Username })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new UnauthorizedAccessException("UNAUTHORIZED_AI_MODERATION");
        return string.IsNullOrWhiteSpace(editor.Username) ? $"Admin #{editor.Id}" : editor.Username;
    }

    private AiContentCollaborationSnapshotDto LogAndDegrade(Guid recordId, RedisException exception)
    {
        logger.LogWarning(exception,
            "AI collaboration Redis unavailable; SQL CAS remains active | RecordId={RecordId}", recordId);
        return Degraded(recordId, AiContentCollaborationPolicy.RedisUnavailableWarning);
    }

    private static AiContentCollaborationSnapshotDto AvailableWithoutLease(Guid recordId) => new()
    {
        RecordId = recordId,
        CollaborationAvailable = true,
        CanEdit = true
    };

    private static AiContentCollaborationSnapshotDto Degraded(Guid recordId, string warningCode) => new()
    {
        RecordId = recordId,
        CollaborationAvailable = false,
        CanEdit = true,
        WarningCode = warningCode
    };

    private static RedisKey LeaseKey(Guid recordId) => $"wordsoul:edit-lease:ai-content:{recordId:N}";
    private static string Format(DateTime value) => value.ToString("O", CultureInfo.InvariantCulture);

    private static bool TokensMatch(string storedToken, string? candidateToken)
    {
        if (string.IsNullOrWhiteSpace(candidateToken)) return false;
        try
        {
            return CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(storedToken), Convert.FromHexString(candidateToken));
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool IsValidToken(string token)
    {
        if (token.Length != 64) return false;
        try
        {
            return Convert.FromHexString(token).Length == 32;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

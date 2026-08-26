using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.Application.Services;

public sealed class PronunciationSkillMessageConsumer(
    IPronunciationSkillProfileService profileService,
    IUnitOfWork uow) : IPronunciationSkillMessageConsumer
{
    public async Task<PronunciationSkillConsumeResult> ConsumeAsync(
        PronunciationResultReleasedV1 message, CancellationToken ct = default)
    {
        var digest = PronunciationSkillProfileService.ComputeDigest(message);
        var rejection = RejectionReason(message);
        if (rejection is not null)
            return await QuarantineAsync(message, digest, rejection, "REJECTED", ct);

        try
        {
            var profile = await profileService.ApplyAsync(message, ct);
            return new PronunciationSkillConsumeResult
            {
                Status = profile.Replayed ? "REPLAYED" : "APPLIED",
                Acknowledge = true,
                ReasonCode = profile.Replayed ? "EXACT_REPLAY" : "PROFILE_UPDATED",
                Profile = profile
            };
        }
        catch (IdempotencyConflictException)
        {
            return await QuarantineAsync(
                message, digest, "IDEMPOTENCY_CONFLICT", "QUARANTINED", ct);
        }
        catch (BadRequestException)
        {
            return await QuarantineAsync(message, digest, "PAYLOAD_INVALID", "REJECTED", ct);
        }
    }

    public async Task<PronunciationSkillReconcileResult> ReconcileAsync(
        Guid eventId, Guid audioAttemptId, string payloadDigest, CancellationToken ct = default)
    {
        if (eventId == Guid.Empty || audioAttemptId == Guid.Empty ||
            payloadDigest.Length != 64 || payloadDigest.Any(x => !Uri.IsHexDigit(x)))
            throw new BadRequestException("Pronunciation reconcile identity is invalid.");

        var result = await uow.PronunciationSkillProfile.ReconcileAsync(
            PronunciationSkillProfileService.ConsumerId,
            eventId, audioAttemptId, payloadDigest.ToUpperInvariant(), ct);
        return new PronunciationSkillReconcileResult
        {
            Outcome = result.Outcome,
            Acknowledge = result.Outcome == "APPLIED",
            ProfileId = result.Profile?.Id,
            QuarantineId = result.Quarantine?.Id
        };
    }

    private async Task<PronunciationSkillConsumeResult> QuarantineAsync(
        PronunciationResultReleasedV1 message,
        string digest,
        string reasonCode,
        string status,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var record = await uow.PronunciationSkillProfile.RecordQuarantineAsync(
            new PronunciationSkillQuarantineRecord
            {
                ConsumerId = PronunciationSkillProfileService.ConsumerId,
                EventId = message.EventId,
                Source = message.Source ?? "",
                AudioAttemptId = message.AudioAttemptId,
                EventType = message.EventType ?? "",
                DeduplicationKey = message.DeduplicationKey ?? "",
                PayloadDigest = digest,
                ReasonCode = reasonCode,
                Status = "OPEN",
                FirstSeenAtUtc = now,
                LastSeenAtUtc = now,
                DeliveryCount = 1
            }, ct);
        return new PronunciationSkillConsumeResult
        {
            Status = status,
            Acknowledge = false,
            ReasonCode = reasonCode,
            QuarantineId = record.Id
        };
    }

    private static string? RejectionReason(PronunciationResultReleasedV1 message)
    {
        if (message.EventType != PronunciationSkillProfileService.EventType ||
            message.SchemaVersion != PronunciationSkillProfileService.SchemaVersion ||
            message.Source != PronunciationSkillProfileService.Source)
            return "SCHEMA_UNSUPPORTED";
        if (message.DeduplicationKey !=
            PronunciationSkillProfileService.ExpectedDeduplicationKey(message.AudioAttemptId))
            return "DEDUPLICATION_KEY_INVALID";
        return null;
    }
}

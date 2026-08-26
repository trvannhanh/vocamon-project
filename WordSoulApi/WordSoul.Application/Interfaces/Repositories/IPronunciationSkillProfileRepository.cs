using WordSoul.Domain.Entities;

namespace WordSoul.Application.Interfaces.Repositories;

public interface IPronunciationSkillProfileRepository
{
    Task<PronunciationSkillApplyData> ApplyAsync(
        PronunciationSkillEvidence evidence,
        PronunciationSkillInboxClaim claim,
        CancellationToken ct = default);
    Task<PronunciationSkillQuarantineRecord> RecordQuarantineAsync(
        PronunciationSkillQuarantineRecord record, CancellationToken ct = default);
    Task<PronunciationSkillReconcileData> ReconcileAsync(
        string consumerId, Guid eventId, Guid audioAttemptId, string payloadDigest,
        CancellationToken ct = default);
}

public sealed record PronunciationSkillApplyData(
    PronunciationSkillProfile Profile,
    bool Replayed);

public sealed record PronunciationSkillReconcileData(
    string Outcome,
    PronunciationSkillProfile? Profile,
    PronunciationSkillQuarantineRecord? Quarantine);

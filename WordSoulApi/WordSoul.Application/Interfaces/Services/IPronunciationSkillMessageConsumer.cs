using WordSoul.Application.DTOs.Pronunciation;

namespace WordSoul.Application.Interfaces.Services;

public interface IPronunciationSkillMessageConsumer
{
    Task<PronunciationSkillConsumeResult> ConsumeAsync(
        PronunciationResultReleasedV1 message, CancellationToken ct = default);
    Task<PronunciationSkillReconcileResult> ReconcileAsync(
        Guid eventId, Guid audioAttemptId, string payloadDigest, CancellationToken ct = default);
}

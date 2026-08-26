using WordSoul.Domain.Entities;

namespace WordSoul.Application.Interfaces.Repositories;

public interface IPronunciationSkillProfileRepository
{
    Task<PronunciationSkillApplyData> ApplyAsync(
        PronunciationSkillEvidence evidence, CancellationToken ct = default);
}

public sealed record PronunciationSkillApplyData(
    PronunciationSkillProfile Profile,
    bool Replayed);

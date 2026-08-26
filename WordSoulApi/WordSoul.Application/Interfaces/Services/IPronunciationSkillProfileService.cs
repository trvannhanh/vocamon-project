using WordSoul.Application.DTOs.Pronunciation;

namespace WordSoul.Application.Interfaces.Services;

public interface IPronunciationSkillProfileService
{
    Task<PronunciationSkillProfileDto> ApplyAsync(
        PronunciationResultReleasedV1 message, CancellationToken ct = default);
}

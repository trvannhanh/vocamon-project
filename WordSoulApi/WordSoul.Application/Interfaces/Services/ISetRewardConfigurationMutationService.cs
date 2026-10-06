using WordSoul.Application.DTOs.VocabularySet;

namespace WordSoul.Application.Interfaces.Services;

public interface ISetRewardConfigurationMutationService
{
    Task<SetRewardConfigurationSnapshotDto> GetAsync(int vocabularySetId, CancellationToken ct = default);
    Task<SetRewardConfigurationMutationResult> AddAsync(
        int vocabularySetId, int actorUserId, SetRewardPetDto request, CancellationToken ct = default);
    Task<SetRewardConfigurationMutationResult> UpdateAsync(
        int vocabularySetId, int petId, int actorUserId, SetRewardPetDto request,
        CancellationToken ct = default);
    Task<SetRewardConfigurationMutationResult> RemoveAsync(
        int vocabularySetId, int petId, int actorUserId,
        SetRewardPetMutationDto request, CancellationToken ct = default);
}

public enum SetRewardMutationStatus
{
    Success,
    NotFound,
    ValidationFailed,
    VersionConflict,
    IdempotencyConflict,
    Unavailable
}

public sealed record SetRewardConfigurationMutationResult(
    SetRewardMutationStatus Status,
    int ConfigVersion,
    bool Replayed = false,
    string? IssueCode = null);

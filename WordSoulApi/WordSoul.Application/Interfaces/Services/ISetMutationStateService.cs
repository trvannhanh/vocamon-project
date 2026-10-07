using WordSoul.Application.DTOs.VocabularySet;

namespace WordSoul.Application.Interfaces.Services;

public interface ISetMutationStateService
{
    Task<SetMutationStateDto> GetAsync(int setId, int actorUserId, bool isAdministrator,
        CancellationToken ct = default);
}

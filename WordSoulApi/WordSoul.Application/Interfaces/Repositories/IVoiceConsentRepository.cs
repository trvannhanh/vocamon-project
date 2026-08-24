using WordSoul.Domain.Entities;

namespace WordSoul.Application.Interfaces.Repositories;

public interface IVoiceConsentRepository
{
    Task<VoiceConsentRecord?> GetLatestAsync(int userId, string policyVersion, CancellationToken ct = default);
    Task AddAsync(VoiceConsentRecord record, CancellationToken ct = default);
}

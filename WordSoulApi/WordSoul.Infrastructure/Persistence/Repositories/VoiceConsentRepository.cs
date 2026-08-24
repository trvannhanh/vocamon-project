using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Domain.Entities;

namespace WordSoul.Infrastructure.Persistence.Repositories;

public sealed class VoiceConsentRepository(WordSoulDbContext context) : IVoiceConsentRepository
{
    public Task<VoiceConsentRecord?> GetLatestAsync(int userId, string policyVersion, CancellationToken ct = default) =>
        context.VoiceConsentRecords.AsNoTracking()
            .Where(x => x.UserId == userId && x.PolicyVersion == policyVersion)
            .OrderByDescending(x => x.Id).FirstOrDefaultAsync(ct);

    public Task AddAsync(VoiceConsentRecord record, CancellationToken ct = default) =>
        context.VoiceConsentRecords.AddAsync(record, ct).AsTask();
}

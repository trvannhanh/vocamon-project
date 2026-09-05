using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Common;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Enums;

namespace WordSoul.Infrastructure.Persistence;

public sealed class MatchExpirationService(
    WordSoulDbContext db,
    ITimeProvider timeProvider) : IMatchExpirationService
{
    private const int BatchSize = 500;

    public async Task<int> ExpireDueMatchesAsync(CancellationToken ct = default)
    {
        var nowUtc = timeProvider.UtcNow;
        var pausedCutoffUtc = nowUtc.AddMinutes(-5);
        var candidates = await db.BattleSessions
            .Where(session =>
                (session.Status == BattleStatus.MatchInit ||
                 session.Status == BattleStatus.InProgress ||
                 session.Status == BattleStatus.Paused) &&
                (session.ExpiresAtUtc <= nowUtc ||
                 (session.Status == BattleStatus.Paused && session.StateChangedAtUtc <= pausedCutoffUtc)))
            .OrderBy(session => session.ExpiresAtUtc)
            .Take(BatchSize)
            .ToListAsync(ct);

        var expiredCount = 0;
        foreach (var session in candidates)
        {
            if (session.ExpireIfDue(nowUtc)) expiredCount++;
        }

        if (expiredCount > 0) await db.SaveChangesAsync(ct);
        return expiredCount;
    }
}

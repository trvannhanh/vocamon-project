using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Common;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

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
            if (!session.ExpireIfDue(nowUtc)) continue;
            expiredCount++;
            if (session.Type == BattleType.GymBattle && session.GymLeaderId is int gymId)
            {
                var progress = await GetOrCreateProgressAsync(session.ChallengerUserId, gymId, ct);
                progress.TotalAttempts++;
                progress.RecordBattleOutcome(
                    BattleRetryPolicy.Decide(BattleRetryOutcomes.Expired, nowUtc));
            }
        }

        if (expiredCount > 0) await db.SaveChangesAsync(ct);
        return expiredCount;
    }

    public async Task<bool> CancelPveForSystemFaultAsync(
        int sessionId,
        CancellationToken ct = default)
    {
        var session = await db.BattleSessions.SingleOrDefaultAsync(item =>
            item.Id == sessionId && item.Type == BattleType.GymBattle, ct);
        if (session is null || MatchLifecycleStateMachine.IsTerminal(session.Status)) return false;

        var nowUtc = timeProvider.UtcNow;
        var decision = session.CancelForSystemFault(nowUtc);
        if (session.GymLeaderId is int gymId)
        {
            var progress = await GetOrCreateProgressAsync(session.ChallengerUserId, gymId, ct);
            progress.RecordBattleOutcome(decision);
        }

        await db.SaveChangesAsync(ct);
        return true;
    }

    private async Task<UserGymProgress> GetOrCreateProgressAsync(
        int userId,
        int gymId,
        CancellationToken ct)
    {
        var progress = await db.UserGymProgresses
            .SingleOrDefaultAsync(item => item.UserId == userId && item.GymLeaderId == gymId, ct);
        if (progress is not null) return progress;

        progress = new UserGymProgress
        {
            UserId = userId,
            GymLeaderId = gymId,
            Status = GymStatus.Unlocked
        };
        db.UserGymProgresses.Add(progress);
        return progress;
    }
}

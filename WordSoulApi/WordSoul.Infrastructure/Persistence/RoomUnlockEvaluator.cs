using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Common;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Infrastructure.Persistence;

public sealed class RoomUnlockEvaluator(
    WordSoulDbContext db,
    ITimeProvider timeProvider) : IRoomUnlockEvaluator
{
    public async Task<RoomUnlockEvaluation?> EvaluateAsync(
        int userId,
        int roomId,
        CancellationToken ct = default)
    {
        var evaluations = await EvaluateAllAsync(userId, ct);
        return evaluations.GetValueOrDefault(roomId);
    }

    public async Task<IReadOnlyDictionary<int, RoomUnlockEvaluation>> EvaluateAllAsync(
        int userId,
        CancellationToken ct = default)
    {
        var userExperience = await db.Users
            .AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => (int?)user.XP)
            .SingleOrDefaultAsync(ct)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        var rooms = await db.GymLeaders
            .AsNoTracking()
            .OrderBy(room => room.GymOrder)
            .ToListAsync(ct);
        var graph = RoomDependencyGraphPolicy.Analyze(rooms.Select(room =>
            new RoomDependencyNode(
                room.Id,
                room.GymOrder,
                room.IsActive,
                room.PrerequisiteGymLeaderId)));

        var masteredWords = await db.UserVocabularyProgresses
            .AsNoTracking()
            .CountAsync(progress =>
                progress.UserId == userId
                && progress.MemoryState == "Mastered", ct);

        var progressByRoom = await db.UserGymProgresses
            .AsNoTracking()
            .Where(progress => progress.UserId == userId)
            .ToDictionaryAsync(progress => progress.GymLeaderId, ct);

        var defeatedRoomIds = progressByRoom
            .Where(pair => pair.Value.Status == GymStatus.Defeated)
            .Select(pair => pair.Key)
            .ToHashSet();
        var evaluatedAtUtc = timeProvider.UtcNow;
        var playerLevel = RoomUnlockPolicy.CalculatePlayerLevel(userExperience);

        return rooms.ToDictionary(
            room => room.Id,
            room => RoomUnlockPolicy.Evaluate(
                new RoomUnlockCriteria(
                    room.Id,
                    room.RequiredLevel,
                    room.RequiredSrsMasteredWords,
                    room.PrerequisiteGymLeaderId,
                    graph.EffectivePrerequisiteByRoomId[room.Id],
                    room.IsActive,
                    room.UnlockCriteriaVersion),
                new RoomUnlockContext(
                    playerLevel,
                    masteredWords,
                    defeatedRoomIds,
                    progressByRoom.GetValueOrDefault(room.Id)?.Status == GymStatus.Defeated,
                    evaluatedAtUtc)));
    }
}

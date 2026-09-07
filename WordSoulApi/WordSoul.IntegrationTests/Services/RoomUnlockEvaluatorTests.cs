using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;
using WordSoul.Infrastructure.Persistence;
using WordSoul.IntegrationTests.Fakes;

namespace WordSoul.IntegrationTests.Services;

[Trait("Suite", "M08RoomUnlock")]
public sealed class RoomUnlockEvaluatorTests : IntegrationTestBase
{
    [Fact]
    public async Task CurrentSources_OverrideStalePersistedUnlockedState()
    {
        var user = new User { Email = "room-lock@example.test", XP = 200 };
        var first = Room(901, 1, 1, 0, null);
        var second = Room(902, 2, 5, 2, first.Id);
        _context.AddRange(user, first, second);
        await _context.SaveChangesAsync();
        _context.UserGymProgresses.Add(new UserGymProgress
        {
            UserId = user.Id,
            GymLeaderId = second.Id,
            Status = GymStatus.Unlocked
        });
        await _context.SaveChangesAsync();

        var now = new DateTime(2026, 9, 6, 9, 0, 0, DateTimeKind.Utc);
        var evaluator = new RoomUnlockEvaluator(_context, new FakeTimeProvider { UtcNow = now });
        var result = await evaluator.EvaluateAsync(user.Id, second.Id);

        Assert.NotNull(result);
        Assert.False(result.IsUnlocked);
        Assert.Equal(now, result.EvaluatedAtUtc);
        Assert.Contains(result.MissingPrerequisites, item => item.Code == "SRS_MASTERED_WORDS_REQUIRED");
        Assert.Contains(result.MissingPrerequisites, item => item.Code == "PREREQUISITE_ROOM_REQUIRED");
    }

    [Fact]
    public async Task MasteredWordsAndDefeatedPrerequisite_UnlockRoom()
    {
        var user = new User { Email = "room-open@example.test", XP = 900 };
        var first = Room(911, 1, 1, 0, null);
        var second = Room(912, 2, 10, 2, first.Id);
        _context.AddRange(user, first, second);
        await _context.SaveChangesAsync();
        _context.UserGymProgresses.Add(new UserGymProgress
        {
            UserId = user.Id,
            GymLeaderId = first.Id,
            Status = GymStatus.Defeated
        });
        for (var index = 0; index < 2; index++)
        {
            var vocabulary = new Vocabulary { Word = $"mastered-{index}" };
            _context.Vocabularies.Add(vocabulary);
            _context.UserVocabularyProgresses.Add(new UserVocabularyProgress
            {
                UserId = user.Id,
                Vocabulary = vocabulary,
                MemoryState = "Mastered"
            });
        }
        await _context.SaveChangesAsync();

        var evaluator = new RoomUnlockEvaluator(_context, new FakeTimeProvider());
        var result = await evaluator.EvaluateAsync(user.Id, second.Id);

        Assert.NotNull(result);
        Assert.True(result.IsUnlocked);
        Assert.Equal(10, result.CurrentLevel);
        Assert.Equal(2, result.CurrentSrsMasteredWords);
        Assert.Empty(result.MissingPrerequisites);
    }

    [Fact]
    public async Task InactivePrerequisite_IsBypassedToActiveAncestor()
    {
        var user = new User { Email = "room-bypass@example.test", XP = 900 };
        var root = Room(921, 1, 1, 0, null);
        var inactive = Room(922, 2, 1, 0, root.Id);
        inactive.IsActive = false;
        var child = Room(923, 3, 1, 0, inactive.Id);
        _context.AddRange(user, root, inactive, child);
        await _context.SaveChangesAsync();
        _context.UserGymProgresses.Add(new UserGymProgress
        {
            UserId = user.Id,
            GymLeaderId = root.Id,
            Status = GymStatus.Defeated
        });
        await _context.SaveChangesAsync();

        var evaluator = new RoomUnlockEvaluator(_context, new FakeTimeProvider());
        var result = await evaluator.EvaluateAsync(user.Id, child.Id);

        Assert.NotNull(result);
        Assert.True(result.IsUnlocked);
        Assert.Equal(inactive.Id, result.ConfiguredPrerequisiteRoomId);
        Assert.Equal(root.Id, result.EffectivePrerequisiteRoomId);
    }

    private static GymLeader Room(int id, int order, int level, int mastered, int? prerequisiteId) => new()
    {
        Id = id,
        GymOrder = order,
        Name = $"Room {order}",
        Title = "Test room",
        Description = "Room unlock integration test",
        BadgeName = $"Badge {order}",
        RequiredLevel = level,
        RequiredSrsMasteredWords = mastered,
        PrerequisiteGymLeaderId = prerequisiteId,
        UnlockCriteriaVersion = RoomUnlockPolicy.ContractVersion
    };
}

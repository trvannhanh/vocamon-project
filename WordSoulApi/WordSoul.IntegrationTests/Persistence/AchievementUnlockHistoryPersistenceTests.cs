using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.IntegrationTests.Fixtures;

namespace WordSoul.IntegrationTests.Persistence;

[Trait("Suite", "M07AchievementTierUnlock")]
[Trait("Suite", "M07CrossFunctional")]
public class AchievementUnlockHistoryPersistenceTests
{
    [Fact]
    public async Task UnlockHistory_PersistsSnapshot_AndRejectsDuplicateTierUnlock()
    {
        await using var db = TestDbContextFactory.Create();
        var user = new User
        {
            Username = "achievement_history_user",
            Email = "achievement-history@test.com",
            PasswordHash = "hash",
            Role = UserRole.User,
            IsActive = true
        };
        var achievement = new Achievement
        {
            Name = "Master words - silver",
            ConditionType = ConditionType.MasterWords,
            ConditionValue = 10,
            TierGroupCode = "MASTER_WORDS",
            TierOrder = 2
        };
        db.AddRange(user, achievement);
        await db.SaveChangesAsync();

        var state = new UserAchievement
        {
            UserId = user.Id,
            AchievementId = achievement.Id,
            ProgressValue = 10,
            IsCompleted = true,
            CompletedAt = new DateTime(2026, 9, 4, 8, 0, 0, DateTimeKind.Utc)
        };
        db.UserAchievements.Add(state);
        await db.SaveChangesAsync();

        db.AchievementUnlockRecords.Add(CreateRecord(state));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var stored = await db.AchievementUnlockRecords.AsNoTracking().SingleAsync();
        stored.ProgressValueAtUnlock.Should().Be(10);
        stored.UnlockedAtUtc.Should().Be(new DateTime(2026, 9, 4, 8, 0, 0, DateTimeKind.Utc));
        stored.PolicyVersion.Should().Be("M07-ACHIEVEMENT-TIER-UNLOCK-1.0");

        db.AchievementUnlockRecords.Add(CreateRecord(state));
        var duplicateSave = () => db.SaveChangesAsync();
        await duplicateSave.Should().ThrowAsync<DbUpdateException>();
    }

    private static AchievementUnlockRecord CreateRecord(UserAchievement state) => new()
    {
        UserAchievementId = state.Id,
        UserId = state.UserId,
        AchievementId = state.AchievementId,
        ProgressValueAtUnlock = 10,
        UnlockedAtUtc = new DateTime(2026, 9, 4, 8, 0, 0, DateTimeKind.Utc),
        PolicyVersion = "M07-ACHIEVEMENT-TIER-UNLOCK-1.0"
    };
}

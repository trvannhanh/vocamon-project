using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.IntegrationTests.Fixtures;

namespace WordSoul.IntegrationTests.Persistence;

[Trait("Suite", "M07AchievementList")]
[Trait("Suite", "M07CrossFunctional")]
public class RetiredAchievementPersistenceTests
{
    [Fact]
    public async Task RetiredDefinition_PreservesUserHistoryAndCannotBePhysicallyDeleted()
    {
        await using var db = TestDbContextFactory.Create();
        var user = new User { Email = "retired-achievement@test.invalid", Role = UserRole.User };
        var achievement = new Achievement
        {
            Name = "Historical milestone",
            RetiredAtUtc = new DateTime(2026, 9, 4, 0, 0, 0, DateTimeKind.Utc),
            RetirementReason = "ADMIN_RETIRED"
        };
        db.AddRange(user, achievement);
        await db.SaveChangesAsync();
        db.UserAchievements.Add(new UserAchievement
        {
            UserId = user.Id,
            AchievementId = achievement.Id,
            ProgressValue = 5,
            IsCompleted = true,
            CompletedAt = new DateTime(2026, 9, 3, 0, 0, 0, DateTimeKind.Utc)
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var stored = await db.UserAchievements.AsNoTracking()
            .Include(state => state.Achievement)
            .SingleAsync();
        stored.IsCompleted.Should().BeTrue();
        stored.Achievement!.RetirementReason.Should().Be("ADMIN_RETIRED");

        async Task DeleteAsync()
        {
            db.Achievements.Remove(stored.Achievement);
            await db.SaveChangesAsync();
        }

        var delete = DeleteAsync;
        await delete.Should().ThrowAsync<InvalidOperationException>();
    }
}

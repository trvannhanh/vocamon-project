using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.IntegrationTests.Fixtures;

namespace WordSoul.IntegrationTests.Persistence;

[Trait("Suite", "M07AchievementInitialization")]
[Trait("Suite", "M07CrossFunctional")]
public class AchievementInitializationPersistenceTests
{
    [Fact]
    public async Task InitializationRecord_IsUniquePerUserAndAchievement()
    {
        await using var db = TestDbContextFactory.Create();
        var user = new User
        {
            Username = "initialization_user",
            Email = "initialization@test.invalid",
            PasswordHash = "synthetic",
            Role = UserRole.User,
            IsActive = true
        };
        var achievement = new Achievement
        {
            Name = "Legacy achievement",
            ConditionType = ConditionType.MasterWords,
            ConditionValue = 10
        };
        db.AddRange(user, achievement);
        await db.SaveChangesAsync();

        db.AchievementInitializationRecords.Add(CreateRecord(user.Id, achievement.Id));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var stored = await db.AchievementInitializationRecords.AsNoTracking().SingleAsync();
        stored.Status.Should().Be(AchievementInitializationStatus.RetrospectiveIndeterminate);
        stored.VerifiedProgress.Should().BeNull();
        stored.SourceVersion.Should().BeNull();
        stored.ReasonCode.Should().Be("SOURCE_UNAVAILABLE");

        db.AchievementInitializationRecords.Add(CreateRecord(user.Id, achievement.Id));
        var duplicateSave = () => db.SaveChangesAsync();
        await duplicateSave.Should().ThrowAsync<DbUpdateException>();
    }

    private static AchievementInitializationRecord CreateRecord(int userId, int achievementId) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        AchievementId = achievementId,
        Status = AchievementInitializationStatus.RetrospectiveIndeterminate,
        VerifiedProgress = null,
        ReasonCode = "SOURCE_UNAVAILABLE",
        WindowStartedAtUtc = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        WindowEndedAtUtc = new DateTime(2026, 9, 4, 10, 0, 0, DateTimeKind.Utc),
        InitializedAtUtc = new DateTime(2026, 9, 4, 10, 0, 0, DateTimeKind.Utc),
        PolicyVersion = AchievementService.InitializationPolicyVersion
    };
}

using System.Data;
using FluentAssertions;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Moq;
using WordSoul.Application.Common;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M07CrossFunctional")]
public class AchievementInitializationServiceTests
{
    private static readonly DateTime Now = new(2026, 9, 4, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ExistingUserWithUnavailableHistory_IsRecordedAsIndeterminate_AndRetryDoesNotDuplicate()
    {
        var fixture = CreateFixture(new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        await fixture.Service.InitializeUserAchievementsAsync(7);
        await fixture.Service.InitializeUserAchievementsAsync(7);

        fixture.CreatedStates.Should().ContainSingle();
        fixture.Records.Should().ContainSingle();
        fixture.Records[0].Status.Should().Be(AchievementInitializationStatus.RetrospectiveIndeterminate);
        fixture.Records[0].VerifiedProgress.Should().BeNull();
        fixture.Records[0].SourceVersion.Should().BeNull();
        fixture.Records[0].ReasonCode.Should().Be("SOURCE_UNAVAILABLE");
    }

    [Fact]
    public async Task NewUser_GetsDeterminateZeroBaseline()
    {
        var fixture = CreateFixture(new DateTime(2026, 9, 4, 9, 0, 0, DateTimeKind.Utc));

        await fixture.Service.InitializeUserAchievementsAsync(7);

        fixture.Records.Should().ContainSingle();
        fixture.Records[0].Status.Should().Be(AchievementInitializationStatus.NewUserBaseline);
        fixture.Records[0].VerifiedProgress.Should().Be(0);
        fixture.Records[0].ReasonCode.Should().Be("NEW_USER_BASELINE");
    }

    [Fact]
    public async Task Batch_PagesThroughEveryLearnerWithoutOmission()
    {
        var uow = new Mock<IUnitOfWork>();
        var users = new Mock<IUserRepository>();
        var achievements = new Mock<IAchievementRepository>();
        var states = new Mock<IUserAchievementRepository>();
        var learners = Enumerable.Range(1, 201)
            .Select(id => new User
            {
                Id = id,
                Email = $"learner-{id}@test.invalid",
                CreatedAt = Now
            })
            .ToList();

        uow.SetupGet(x => x.User).Returns(users.Object);
        uow.SetupGet(x => x.Achievement).Returns(achievements.Object);
        uow.SetupGet(x => x.UserAchievement).Returns(states.Object);
        uow.SetupGet(x => x.HasActiveTransaction).Returns(false);
        uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        users.Setup(x => x.GetAllUsersAsync(
                null, null, UserRole.User, null, null,
                It.IsAny<int>(), 200, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string? _, string? _, UserRole? _, bool? _, bool? _, int page, int size, CancellationToken _) =>
                learners.Skip((page - 1) * size).Take(size).ToList());
        users.Setup(x => x.GetUserByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => learners.Single(user => user.Id == id));
        achievements.Setup(x => x.GetAchievementsAsync(null, 1, int.MaxValue, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        states.Setup(x => x.GetUserAchievementByUserAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var tx = new Mock<IDbContextTransaction>();
        tx.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        tx.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        tx.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);
        uow.Setup(x => x.BeginTransactionAsync(IsolationLevel.Serializable, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tx.Object);
        var time = new Mock<ITimeProvider>();
        time.SetupGet(x => x.UtcNow).Returns(Now);
        var service = new AchievementService(
            uow.Object,
            new Mock<ILogger<AchievementService>>().Object,
            time.Object);

        var initialized = await service.InitializeAllUsersAchievementsAsync();

        initialized.Should().Be(201);
        users.Verify(x => x.GetUserByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Exactly(201));
        users.Verify(x => x.GetAllUsersAsync(
            null, null, UserRole.User, null, null, 1, 200, It.IsAny<CancellationToken>()), Times.Once);
        users.Verify(x => x.GetAllUsersAsync(
            null, null, UserRole.User, null, null, 2, 200, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static Fixture CreateFixture(DateTime userCreatedAt)
    {
        var uow = new Mock<IUnitOfWork>();
        var users = new Mock<IUserRepository>();
        var achievements = new Mock<IAchievementRepository>();
        var states = new Mock<IUserAchievementRepository>();
        var createdStates = new List<UserAchievement>();
        var records = new List<AchievementInitializationRecord>();
        var definition = new Achievement
        {
            Id = 11,
            Name = "Vocabulary explorer",
            ConditionType = ConditionType.MasterWords,
            ConditionValue = 10,
            EffectiveFromUtc = new DateTime(2026, 9, 4, 8, 0, 0, DateTimeKind.Utc),
            DefinitionVersion = "1.0"
        };

        uow.SetupGet(x => x.User).Returns(users.Object);
        uow.SetupGet(x => x.Achievement).Returns(achievements.Object);
        uow.SetupGet(x => x.UserAchievement).Returns(states.Object);
        uow.SetupGet(x => x.HasActiveTransaction).Returns(false);
        uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var tx = new Mock<IDbContextTransaction>();
        tx.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        tx.Setup(x => x.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        tx.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);
        uow.Setup(x => x.BeginTransactionAsync(IsolationLevel.Serializable, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tx.Object);
        users.Setup(x => x.GetUserByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = 7, Email = "synthetic@test.invalid", CreatedAt = userCreatedAt });
        achievements.Setup(x => x.GetAchievementsAsync(null, 1, int.MaxValue, It.IsAny<CancellationToken>()))
            .ReturnsAsync([definition]);
        states.Setup(x => x.GetUserAchievementByUserAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => createdStates.ToList());
        states.Setup(x => x.GetInitializationRecordAsync(7, 11, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => records.SingleOrDefault());
        states.Setup(x => x.CreateUserAchievementAsync(It.IsAny<UserAchievement>(), It.IsAny<CancellationToken>()))
            .Callback<UserAchievement, CancellationToken>((state, _) => createdStates.Add(state))
            .Returns(Task.CompletedTask);
        states.Setup(x => x.CreateInitializationRecordAsync(
                It.IsAny<AchievementInitializationRecord>(), It.IsAny<CancellationToken>()))
            .Callback<AchievementInitializationRecord, CancellationToken>((record, _) => records.Add(record))
            .Returns(Task.CompletedTask);
        var time = new Mock<ITimeProvider>();
        time.SetupGet(x => x.UtcNow).Returns(Now);

        return new Fixture(
            new AchievementService(uow.Object, new Mock<ILogger<AchievementService>>().Object, time.Object),
            createdStates,
            records);
    }

    private sealed record Fixture(
        AchievementService Service,
        List<UserAchievement> CreatedStates,
        List<AchievementInitializationRecord> Records);
}

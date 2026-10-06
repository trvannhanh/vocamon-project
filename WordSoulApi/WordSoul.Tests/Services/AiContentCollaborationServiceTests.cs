using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using StackExchange.Redis;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Services;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M02CrossFunctional")]
public sealed class AiContentCollaborationServiceTests
{
    [Fact]
    public void CollaborationPolicy_UsesFifteenMinuteSoftLease()
    {
        AiContentCollaborationPolicy.LeaseMinutes.Should().Be(15);
        AiContentCollaborationPolicy.Version.Should().Be("M02-AI-CONTENT-COLLABORATION-1.0");
    }

    [Fact]
    public async Task Get_WhenRedisIsUnavailable_DegradesToSqlCasEditing()
    {
        await using var db = CreateContext();
        var recordId = await SeedAsync(db, UserRole.Admin);
        var redis = RedisThatThrowsOnRead();
        var service = new AiContentCollaborationService(
            redis.Object, db, NullLogger<AiContentCollaborationService>.Instance);

        var result = await service.GetAsync(recordId, 7);

        result.CollaborationAvailable.Should().BeFalse();
        result.CanEdit.Should().BeTrue();
        result.LeaseToken.Should().BeNull();
        result.WarningCode.Should().Be(AiContentCollaborationPolicy.RedisUnavailableWarning);
    }

    [Fact]
    public async Task EnsureMutationAllowed_WhenRedisIsUnavailable_AllowsSqlCasFallback()
    {
        await using var db = CreateContext();
        var redis = RedisThatThrowsOnRead();
        var service = new AiContentCollaborationService(
            redis.Object, db, NullLogger<AiContentCollaborationService>.Instance);

        var action = () => service.EnsureMutationAllowedAsync(Guid.NewGuid(), 7, null);

        await action.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Get_SameActorWithoutMatchingToken_DoesNotExposeOrOwnAnotherTabLease()
    {
        await using var db = CreateContext();
        var recordId = await SeedAsync(db, UserRole.Admin);
        var token = new string('A', 64);
        var database = new Mock<IDatabase>();
        database.Setup(item => item.HashGetAllAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(LeaseEntries(token));
        var redis = new Mock<IConnectionMultiplexer>();
        redis.Setup(item => item.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(database.Object);
        var service = new AiContentCollaborationService(
            redis.Object, db, NullLogger<AiContentCollaborationService>.Instance);

        var otherTab = await service.GetAsync(recordId, 7);
        var owningTab = await service.GetAsync(recordId, 7, token);

        otherTab.IsLeaseOwner.Should().BeFalse();
        otherTab.CanEdit.Should().BeFalse();
        otherTab.LeaseToken.Should().BeNull();
        owningTab.IsLeaseOwner.Should().BeTrue();
        owningTab.LeaseToken.Should().Be(token);
    }

    [Fact]
    public async Task Acquire_NewLease_UsesAtomicScriptWithFifteenMinuteTtl()
    {
        await using var db = CreateContext();
        var recordId = await SeedAsync(db, UserRole.Admin);
        var database = new Mock<IDatabase>();
        database.Setup(item => item.HashGetAllAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync([]);
        database.Setup(item => item.ScriptEvaluateAsync(
                It.IsAny<string>(), It.IsAny<RedisKey[]>(), It.IsAny<RedisValue[]>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(RedisResult.Create((RedisKey)"1"));
        var redis = new Mock<IConnectionMultiplexer>();
        redis.Setup(item => item.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(database.Object);
        var service = new AiContentCollaborationService(
            redis.Object, db, NullLogger<AiContentCollaborationService>.Instance);

        var result = await service.AcquireAsync(recordId, 7);

        result.IsLeaseOwner.Should().BeTrue();
        result.LeaseToken.Should().HaveLength(64);
        result.ExpiresAtUtc.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(15), TimeSpan.FromSeconds(2));
        database.Verify(item => item.ScriptEvaluateAsync(
            It.IsAny<string>(),
            It.Is<RedisKey[]>(keys => keys.Length == 1 && keys[0].ToString().Contains(recordId.ToString("N"))),
            It.Is<RedisValue[]>(values => values.Length == 6 && (long)values[5] == 900_000L),
            CommandFlags.None), Times.Once);
    }

    [Fact]
    public async Task Release_WithWrongToken_DoesNotDeleteAnotherSessionLease()
    {
        await using var db = CreateContext();
        var recordId = await SeedAsync(db, UserRole.Admin);
        var storedToken = new string('A', 64);
        var database = new Mock<IDatabase>();
        database.Setup(item => item.ScriptEvaluateAsync(
                It.IsAny<string>(), It.IsAny<RedisKey[]>(), It.IsAny<RedisValue[]>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(RedisResult.Create((RedisKey)"0"));
        database.Setup(item => item.HashGetAllAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(LeaseEntries(storedToken));
        var redis = new Mock<IConnectionMultiplexer>();
        redis.Setup(item => item.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(database.Object);
        var service = new AiContentCollaborationService(
            redis.Object, db, NullLogger<AiContentCollaborationService>.Instance);

        var result = await service.ReleaseAsync(recordId, 7, new string('B', 64));

        result.IsLeaseOwner.Should().BeFalse();
        result.CanEdit.Should().BeFalse();
        result.EditorUserId.Should().Be(7);
    }

    [Fact]
    public async Task Heartbeat_WithOwnerToken_RenewsFifteenMinuteTtl()
    {
        await using var db = CreateContext();
        var recordId = await SeedAsync(db, UserRole.Admin);
        var token = new string('A', 64);
        var database = new Mock<IDatabase>();
        database.Setup(item => item.ScriptEvaluateAsync(
                It.IsAny<string>(), It.IsAny<RedisKey[]>(), It.IsAny<RedisValue[]>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(RedisResult.Create((RedisKey)"1"));
        database.Setup(item => item.HashGetAllAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(LeaseEntries(token));
        var redis = new Mock<IConnectionMultiplexer>();
        redis.Setup(item => item.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(database.Object);
        var service = new AiContentCollaborationService(
            redis.Object, db, NullLogger<AiContentCollaborationService>.Instance);

        var result = await service.HeartbeatAsync(recordId, 7, token);

        result.IsLeaseOwner.Should().BeTrue();
        database.Verify(item => item.ScriptEvaluateAsync(
            It.IsAny<string>(), It.IsAny<RedisKey[]>(),
            It.Is<RedisValue[]>(values => values.Length == 4 && (long)values[3] == 900_000L),
            CommandFlags.None), Times.Once);
    }

    [Fact]
    public async Task Release_WithOwnerToken_ReturnsAvailableRecord()
    {
        await using var db = CreateContext();
        var recordId = await SeedAsync(db, UserRole.Admin);
        var token = new string('A', 64);
        var database = new Mock<IDatabase>();
        database.Setup(item => item.ScriptEvaluateAsync(
                It.IsAny<string>(), It.IsAny<RedisKey[]>(), It.IsAny<RedisValue[]>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(RedisResult.Create((RedisKey)"1"));
        database.Setup(item => item.HashGetAllAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync([]);
        var redis = new Mock<IConnectionMultiplexer>();
        redis.Setup(item => item.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(database.Object);
        var service = new AiContentCollaborationService(
            redis.Object, db, NullLogger<AiContentCollaborationService>.Instance);

        var result = await service.ReleaseAsync(recordId, 7, token);

        result.CollaborationAvailable.Should().BeTrue();
        result.CanEdit.Should().BeTrue();
        result.IsLeaseOwner.Should().BeFalse();
    }

    [Fact]
    public async Task ForceRelease_BySuperAdmin_PersistsAuditEvenWhenRedisIsUnavailable()
    {
        await using var db = CreateContext();
        var recordId = await SeedAsync(db, UserRole.SuperAdmin);
        var database = new Mock<IDatabase>();
        database.Setup(item => item.KeyDeleteAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ThrowsAsync(new RedisServerException("offline"));
        var redis = new Mock<IConnectionMultiplexer>();
        redis.Setup(item => item.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(database.Object);
        var service = new AiContentCollaborationService(
            redis.Object, db, NullLogger<AiContentCollaborationService>.Instance);

        var result = await service.ForceReleaseAsync(recordId, 7, "Editor device is unavailable");

        result.CanEdit.Should().BeTrue();
        result.CollaborationAvailable.Should().BeFalse();
        result.WarningCode.Should().Be(AiContentCollaborationPolicy.RedisUnavailableWarning);
        db.AiContentGovernanceAuditLogs.Should().ContainSingle(log =>
            log.AiVocabularyContentRecordId == recordId &&
            log.ActorUserId == 7 &&
            log.Action == "LEASE_FORCE_RELEASE_FAILED" &&
            log.PolicyVersion == AiContentCollaborationPolicy.Version &&
            log.Details != null && log.Details.Contains("Editor device is unavailable"));
        db.AiContentGovernanceAuditLogs.Single(log => log.Action == "LEASE_FORCE_RELEASE_FAILED")
            .AffectedRecords.Should().Be(0);
    }

    [Fact]
    public async Task ForceRelease_AfterRedisConfirmation_PersistsTruthfulAuditWithReason()
    {
        await using var db = CreateContext();
        var recordId = await SeedAsync(db, UserRole.SuperAdmin);
        var database = new Mock<IDatabase>();
        database.Setup(item => item.HashGetAllAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(LeaseEntries(new string('A', 64)));
        database.Setup(item => item.KeyDeleteAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(true);
        var redis = new Mock<IConnectionMultiplexer>();
        redis.Setup(item => item.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(database.Object);
        var service = new AiContentCollaborationService(
            redis.Object, db, NullLogger<AiContentCollaborationService>.Instance);

        var result = await service.ForceReleaseAsync(recordId, 7, "Editor confirmed device loss");

        result.CollaborationAvailable.Should().BeTrue();
        db.AiContentGovernanceAuditLogs.Should().ContainSingle(log =>
            log.Action == "LEASE_FORCE_RELEASED" &&
            log.Details != null &&
            log.Details.Contains("Editor confirmed device loss") &&
            log.Details.Contains("Editor"));
    }

    private static Mock<IConnectionMultiplexer> RedisThatThrowsOnRead()
    {
        var database = new Mock<IDatabase>();
        database.Setup(item => item.HashGetAllAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ThrowsAsync(new RedisServerException("offline"));
        var redis = new Mock<IConnectionMultiplexer>();
        redis.Setup(item => item.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(database.Object);
        return redis;
    }

    private static HashEntry[] LeaseEntries(string token) =>
    [
        new("token", token),
        new("actor", "7"),
        new("display", "Editor"),
        new("issued", DateTime.UtcNow.ToString("O")),
        new("expires", DateTime.UtcNow.AddMinutes(15).ToString("O"))
    ];

    private static async Task<Guid> SeedAsync(WordSoulDbContext db, UserRole role)
    {
        var record = new AiVocabularyContentRecord { RequestedByUserId = 1 };
        db.Users.Add(new User { Id = 7, Email = "editor@test.local", Username = "Editor", Role = role });
        db.AiVocabularyContentRecords.Add(record);
        await db.SaveChangesAsync();
        return record.Id;
    }

    private static WordSoulDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase($"ai-collaboration-{Guid.NewGuid():N}")
            .Options;
        return new WordSoulDbContext(options);
    }
}

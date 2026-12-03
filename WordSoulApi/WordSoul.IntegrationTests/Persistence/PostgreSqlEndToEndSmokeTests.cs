using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.User;
using WordSoul.Application.Services.SRS;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Persistence.Repositories;
using Xunit;

namespace WordSoul.IntegrationTests.Persistence;

[Trait("Category", "PostgreSql")]
public class PostgreSqlEndToEndSmokeTests
{
    private static readonly string PgConnectionString = Environment.GetEnvironmentVariable("POSTGRESQL_CONNECTION_STRING")
        ?? "Host=localhost;Port=5433;Database=wordsoul_dev;Username=wordsoul;Password=wordsoul_dev_pw";

    private static WordSoulDbContext CreateContext()
    {
        var builder = new DbContextOptionsBuilder<WordSoulDbContext>();
        builder.UseNpgsql(PgConnectionString, b => b.MigrationsAssembly("WordSoul.Infrastructure.PostgreSql"));
        return new WordSoulDbContext(builder.Options);
    }

    [Fact]
    public async Task EndToEnd_SmokeTest_PostgreSql_AllScenariosPass()
    {
        var uniqueSuffix = Guid.NewGuid().ToString("N")[..8];
        var canonicalUsername = $"User_{uniqueSuffix}";
        var canonicalEmail = $"Learner_{uniqueSuffix}@Domain.COM";
        var lowerUsername = canonicalUsername.ToLowerInvariant();
        var lowerEmail = canonicalEmail.ToLowerInvariant();

        await using var ctx = CreateContext();

        // -------------------------------------------------------------
        // 1. User Registration & Case-Insensitive citext Lookup
        // -------------------------------------------------------------
        var authRepo = new AuthRepository(ctx);

        var newUser = new User
        {
            Username = canonicalUsername,
            Email = canonicalEmail,
            PasswordHash = "hashed_pw_smoke_test_123"
        };
        var registered = await authRepo.RegisterUserAsync(newUser);
        await ctx.SaveChangesAsync();

        registered.Id.Should().BeGreaterThan(0);
        registered.Email.Should().Be(canonicalEmail);

        // Case-insensitive lookup via citext for Username & Email
        var userByLowerUsername = await authRepo.LoginUserAsync(lowerUsername);
        userByLowerUsername.Should().NotBeNull();
        userByLowerUsername!.Id.Should().Be(registered.Id);

        var userByLowerEmail = await authRepo.GetUserByEmailAsync(lowerEmail);
        userByLowerEmail.Should().NotBeNull();
        userByLowerEmail!.Id.Should().Be(registered.Id);

        // -------------------------------------------------------------
        // 2. Duplicate Detection (Case-Insensitive citext)
        // -------------------------------------------------------------
        var emailExists = await authRepo.EmailExistsAsync(lowerEmail);
        emailExists.Should().BeTrue("citext must detect existing email regardless of casing");

        var userExists = await authRepo.UserExistsAsync(lowerUsername);
        userExists.Should().BeTrue("citext must detect existing username regardless of casing");

        // -------------------------------------------------------------
        // 3. Vocabulary Lookup (Case-Insensitive citext on Word)
        // -------------------------------------------------------------
        var wordText = $"SmokeVocab_{uniqueSuffix}";
        var vocab = new Vocabulary
        {
            Word = wordText,
            Meaning = "A smoke test vocabulary item",
            PartOfSpeech = PartOfSpeech.Noun
        };
        ctx.Vocabularies.Add(vocab);
        await ctx.SaveChangesAsync();

        var searchedVocab = await ctx.Vocabularies.FirstOrDefaultAsync(v => v.Word == wordText.ToLowerInvariant());
        searchedVocab.Should().NotBeNull();
        searchedVocab!.Id.Should().Be(vocab.Id);

        var retrievedById = await ctx.Vocabularies.FindAsync(vocab.Id);
        retrievedById.Should().NotBeNull();
        retrievedById!.Meaning.Should().Be(vocab.Meaning);

        // -------------------------------------------------------------
        // 4. SRS Learning Session & Review Progress Update
        // -------------------------------------------------------------
        var srsAlgorithm = new SRSAlgorithm();
        var progress = new UserVocabularyProgress
        {
            UserId = registered.Id,
            VocabularyId = vocab.Id,
            MemoryState = "Learning",
            NextReviewTime = DateTime.UtcNow,
            EasinessFactor = 2.5,
            Interval = 1,
            Repetition = 1,
            LastUpdated = DateTime.UtcNow
        };
        ctx.UserVocabularyProgresses.Add(progress);
        await ctx.SaveChangesAsync();

        // Calculate next review parameters using SM-2
        var srsResult = srsAlgorithm.CalculateNext(
            grade: 5,
            currentEF: progress.EasinessFactor,
            currentInterval: progress.Interval,
            currentRepetition: progress.Repetition,
            referenceTime: DateTime.UtcNow);

        progress.Interval = srsResult.NewInterval;
        progress.EasinessFactor = srsResult.NewEaseFactor;
        progress.Repetition = srsResult.NewRepetition;
        progress.NextReviewTime = srsResult.NextReviewDate;
        progress.LastUpdated = DateTime.UtcNow;
        await ctx.SaveChangesAsync();

        var reloadedProgress = await ctx.UserVocabularyProgresses
            .FirstAsync(p => p.UserId == registered.Id && p.VocabularyId == vocab.Id);
        reloadedProgress.Interval.Should().BeGreaterThan(1);
        reloadedProgress.NextReviewTime.Should().BeAfter(DateTime.UtcNow);

        // -------------------------------------------------------------
        // 5. Item & Pet Acquisition (xmin Concurrency Token Verified)
        // -------------------------------------------------------------
        var pet = new Pet
        {
            Name = $"Pet_{uniqueSuffix}",
            Type = PetType.Ember,
            Rarity = PetRarity.Rare,
            Description = "Smoke test pet"
        };
        var item = new Item
        {
            Name = $"Item_{uniqueSuffix}",
            Type = ItemType.Booster,
            CreatedDate = DateTime.UtcNow
        };
        ctx.AddRange(pet, item);
        await ctx.SaveChangesAsync();

        var ownedPet = new UserOwnedPet
        {
            UserId = registered.Id,
            PetId = pet.Id,
            Level = 1,
            AcquiredAt = DateTime.UtcNow,
            RowVersion = []
        };
        var userItem = new UserItem
        {
            UserId = registered.Id,
            ItemId = item.Id,
            Quantity = 5,
            RowVersion = []
        };
        ctx.AddRange(ownedPet, userItem);
        await ctx.SaveChangesAsync();

        ownedPet.Id.Should().BeGreaterThan(0);
        userItem.Id.Should().BeGreaterThan(0);

        // -------------------------------------------------------------
        // 6. Battle Match Creation & Formation Snapshot
        // -------------------------------------------------------------
        var battleSession = new BattleSession
        {
            ChallengerUserId = registered.Id,
            Type = BattleType.GymBattle
        };
        var nowUtc = DateTime.UtcNow;
        var units = Enumerable.Range(0, 6).Select(index => new BattleFormationSnapshotUnit(
            index / 3 + 1, index % 3, index < 3 ? "USER_OWNED" : "GYM_CATALOG",
            index + 1, index + 1, index < 3 ? 1 : null,
            index < 3 ? "AVAILABLE" : "CATALOG_ACTIVE", null,
            1, 0, "COMMON", PetType.Hearth, null, $"Pet {index}", null, 1,
            100, 100, 10, "M06-PET-CONTEXT-SNAPSHOT-1.0", "M06-PET-COMBAT-STATS-1.0",
            index < 3 ? "M08-ASSET-VERIFICATION-CONTRACT-1.1" : null,
            index < 3 ? nowUtc : null, index < 3 ? nowUtc.AddSeconds(30) : null,
            "PET-EFFECTS-1.0.0", "M06-PET-EFFECT-COMBINATION-1.0",
            "M08-PET-EFFECT-BOUNDARY-1.0", "[]", false)).ToArray();

        battleSession.PinFormationSnapshot(new BattleFormationSnapshot(
            BattleFormationSnapshot.CurrentVersion,
            nowUtc,
            BattleType.GymBattle,
            units));
        battleSession.PinQuestionSetContract(
            "M08-BATTLE-QUESTION-SET-1.0",
            new string('a', 64),
            "M03-TEXT-ANSWER-NORMALIZATION-1.0");
        battleSession.InitializeLifecycle(nowUtc, BattleStatus.InProgress);

        ctx.BattleSessions.Add(battleSession);
        await ctx.SaveChangesAsync();
        battleSession.Id.Should().BeGreaterThan(0);

        // -------------------------------------------------------------
        // 7. ADR-004 Trigger Rejection on Snapshot Tampering
        // -------------------------------------------------------------
        var tamperAction = async () =>
        {
            await using var tamperCtx = CreateContext();
            await tamperCtx.Database.ExecuteSqlRawAsync(
                "UPDATE \"BattleSessions\" SET \"FormationSnapshotJson\" = '{{\"tampered\": true}}' WHERE \"Id\" = {0};",
                battleSession.Id);
        };

        var ex = await tamperAction.Should().ThrowAsync<Npgsql.PostgresException>(
            "ADR-004 trigger must reject any modification of formation snapshot when battle is not INIT");
        ex.Which.MessageText.Should().Contain("immutable after MATCH_INIT");
    }
}

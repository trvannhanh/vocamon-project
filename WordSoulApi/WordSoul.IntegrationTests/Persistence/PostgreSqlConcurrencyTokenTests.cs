using System;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using Xunit;

namespace WordSoul.IntegrationTests.Persistence;

[Trait("Category", "PostgreSql")]
public class PostgreSqlConcurrencyTokenTests
{
    private static readonly string PgConnectionString = Environment.GetEnvironmentVariable("POSTGRESQL_CONNECTION_STRING")
        ?? "Host=localhost;Port=5433;Database=wordsoul_dev;Username=wordsoul;Password=wordsoul_dev_pw";

    private static WordSoulDbContext CreateContext()
    {
        var optionsBuilder = new DbContextOptionsBuilder<WordSoulDbContext>();
        optionsBuilder.UseNpgsql(PgConnectionString, b => b.MigrationsAssembly("WordSoul.Infrastructure.PostgreSql"));
        return new WordSoulDbContext(optionsBuilder.Options);
    }

    [Fact]
    public async Task Vocabulary_InsertNewAndConcurrentUpdate_ThrowsConcurrencyException()
    {
        await using var initCtx = CreateContext();
        var vocab = new Vocabulary
        {
            Word = $"c_voc_{Guid.NewGuid():N}"[..20],
            Meaning = "Concurrency test meaning",
            PartOfSpeech = PartOfSpeech.Noun
        };
        initCtx.Vocabularies.Add(vocab);
        await initCtx.SaveChangesAsync();
        vocab.Id.Should().BeGreaterThan(0);

        // Concurrent update
        await using var ctx1 = CreateContext();
        await using var ctx2 = CreateContext();

        var v1 = await ctx1.Vocabularies.FirstAsync(v => v.Id == vocab.Id);
        var v2 = await ctx2.Vocabularies.FirstAsync(v => v.Id == vocab.Id);

        v1.Meaning = "Updated by ctx1";
        await ctx1.SaveChangesAsync();

        v2.Meaning = "Updated by ctx2";
        var act = async () => await ctx2.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    [Fact]
    public async Task UserOwnedPet_InsertNewAndConcurrentUpdate_ThrowsConcurrencyException()
    {
        await using var initCtx = CreateContext();
        var user = new User
        {
            Username = $"uop_u_{Guid.NewGuid():N}"[..20],
            Email = $"uop_{Guid.NewGuid():N}@test.com",
            PasswordHash = "hash"
        };
        initCtx.Users.Add(user);
        await initCtx.SaveChangesAsync();

        var uop = new UserOwnedPet
        {
            UserId = user.Id,
            PetId = 1,
            Level = 1,
            Experience = 0,
            IsActive = false
        };
        initCtx.UserOwnedPets.Add(uop);
        await initCtx.SaveChangesAsync();
        uop.Id.Should().BeGreaterThan(0);

        await using var ctx1 = CreateContext();
        await using var ctx2 = CreateContext();

        var p1 = await ctx1.UserOwnedPets.FirstAsync(p => p.Id == uop.Id);
        var p2 = await ctx2.UserOwnedPets.FirstAsync(p => p.Id == uop.Id);

        p1.Level = 2;
        await ctx1.SaveChangesAsync();

        p2.Level = 3;
        var act = async () => await ctx2.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    [Fact]
    public async Task UserItem_InsertNewAndConcurrentUpdate_ThrowsConcurrencyException()
    {
        await using var initCtx = CreateContext();
        var user = new User
        {
            Username = $"ui_u_{Guid.NewGuid():N}"[..20],
            Email = $"ui_{Guid.NewGuid():N}@test.com",
            PasswordHash = "hash"
        };
        initCtx.Users.Add(user);
        await initCtx.SaveChangesAsync();

        var item = await initCtx.Items.FirstAsync();
        var userItem = new UserItem
        {
            UserId = user.Id,
            ItemId = item.Id,
            Quantity = 5
        };
        initCtx.UserItems.Add(userItem);
        await initCtx.SaveChangesAsync();
        userItem.Id.Should().BeGreaterThan(0);

        await using var ctx1 = CreateContext();
        await using var ctx2 = CreateContext();

        var ui1 = await ctx1.UserItems.FirstAsync(u => u.Id == userItem.Id);
        var ui2 = await ctx2.UserItems.FirstAsync(u => u.Id == userItem.Id);

        ui1.Quantity = 10;
        await ctx1.SaveChangesAsync();

        ui2.Quantity = 15;
        var act = async () => await ctx2.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    [Fact]
    public async Task SetRewardConfiguration_ConcurrentUpdate_ThrowsConcurrencyException()
    {
        await using var ctx1 = CreateContext();
        await using var ctx2 = CreateContext();

        var c1 = await ctx1.SetRewardConfigurations.FirstAsync();
        var c2 = await ctx2.SetRewardConfigurations.FirstAsync(c => c.VocabularySetId == c1.VocabularySetId);

        c1.UpdatedAtUtc = DateTime.UtcNow;
        await ctx1.SaveChangesAsync();

        c2.UpdatedAtUtc = DateTime.UtcNow.AddMinutes(1);
        var act = async () => await ctx2.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    [Fact]
    public async Task PetCollectionState_InsertNewAndConcurrentUpdate_ThrowsConcurrencyException()
    {
        await using var initCtx = CreateContext();
        var user = new User
        {
            Username = $"pcs_u_{Guid.NewGuid():N}"[..20],
            Email = $"pcs_{Guid.NewGuid():N}@test.com",
            PasswordHash = "hash"
        };
        initCtx.Users.Add(user);
        await initCtx.SaveChangesAsync();

        var pcs = new PetCollectionState
        {
            UserId = user.Id,
            Revision = 1,
            UpdatedAtUtc = DateTime.UtcNow
        };
        initCtx.PetCollectionStates.Add(pcs);
        await initCtx.SaveChangesAsync();

        await using var ctx1 = CreateContext();
        await using var ctx2 = CreateContext();

        var s1 = await ctx1.PetCollectionStates.FirstAsync(s => s.UserId == user.Id);
        var s2 = await ctx2.PetCollectionStates.FirstAsync(s => s.UserId == user.Id);

        s1.Revision = 2;
        await ctx1.SaveChangesAsync();

        s2.Revision = 3;
        var act = async () => await ctx2.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    [Fact]
    public async Task PetEffectCatalogRelease_InsertNewAndConcurrentUpdate_ThrowsConcurrencyException()
    {
        await using var initCtx = CreateContext();
        var release = new PetEffectCatalogRelease
        {
            Version = $"VER-{Guid.NewGuid():N}"[..20],
            CreatedAtUtc = DateTime.UtcNow,
            EffectiveFromUtc = DateTime.UtcNow.AddDays(1)
        };
        initCtx.PetEffectCatalogReleases.Add(release);
        await initCtx.SaveChangesAsync();
        release.Id.Should().BeGreaterThan(0);

        await using var ctx1 = CreateContext();
        await using var ctx2 = CreateContext();

        var r1 = await ctx1.PetEffectCatalogReleases.FirstAsync(r => r.Id == release.Id);
        var r2 = await ctx2.PetEffectCatalogReleases.FirstAsync(r => r.Id == release.Id);

        r1.EmergencyDisableReason = "Reason 1";
        await ctx1.SaveChangesAsync();

        r2.EmergencyDisableReason = "Reason 2";
        var act = async () => await ctx2.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    [Fact]
    public async Task AiVocabularyContentRecord_And_Appeal_InsertNewAndConcurrentUpdate_ThrowsConcurrencyException()
    {
        await using var initCtx = CreateContext();
        var vocab = new Vocabulary
        {
            Word = $"ai_voc_{Guid.NewGuid():N}"[..20],
            Meaning = "Meaning for AI record",
            PartOfSpeech = PartOfSpeech.Noun
        };
        initCtx.Vocabularies.Add(vocab);
        await initCtx.SaveChangesAsync();

        var record = new AiVocabularyContentRecord
        {
            VocabularyId = vocab.Id,
            OriginalContentJson = "{}",
            CurrentContentJson = "{}",
            OriginalContentSha256 = new string('a', 64),
            CurrentContentSha256 = new string('b', 64),
            ContractVersion = "1.0",
            ModelName = "gemini",
            ModelVersion = "2.5-flash",
            PromptTemplateId = "prompt-v1",
            QualityPolicyVersion = "1.0",
            PartOfSpeech = "noun"
        };
        initCtx.AiVocabularyContentRecords.Add(record);
        await initCtx.SaveChangesAsync();
        record.Id.Should().NotBeEmpty();

        // Test Concurrency on AiVocabularyContentRecord
        await using (var ctx1 = CreateContext())
        await using (var ctx2 = CreateContext())
        {
            var rec1 = await ctx1.AiVocabularyContentRecords.FirstAsync(r => r.Id == record.Id);
            var rec2 = await ctx2.AiVocabularyContentRecords.FirstAsync(r => r.Id == record.Id);

            rec1.CurrentContentJson = "{\"version\": 1}";
            await ctx1.SaveChangesAsync();

            rec2.CurrentContentJson = "{\"version\": 2}";
            var act = async () => await ctx2.SaveChangesAsync();
            await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
        }

        // Test Concurrency on ContentDecisionAppeal
        var appeal = new ContentDecisionAppeal
        {
            AiVocabularyContentRecordId = record.Id,
            OwnerUserId = 1,
            OriginalModeratorId = 1,
            Reason = "Initial appeal reason",
            SubmittedAtUtc = DateTime.UtcNow
        };
        initCtx.ContentDecisionAppeals.Add(appeal);
        await initCtx.SaveChangesAsync();
        appeal.Id.Should().NotBeEmpty();

        await using (var ctx1 = CreateContext())
        await using (var ctx2 = CreateContext())
        {
            var a1 = await ctx1.ContentDecisionAppeals.FirstAsync(a => a.Id == appeal.Id);
            var a2 = await ctx2.ContentDecisionAppeals.FirstAsync(a => a.Id == appeal.Id);

            a1.ReviewerNotes = "Notes 1";
            await ctx1.SaveChangesAsync();

            a2.ReviewerNotes = "Notes 2";
            var act = async () => await ctx2.SaveChangesAsync();
            await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
        }
    }
}

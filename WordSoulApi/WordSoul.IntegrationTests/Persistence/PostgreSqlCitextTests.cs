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
public class PostgreSqlCitextTests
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
    public async Task Citext_UserEmail_SupportsCaseInsensitiveEqualsContainsStartsWith()
    {
        await using var ctx = CreateContext();
        var uniqueSuffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"CiTest_{uniqueSuffix}@Example.COM";
        var username = $"CiUser_{uniqueSuffix}";

        var user = new User
        {
            Username = username,
            Email = email,
            PasswordHash = "synthetic",
            Role = UserRole.User,
            IsActive = true
        };
        ctx.Users.Add(user);
        await ctx.SaveChangesAsync();

        // 1. Exact match with lower case
        var lowerEmail = email.ToLowerInvariant();
        var foundEquals = await ctx.Users.FirstOrDefaultAsync(u => u.Email == lowerEmail);
        foundEquals.Should().NotBeNull();
        foundEquals!.Id.Should().Be(user.Id);

        // 2. Contains match with different casing
        var subPart = $"citest_{uniqueSuffix}".ToUpperInvariant();
        var foundContains = await ctx.Users.FirstOrDefaultAsync(u => u.Email.Contains(subPart));
        foundContains.Should().NotBeNull();
        foundContains!.Id.Should().Be(user.Id);

        // 3. StartsWith match with lower case
        var prefix = "citest_";
        var foundStartsWith = await ctx.Users.FirstOrDefaultAsync(u => u.Email.StartsWith(prefix) && u.Id == user.Id);
        foundStartsWith.Should().NotBeNull();
        foundStartsWith!.Id.Should().Be(user.Id);
    }

    [Fact]
    public async Task Citext_VocabulariesWord_SupportsCaseInsensitiveQueries()
    {
        await using var ctx = CreateContext();
        var uniqueSuffix = Guid.NewGuid().ToString("N")[..8];
        var word = $"CitextWord_{uniqueSuffix}";

        var vocab = new Vocabulary
        {
            Word = word,
            Meaning = "citext test meaning",
            PartOfSpeech = PartOfSpeech.Noun
        };
        ctx.Vocabularies.Add(vocab);
        await ctx.SaveChangesAsync();

        // Query with lower case
        var found = await ctx.Vocabularies.FirstOrDefaultAsync(v => v.Word == word.ToLowerInvariant());
        found.Should().NotBeNull();
        found!.Id.Should().Be(vocab.Id);

        // Query with Contains
        var foundContains = await ctx.Vocabularies.FirstOrDefaultAsync(v => v.Word.Contains($"citextword_{uniqueSuffix}".ToUpperInvariant()));
        foundContains.Should().NotBeNull();
        foundContains!.Id.Should().Be(vocab.Id);
    }

    [Fact]
    public async Task Citext_DuplicateCaseInsensitiveEmail_RejectedByUniqueIndex()
    {
        await using var ctx = CreateContext();
        var tableName = $"test_citext_uniq_{Guid.NewGuid():N}";
        await ctx.Database.ExecuteSqlRawAsync($"CREATE TABLE \"{tableName}\" (id serial PRIMARY KEY, email citext UNIQUE);");

        try
        {
            await ctx.Database.ExecuteSqlRawAsync($"INSERT INTO \"{tableName}\" (email) VALUES ('User@test.com');");

            var act = async () => await ctx.Database.ExecuteSqlRawAsync($"INSERT INTO \"{tableName}\" (email) VALUES ('user@TEST.com');");
            await act.Should().ThrowAsync<Npgsql.PostgresException>(
                "PostgreSQL citext unique index must reject duplicate email differing only in casing");
        }
        finally
        {
            await ctx.Database.ExecuteSqlRawAsync($"DROP TABLE IF EXISTS \"{tableName}\";");
        }
    }

    [Fact]
    public async Task Citext_UserEmail_AnyAsyncDetectsCaseInsensitiveDuplicateForAuthService()
    {
        await using var ctx = CreateContext();
        var uniqueSuffix = Guid.NewGuid().ToString("N")[..8];
        var email = $"Existing_{uniqueSuffix}@Example.COM";

        var user = new User
        {
            Username = $"u_{uniqueSuffix}",
            Email = email,
            PasswordHash = "synthetic",
            Role = UserRole.User,
            IsActive = true
        };
        ctx.Users.Add(user);
        await ctx.SaveChangesAsync();

        // Application-level registration check (as performed by AuthService)
        var duplicateAttemptEmail = email.ToLowerInvariant();
        var isDuplicate = await ctx.Users.AnyAsync(u => u.Email == duplicateAttemptEmail);
        isDuplicate.Should().BeTrue("citext column must allow AuthService to detect duplicate email regardless of casing");
    }
}

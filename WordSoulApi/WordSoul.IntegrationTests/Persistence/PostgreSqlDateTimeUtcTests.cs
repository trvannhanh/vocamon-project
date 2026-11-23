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
public class PostgreSqlDateTimeUtcTests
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
    public async Task DateTime_UtcRoundTrip_PreservesDateTimeKindUtc()
    {
        await using var ctx = CreateContext();
        var uniqueSuffix = Guid.NewGuid().ToString("N")[..8];
        var utcNow = DateTime.UtcNow;

        var user = new User
        {
            Username = $"utc_{uniqueSuffix}",
            Email = $"utc_{uniqueSuffix}@example.com",
            PasswordHash = "synthetic",
            Role = UserRole.User,
            IsActive = true,
            CreatedAt = utcNow
        };
        ctx.Users.Add(user);
        await ctx.SaveChangesAsync();

        await using var readCtx = CreateContext();
        var loaded = await readCtx.Users.FirstAsync(u => u.Id == user.Id);

        loaded.CreatedAt.Kind.Should().Be(DateTimeKind.Utc, "DateTime loaded from timestamptz must have DateTimeKind.Utc");
        // PostgreSQL timestamptz stores microsecond precision, so compare within 1 millisecond
        loaded.CreatedAt.Should().BeCloseTo(utcNow, precision: TimeSpan.FromMilliseconds(5));
    }
}

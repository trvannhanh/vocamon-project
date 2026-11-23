using System;
using System.Diagnostics;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;
using Xunit;

namespace WordSoul.IntegrationTests.Persistence;

[Trait("Category", "PostgreSql")]
public class PostgreSqlSchemaIsolationTests
{
    private static readonly string PgConnectionString = Environment.GetEnvironmentVariable("POSTGRESQL_CONNECTION_STRING")
        ?? "Host=localhost;Port=5433;Database=wordsoul_dev;Username=wordsoul;Password=wordsoul_dev_pw";

    private sealed class SchemaTestDbContext : WordSoulDbContext
    {
        private readonly string _schema;

        public SchemaTestDbContext(DbContextOptions<WordSoulDbContext> options, string schema)
            : base(options)
        {
            _schema = schema;
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.HasDefaultSchema(_schema);
        }

        public override void Dispose()
        {
            try
            {
                Database.ExecuteSqlRaw($"DROP SCHEMA IF EXISTS \"{_schema}\" CASCADE;");
            }
            catch { }
            base.Dispose();
        }

        public override async ValueTask DisposeAsync()
        {
            try
            {
                await Database.ExecuteSqlRawAsync($"DROP SCHEMA IF EXISTS \"{_schema}\" CASCADE;");
            }
            catch { }
            await base.DisposeAsync();
        }
    }

    [Fact]
    public async Task CreateScript_InDynamicSchema_CreatesTablesAndDropsCleanly()
    {
        var schema = $"test_{Guid.NewGuid():N}";
        var optionsBuilder = new DbContextOptionsBuilder<WordSoulDbContext>();
        optionsBuilder.UseNpgsql(PgConnectionString, b => b.MigrationsAssembly("WordSoul.Infrastructure.PostgreSql"));

        var sw = Stopwatch.StartNew();
        await using (var ctx = new SchemaTestDbContext(optionsBuilder.Options, schema))
        {
            await ctx.Database.ExecuteSqlRawAsync($"CREATE SCHEMA \"{schema}\";");
            var script = ctx.Database.GenerateCreateScript();
            await ctx.Database.ExecuteSqlRawAsync(script);

            var user = new User
            {
                Username = "isolated_user",
                Email = "isolated@test.local",
                PasswordHash = "synthetic",
                Role = UserRole.User,
                IsActive = true
            };
            ctx.Users.Add(user);
            await ctx.SaveChangesAsync();
            user.Id.Should().BeGreaterThan(0);

            var loaded = await ctx.Users.FirstAsync(u => u.Id == user.Id);
            loaded.Username.Should().Be("isolated_user");
        }
        sw.Stop();

        // Verify schema is dropped
        await using (var verifyCtx = new WordSoulDbContext(optionsBuilder.Options))
        {
            var exists = await verifyCtx.Database
                .SqlQueryRaw<bool>($"SELECT EXISTS(SELECT 1 FROM information_schema.schemata WHERE schema_name = '{schema}') AS \"Value\"")
                .FirstAsync();
            exists.Should().BeFalse();
        }

        Console.WriteLine($"Schema isolation test finished in {sw.ElapsedMilliseconds}ms");
    }
}

using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Policies;
using WordSoul.Application.Exceptions;
using WordSoul.Infrastructure.Persistence;
using WordSoul.IntegrationTests.Fakes;

namespace WordSoul.IntegrationTests.Services;

public sealed class CombatRulesetCatalogServiceTests
{
    [Fact]
    public async Task ActivateNewVersion_DoesNotChangeExistingMatchSnapshot()
    {
        await using var fixture = await RulesetFixture.CreateAsync();
        var v1 = CombatRulesetSnapshot.Standard;
        await fixture.Service.PublishAsync(v1, "admin");
        await fixture.Service.ActivateAsync(v1.Version, "admin");
        var existingMatch = new BattleSession();
        existingMatch.PinRuleset(await fixture.Service.GetActiveSnapshotAsync());

        var v2 = v1 with { Version = "v1.1.0", TurnTimeLimitMs = 8_000 };
        await fixture.Service.PublishAsync(v2, "admin");
        await fixture.Service.ActivateAsync(v2.Version, "admin");

        existingMatch.ReadVerifiedRuleset().TurnTimeLimitMs.Should().Be(10_000);
        (await fixture.Service.GetActiveSnapshotAsync()).Should().Be(v2);
        (await fixture.Context.CombatRulesetVersions.CountAsync(item => item.IsActive)).Should().Be(1);
    }

    [Fact]
    public async Task EmergencyDisable_BlocksOnlyNewSnapshotAcquisition()
    {
        await using var fixture = await RulesetFixture.CreateAsync();
        await fixture.Service.PublishAsync(CombatRulesetSnapshot.Standard, "admin");
        await fixture.Service.ActivateAsync(CombatRulesetSnapshot.Standard.Version, "admin");
        var existingMatch = new BattleSession();
        existingMatch.PinRuleset(await fixture.Service.GetActiveSnapshotAsync());

        await fixture.Service.DisableNewMatchesAsync("critical balance incident", "admin");

        existingMatch.ReadVerifiedRuleset().Version.Should().Be("v1.0.0");
        var acquireNew = () => fixture.Service.GetActiveSnapshotAsync();
        await acquireNew.Should().ThrowAsync<CombatRulesetUnavailableException>();
    }

    private sealed class RulesetFixture : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        public WordSoulDbContext Context { get; }
        public CombatRulesetCatalogService Service { get; }

        private RulesetFixture(
            SqliteConnection connection,
            WordSoulDbContext context,
            CombatRulesetCatalogService service)
        {
            _connection = connection;
            Context = context;
            Service = service;
        }

        public static async Task<RulesetFixture> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<WordSoulDbContext>()
                .UseSqlite(connection)
                .Options;
            var context = new WordSoulDbContext(options);
            await context.Database.EnsureCreatedAsync();
            var timeProvider = new FakeTimeProvider
            {
                UtcNow = new DateTime(2026, 9, 5, 15, 0, 0, DateTimeKind.Utc)
            };
            var service = new CombatRulesetCatalogService(
                context,
                timeProvider,
                NullLogger<CombatRulesetCatalogService>.Instance);
            return new RulesetFixture(connection, context, service);
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.IntegrationTests.Fixtures
{
    /// <summary>
    /// In-memory database context for integration testing
    /// </summary>
    public class TestDbContextFactory
    {
        public static WordSoulDbContext Create()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            connection.Open();

            var options = new DbContextOptionsBuilder<WordSoulDbContext>()
                .UseSqlite(connection, contextOwnsConnection: true)
                .Options;

            var context = new SqliteWordSoulDbContext(options);
            context.Database.EnsureCreated();

            return context;
        }

        private sealed class SqliteWordSoulDbContext(DbContextOptions<WordSoulDbContext> options)
            : WordSoulDbContext(options)
        {
            protected override void OnModelCreating(ModelBuilder modelBuilder)
            {
                base.OnModelCreating(modelBuilder);

                // SQLite has no SQL Server rowversion generator. Keep concurrency semantics
                // while allowing deterministic byte values in integration fixtures.
                modelBuilder.Entity<WordSoul.Domain.Entities.UserOwnedPet>()
                    .Property(x => x.RowVersion)
                    .ValueGeneratedNever();
                modelBuilder.Entity<WordSoul.Domain.Entities.UserItem>()
                    .Property(x => x.RowVersion)
                    .ValueGeneratedNever();
                modelBuilder.Entity<WordSoul.Domain.Entities.PetCollectionState>()
                    .Property(x => x.RowVersion)
                    .ValueGeneratedNever();
            }
        }
    }
}

using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Data.Sqlite;
using Npgsql;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.IntegrationTests.Fixtures
{
    /// <summary>
    /// Database context factory for integration testing, supporting both SQLite (default) and PostgreSQL
    /// </summary>
    public class TestDbContextFactory
    {
        private static string? _cachedPgTemplateScript;
        private static readonly object _scriptLock = new();

        public static WordSoulDbContext Create()
        {
            var provider = Environment.GetEnvironmentVariable("TEST_DB_PROVIDER");
            if (string.Equals(provider, "PostgreSql", StringComparison.OrdinalIgnoreCase))
            {
                return CreatePostgreSql();
            }

            var connection = new SqliteConnection("Data Source=:memory:");
            connection.Open();

            var options = new DbContextOptionsBuilder<WordSoulDbContext>()
                .UseSqlite(connection, contextOwnsConnection: true)
                .Options;

            var context = new SqliteWordSoulDbContext(options);
            context.Database.EnsureCreated();

            return context;
        }

        private static WordSoulDbContext CreatePostgreSql()
        {
            var baseConnStr = Environment.GetEnvironmentVariable("POSTGRESQL_CONNECTION_STRING")
                ?? "Host=localhost;Port=5433;Database=wordsoul_dev;Username=wordsoul;Password=wordsoul_dev_pw";

            var poolConnStr = new NpgsqlConnectionStringBuilder(baseConnStr)
            {
                Pooling = true,
                MaxPoolSize = 40,
                MinPoolSize = 0,
                ConnectionIdleLifetime = 10,
                Timeout = 15
            }.ConnectionString;

            var schema = $"test_{Guid.NewGuid():N}";

            // Ensure isolated schema exists
            using (var initConn = new NpgsqlConnection(poolConnStr))
            {
                initConn.Open();
                using var cmd = initConn.CreateCommand();
                cmd.CommandText = $"CREATE SCHEMA IF NOT EXISTS \"{schema}\";";
                cmd.ExecuteNonQuery();
            }

            var optionsBuilder = new DbContextOptionsBuilder<WordSoulDbContext>();
            optionsBuilder.UseNpgsql(poolConnStr, b => b.MigrationsAssembly("WordSoul.Infrastructure.PostgreSql"));
            optionsBuilder.AddInterceptors(new SearchPathInterceptor(schema));

            var context = new PostgreSqlWordSoulDbContext(optionsBuilder.Options, schema, poolConnStr);

            if (_cachedPgTemplateScript == null)
            {
                lock (_scriptLock)
                {
                    _cachedPgTemplateScript ??= context.Database.GenerateCreateScript();
                }
            }

            context.Database.ExecuteSqlRaw(_cachedPgTemplateScript);
            return context;
        }

        private sealed class SearchPathInterceptor(string schema) : DbConnectionInterceptor
        {
            public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
            {
                using var cmd = connection.CreateCommand();
                cmd.CommandText = $"SET search_path TO \"{schema}\", public;";
                cmd.ExecuteNonQuery();
            }

            public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
            {
                await using var cmd = connection.CreateCommand();
                cmd.CommandText = $"SET search_path TO \"{schema}\", public;";
                await cmd.ExecuteNonQueryAsync(cancellationToken);
            }
        }

        private sealed class PostgreSqlWordSoulDbContext : WordSoulDbContext
        {
            private readonly string _schema;
            private readonly string _poolConnStr;

            public PostgreSqlWordSoulDbContext(DbContextOptions<WordSoulDbContext> options, string schema, string poolConnStr)
                : base(options)
            {
                _schema = schema;
                _poolConnStr = poolConnStr;
            }

            public override void Dispose()
            {
                base.Dispose();
                CleanupSchema();
            }

            public override async ValueTask DisposeAsync()
            {
                await base.DisposeAsync();
                CleanupSchema();
            }

            private void CleanupSchema()
            {
                try
                {
                    using var conn = new NpgsqlConnection(_poolConnStr);
                    conn.Open();
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = $"DROP SCHEMA IF EXISTS \"{_schema}\" CASCADE;";
                    cmd.ExecuteNonQuery();
                }
                catch { }
            }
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

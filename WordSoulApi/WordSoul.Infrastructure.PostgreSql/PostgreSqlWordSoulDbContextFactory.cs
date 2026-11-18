using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.PostgreSql;

/// <summary>
/// Design-time factory for EF Core CLI to create WordSoulDbContext with Npgsql provider
/// targeting WordSoul.Infrastructure.PostgreSql migrations assembly.
/// </summary>
public sealed class PostgreSqlWordSoulDbContextFactory : IDesignTimeDbContextFactory<WordSoulDbContext>
{
    public WordSoulDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("POSTGRESQL_CONNECTION_STRING")
            ?? "Host=localhost;Port=5433;Database=wordsoul_dev;Username=wordsoul;Password=wordsoul_dev_pw";

        var builder = new DbContextOptionsBuilder<WordSoulDbContext>();
        builder.UseNpgsql(connectionString, b => b.MigrationsAssembly(typeof(PostgreSqlWordSoulDbContextFactory).Assembly.FullName));

        return new WordSoulDbContext(builder.Options);
    }
}

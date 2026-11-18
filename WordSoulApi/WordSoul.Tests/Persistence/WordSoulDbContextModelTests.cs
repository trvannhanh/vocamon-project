using Microsoft.EntityFrameworkCore;
using WordSoul.Infrastructure.Persistence;
using Xunit;

namespace WordSoul.Tests.Persistence;

public class WordSoulDbContextModelTests
{
    [Fact]
    public void WordSoulDbContext_CanBuildModel_ForSqlServer()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=wordsoul_test;Trusted_Connection=True;TrustServerCertificate=True;")
            .Options;

        using var db = new WordSoulDbContext(options);
        var model = db.Model;

        Assert.NotNull(model);
        Assert.True(db.Database.IsSqlServer());
    }

    [Fact]
    public void WordSoulDbContext_CanBuildModel_ForPostgreSql()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=wordsoul_test;Username=postgres;Password=postgres;")
            .Options;

        using var db = new WordSoulDbContext(options);
        var model = db.Model;

        Assert.NotNull(model);
        Assert.True(db.Database.IsNpgsql());
    }

    [Fact]
    public void WordSoulDbContext_CanBuildModel_ForInMemory()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var db = new WordSoulDbContext(options);
        var model = db.Model;

        Assert.NotNull(model);
    }
}

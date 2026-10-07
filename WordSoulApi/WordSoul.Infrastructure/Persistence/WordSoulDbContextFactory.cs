using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WordSoul.Infrastructure.Persistence;

/// <summary>EF tooling builds the SQL Server model without starting API services or loading credentials.</summary>
public sealed class WordSoulDbContextFactory : IDesignTimeDbContextFactory<WordSoulDbContext>
{
    public WordSoulDbContext CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<WordSoulDbContext>().UseSqlServer(
            "Server=(localdb)\\MSSQLLocalDB;Database=WordSoul_PhaseC_Design;Trusted_Connection=True;TrustServerCertificate=True")
            .Options);
}

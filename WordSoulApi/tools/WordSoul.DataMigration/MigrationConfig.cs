using System;

namespace WordSoul.DataMigration;

public class MigrationConfig
{
    public string SqlServerConnectionString { get; set; } = "Server=(localdb)\\MSSQLLocalDB;Database=wordsoul-sql-dev-local;Trusted_Connection=True;TrustServerCertificate=True;ApplicationIntent=ReadOnly";
    public string PostgreSqlConnectionString { get; set; } = "Host=localhost;Port=5433;Database=wordsoul_dev;Username=wordsoul;Password=wordsoul_dev_pw";
    public bool DryRun { get; set; }
    public bool VerifyOnly { get; set; }
    public bool Anonymize { get; set; }
    public bool SeedOnly { get; set; }

    public static MigrationConfig Parse(string[] args)
    {
        var config = new MigrationConfig();

        var envSql = Environment.GetEnvironmentVariable("SQLSERVER_CONNECTION_STRING");
        if (!string.IsNullOrWhiteSpace(envSql)) config.SqlServerConnectionString = envSql;

        var envPg = Environment.GetEnvironmentVariable("POSTGRESQL_CONNECTION_STRING");
        if (!string.IsNullOrWhiteSpace(envPg)) config.PostgreSqlConnectionString = envPg;

        for (int i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg.Equals("--dry-run", StringComparison.OrdinalIgnoreCase))
            {
                config.DryRun = true;
            }
            else if (arg.Equals("--verify-only", StringComparison.OrdinalIgnoreCase))
            {
                config.VerifyOnly = true;
            }
            else if (arg.Equals("--anonymize", StringComparison.OrdinalIgnoreCase))
            {
                config.Anonymize = true;
            }
            else if (arg.Equals("--seed-only", StringComparison.OrdinalIgnoreCase))
            {
                config.SeedOnly = true;
            }
            else if (arg.StartsWith("--sql-conn=", StringComparison.OrdinalIgnoreCase))
            {
                config.SqlServerConnectionString = arg.Substring("--sql-conn=".Length);
            }
            else if (arg.Equals("--sql-conn", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                config.SqlServerConnectionString = args[++i];
            }
            else if (arg.StartsWith("--pg-conn=", StringComparison.OrdinalIgnoreCase))
            {
                config.PostgreSqlConnectionString = arg.Substring("--pg-conn=".Length);
            }
            else if (arg.Equals("--pg-conn", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                config.PostgreSqlConnectionString = args[++i];
            }
        }

        return config;
    }
}

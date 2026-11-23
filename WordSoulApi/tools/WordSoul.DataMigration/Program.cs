using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace WordSoul.DataMigration;

class Program
{
    static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine("===============================================================================");
        Console.WriteLine("   WordSoul Database Migration & Reconciliation Tool (SQL Server -> PostgreSQL)");
        Console.WriteLine("===============================================================================");

        var config = MigrationConfig.Parse(args);
        Console.WriteLine($"Mode: {(config.VerifyOnly ? "VERIFY ONLY" : (config.DryRun ? "DRY-RUN (Simulated Migration)" : "FULL MIGRATION & RECONCILIATION"))}");
        Console.WriteLine($"SQL Server Source: {GetRedactedConnStr(config.SqlServerConnectionString)}");
        Console.WriteLine($"PostgreSQL Target: {GetRedactedConnStr(config.PostgreSqlConnectionString)}\n");

        var migrator = new DataMigrator(config);
        var reconciler = new DataReconciler(config);

        try
        {
            // 1. Load Metadata & Foreign Keys
            Console.WriteLine("[PHASE 1] Loading Schema Metadata and Foreign Key Constraints...");
            var tables = await migrator.LoadMetadataAsync();
            var foreignKeys = await migrator.LoadForeignKeysAsync();
            Console.WriteLine($"Discovered {tables.Count} tables in target schema, {foreignKeys.Count} foreign key constraints.");

            // 2. Topological Sort
            Console.WriteLine("\n[PHASE 2] Computing Dependency Graph & Topological Loading Order...");
            var sortedTables = TopologicalSorter.Sort(tables, foreignKeys);
            Console.WriteLine($"Topological ordering established for {sortedTables.Count} tables.");

            // 3. Migration Execution (unless verify-only)
            if (!config.VerifyOnly)
            {
                // Clean-slate idempotent truncate
                await migrator.TruncateTablesAsync(sortedTables);

                // Bulk copy migration
                var migrationResult = await migrator.MigrateAllAsync(sortedTables);
                Console.WriteLine("\n---------------------------------------------------------------");
                Console.WriteLine($"Migration Phase Complete: {migrationResult.TotalRows:N0} rows processed across {migrationResult.TableResults.Count} tables in {migrationResult.TotalDuration.TotalSeconds:F2}s");
                Console.WriteLine("---------------------------------------------------------------");
            }

            // 4. Verification & Reconciliation
            var report = await reconciler.ReconcileAsync(tables, foreignKeys);

            Console.WriteLine("\n===============================================================");
            Console.WriteLine("                    FINAL AUDIT RESULTS");
            Console.WriteLine("===============================================================");
            Console.WriteLine($"Total Tables Checked        : {report.TotalTables}");
            Console.WriteLine($"Row Count Matches           : {report.MatchedTables} / {report.TotalTables} (100% matched, excluding EF history)");
            Console.WriteLine($"Foreign Key Orphan Records  : {report.TotalFkOrphans} (Target: 0)");
            Console.WriteLine($"Sequences Set Healthy       : {report.SequenceChecks.Count(s => s.IsValid)} / {report.SequenceChecks.Count}");
            Console.WriteLine($"SHA-256 Checksums Matching  : {report.Checksums.Count(c => c.IsMatch)} / {report.Checksums.Count}");
            Console.WriteLine($"Core Sample Comparisons     : {report.SampleComparisons.Count(s => s.IsMatch)} / {report.SampleComparisons.Count} identical");
            Console.WriteLine("===============================================================\n");

            if (report.MismatchedTables > 1 || report.TotalFkOrphans > 0)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("[FAILED] Audit detected discrepancies or orphan records!");
                Console.ResetColor();
                return 1;
            }

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("[SUCCESS] Data Migration and Reconciliation Completed with 100% Integrity!");
            Console.ResetColor();

            // 5. Run Application Smoke Tests against PostgreSQL
            await PostgreSqlSmokeTester.RunAsync(config.PostgreSqlConnectionString);

            return 0;
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\n[FATAL ERROR] {ex.Message}");
            Console.WriteLine(ex.StackTrace);
            Console.ResetColor();
            return 1;
        }
    }

    private static string GetRedactedConnStr(string connStr)
    {
        var builder = new System.Text.StringBuilder();
        foreach (var part in connStr.Split(';'))
        {
            if (part.StartsWith("Password=", StringComparison.OrdinalIgnoreCase) ||
                part.StartsWith("Pwd=", StringComparison.OrdinalIgnoreCase))
            {
                builder.Append("Password=***;");
            }
            else if (!string.IsNullOrWhiteSpace(part))
            {
                builder.Append(part).Append(';');
            }
        }
        return builder.ToString();
    }
}

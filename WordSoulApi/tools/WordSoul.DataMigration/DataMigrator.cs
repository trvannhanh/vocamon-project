using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Npgsql;
using NpgsqlTypes;

namespace WordSoul.DataMigration;

public class DataMigrator
{
    private readonly MigrationConfig _config;
    private static readonly TimeZoneInfo VnTimeZone = GetVnTimeZone();

    public DataMigrator(MigrationConfig config)
    {
        _config = config;
    }

    private static TimeZoneInfo GetVnTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time"); }
        catch
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"); }
            catch { return TimeZoneInfo.CreateCustomTimeZone("UTC+7", TimeSpan.FromHours(7), "UTC+7", "UTC+7"); }
        }
    }

    public async Task<List<TableMetadata>> LoadMetadataAsync()
    {
        var tables = new List<TableMetadata>();

        await using var pgConn = new NpgsqlConnection(_config.PostgreSqlConnectionString);
        await pgConn.OpenAsync();

        await using var sqlConn = new SqlConnection(_config.SqlServerConnectionString);
        await sqlConn.OpenAsync();

        // 1. Get all public tables from PostgreSQL
        var tableNames = new List<string>();
        await using (var cmd = pgConn.CreateCommand())
        {
            cmd.CommandText = "SELECT table_name FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE' ORDER BY table_name;";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                tableNames.Add(reader.GetString(0));
            }
        }

        // 2. Get Column info from PostgreSQL
        var pgColumns = new Dictionary<string, List<(string Name, string DataType, string UdtName, bool IsNullable)>>(StringComparer.OrdinalIgnoreCase);
        await using (var cmd = pgConn.CreateCommand())
        {
            cmd.CommandText = "SELECT table_name, column_name, data_type, udt_name, is_nullable FROM information_schema.columns WHERE table_schema = 'public' ORDER BY table_name, ordinal_position;";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var t = reader.GetString(0);
                var c = reader.GetString(1);
                var dt = reader.GetString(2);
                var udt = reader.GetString(3);
                var nullable = reader.GetString(4).Equals("YES", StringComparison.OrdinalIgnoreCase);

                if (!pgColumns.TryGetValue(t, out var cols))
                {
                    cols = new List<(string, string, string, bool)>();
                    pgColumns[t] = cols;
                }
                cols.Add((c, dt, udt, nullable));
            }
        }

        // 3. Get Column info from SQL Server
        var sqlColumns = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        await using (var cmd = sqlConn.CreateCommand())
        {
            cmd.CommandText = "SELECT TABLE_NAME, COLUMN_NAME, DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS;";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var t = reader.GetString(0);
                var c = reader.GetString(1);
                var dt = reader.GetString(2);

                if (!sqlColumns.TryGetValue(t, out var cols))
                {
                    cols = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    sqlColumns[t] = cols;
                }
                cols[c] = dt;
            }
        }

        // 4. Primary Keys from PostgreSQL
        var primaryKeys = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        await using (var cmd = pgConn.CreateCommand())
        {
            cmd.CommandText = @"
                SELECT kcu.table_name, kcu.column_name
                FROM information_schema.table_constraints tc
                JOIN information_schema.key_column_usage kcu
                  ON tc.constraint_name = kcu.constraint_name AND tc.table_schema = kcu.table_schema
                WHERE tc.constraint_type = 'PRIMARY KEY' AND tc.table_schema = 'public'
                ORDER BY kcu.table_name, kcu.ordinal_position;";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var t = reader.GetString(0);
                var c = reader.GetString(1);
                if (!primaryKeys.TryGetValue(t, out var pks))
                {
                    pks = new List<string>();
                    primaryKeys[t] = pks;
                }
                pks.Add(c);
            }
        }

        // 5. Build TableMetadata
        foreach (var tName in tableNames)
        {
            var meta = new TableMetadata
            {
                Name = tName,
                PrimaryKeyColumns = primaryKeys.TryGetValue(tName, out var pks) ? pks : new List<string>()
            };

            if (pgColumns.TryGetValue(tName, out var cols))
            {
                foreach (var (cName, dt, udt, nullable) in cols)
                {
                    string sqlType = "varchar";
                    if (sqlColumns.TryGetValue(tName, out var sc) && sc.TryGetValue(cName, out var st))
                    {
                        sqlType = st;
                    }

                    meta.Columns.Add(new ColumnMetadata
                    {
                        Name = cName,
                        SqlDataType = sqlType,
                        PgDataType = dt,
                        PgUdtName = udt,
                        IsNullable = nullable
                    });
                }
            }

            tables.Add(meta);
        }

        return tables;
    }

    public async Task<List<ForeignKeyMetadata>> LoadForeignKeysAsync()
    {
        var fks = new List<ForeignKeyMetadata>();
        await using var pgConn = new NpgsqlConnection(_config.PostgreSqlConnectionString);
        await pgConn.OpenAsync();

        await using var cmd = pgConn.CreateCommand();
        cmd.CommandText = @"
            SELECT
                tc.constraint_name,
                tc.table_name AS dependent_table,
                kcu.column_name AS dependent_column,
                ccu.table_name AS referenced_table,
                ccu.column_name AS referenced_column
            FROM information_schema.table_constraints tc
            JOIN information_schema.key_column_usage kcu
              ON tc.constraint_name = kcu.constraint_name AND tc.table_schema = kcu.table_schema
            JOIN information_schema.constraint_column_usage ccu
              ON ccu.constraint_name = tc.constraint_name AND ccu.table_schema = tc.table_schema
            WHERE tc.constraint_type = 'FOREIGN KEY' AND tc.table_schema = 'public'
            ORDER BY tc.table_name, ccu.table_name;";

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            fks.Add(new ForeignKeyMetadata
            {
                ConstraintName = reader.GetString(0),
                DependentTable = reader.GetString(1),
                DependentColumn = reader.GetString(2),
                ReferencedTable = reader.GetString(3),
                ReferencedColumn = reader.GetString(4)
            });
        }

        return fks;
    }

    public async Task TruncateTablesAsync(List<TableMetadata> tables)
    {
        if (_config.DryRun)
        {
            Console.WriteLine("[DRY-RUN] Skipping table truncation.");
            return;
        }

        Console.WriteLine("\n[CLEAN-SLATE] Truncating all application tables on PostgreSQL...");
        await using var pgConn = new NpgsqlConnection(_config.PostgreSqlConnectionString);
        await pgConn.OpenAsync();

        // Truncate all tables except __EFMigrationsHistory
        var targetTables = tables
            .Where(t => !t.Name.Equals("__EFMigrationsHistory", StringComparison.OrdinalIgnoreCase))
            .Select(t => $"\"{t.Name}\"")
            .ToList();

        if (targetTables.Count == 0) return;

        var truncateSql = $"TRUNCATE TABLE {string.Join(", ", targetTables)} CASCADE;";
        await using var cmd = pgConn.CreateCommand();
        cmd.CommandText = truncateSql;
        cmd.CommandTimeout = 120;
        await cmd.ExecuteNonQueryAsync();
        Console.WriteLine($"[CLEAN-SLATE] Successfully truncated {targetTables.Count} application tables.");
    }

    public async Task<MigrationResult> MigrateAllAsync(List<TableMetadata> sortedTables)
    {
        var result = new MigrationResult();
        var sw = Stopwatch.StartNew();

        // Exclude __EFMigrationsHistory from data migration, and apply seed-only filter if requested
        var tablesToMigrate = sortedTables
            .Where(t => !t.Name.Equals("__EFMigrationsHistory", StringComparison.OrdinalIgnoreCase))
            .Where(t => !_config.SeedOnly || IsSeedTable(t.Name))
            .ToList();

        if (_config.DryRun)
        {
            Console.WriteLine("\n>>> EXECUTING MIGRATION (DRY-RUN MODE - NO WRITES TO POSTGRESQL) <<<");
        }
        else if (_config.SeedOnly)
        {
            Console.WriteLine($"\n>>> EXECUTING DATA MIGRATION: SEED-ONLY MODE ({tablesToMigrate.Count} TABLES) <<<");
        }
        else
        {
            Console.WriteLine($"\n>>> EXECUTING DATA MIGRATION: {tablesToMigrate.Count} APPLICATION TABLES (COPY BINARY) <<<");
            if (_config.Anonymize)
            {
                Console.WriteLine(">>> PII ANONYMIZATION ENABLED: Users.Email and Username will be masked with synthetic values <<<");
            }
        }

        await using var sqlConn = new SqlConnection(_config.SqlServerConnectionString);
        await sqlConn.OpenAsync();

        await using var pgConn = new NpgsqlConnection(_config.PostgreSqlConnectionString);
        await pgConn.OpenAsync();

        if (!_config.DryRun)
        {
            // Temporarily suppress triggers and foreign key checks for bulk import session
            await using var setReplicaCmd = pgConn.CreateCommand();
            setReplicaCmd.CommandText = "SET session_replication_role = replica;";
            await setReplicaCmd.ExecuteNonQueryAsync();
        }

        try
        {
            int index = 0;
            foreach (var table in tablesToMigrate)
            {
                index++;
                var tableSw = Stopwatch.StartNew();
                var tableResult = await MigrateTableAsync(sqlConn, pgConn, table);
                tableSw.Stop();

                result.TableResults.Add(tableResult);

                if (tableResult.RowsMigrated > 0)
                {
                    var rate = tableSw.ElapsedMilliseconds > 0
                        ? (tableResult.RowsMigrated * 1000.0 / tableSw.ElapsedMilliseconds)
                        : tableResult.RowsMigrated;

                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"[{index,2}/{tablesToMigrate.Count}] {table.Name,-35}: {tableResult.RowsMigrated,6} rows in {tableSw.ElapsedMilliseconds,5}ms ({rate,8:F0} rows/s)");
                    Console.ResetColor();
                }
                else
                {
                    Console.WriteLine($"[{index,2}/{tablesToMigrate.Count}] {table.Name,-35}: {0,6} rows (empty)");
                }
            }
        }
        finally
        {
            if (!_config.DryRun)
            {
                // Restore session replication role
                await using var resetReplicaCmd = pgConn.CreateCommand();
                resetReplicaCmd.CommandText = "SET session_replication_role = DEFAULT;";
                await resetReplicaCmd.ExecuteNonQueryAsync();
            }
        }

        sw.Stop();
        result.TotalDuration = sw.Elapsed;

        if (!_config.DryRun)
        {
            await ResetSequencesAsync(pgConn);
            await VacuumAnalyzeAsync(pgConn);
        }

        return result;
    }

    private async Task<TableMigrationResult> MigrateTableAsync(SqlConnection sqlConn, NpgsqlConnection pgConn, TableMetadata table)
    {
        var colList = string.Join(", ", table.Columns.Select(c => $"[{c.Name}]"));
        var sqlQuery = $"SELECT {colList} FROM [{table.Name}]";
        if (table.PrimaryKeyColumns.Count > 0)
        {
            sqlQuery += $" ORDER BY {string.Join(", ", table.PrimaryKeyColumns.Select(pk => $"[{pk}]"))}";
        }

        await using var sqlCmd = sqlConn.CreateCommand();
        sqlCmd.CommandText = sqlQuery;
        sqlCmd.CommandTimeout = 300;

        await using var reader = await sqlCmd.ExecuteReaderAsync(CommandBehavior.SequentialAccess);

        long rowCount = 0;
        int sanitizedNullChars = 0;

        if (_config.DryRun)
        {
            while (await reader.ReadAsync())
            {
                rowCount++;
                for (int i = 0; i < table.Columns.Count; i++)
                {
                    if (!reader.IsDBNull(i) && reader.GetFieldType(i) == typeof(string))
                    {
                        var s = reader.GetString(i);
                        if (s.Contains('\0')) sanitizedNullChars++;
                    }
                }
            }
        }
        else
        {
            var pgColList = string.Join(", ", table.Columns.Select(c => $"\"{c.Name}\""));
            var copySql = $"COPY \"{table.Name}\" ({pgColList}) FROM STDIN (FORMAT BINARY)";

            await using var writer = await pgConn.BeginBinaryImportAsync(copySql);

            int userIdColIndex = table.Name.Equals("Users", StringComparison.OrdinalIgnoreCase)
                ? table.Columns.FindIndex(c => c.Name.Equals("Id", StringComparison.OrdinalIgnoreCase))
                : -1;

            while (await reader.ReadAsync())
            {
                rowCount++;
                await writer.StartRowAsync();

                for (int i = 0; i < table.Columns.Count; i++)
                {
                    var col = table.Columns[i];

                    // PII Anonymization for Users table
                    if (_config.Anonymize && table.Name.Equals("Users", StringComparison.OrdinalIgnoreCase))
                    {
                        var userId = userIdColIndex >= 0 && !reader.IsDBNull(userIdColIndex) ? reader.GetInt32(userIdColIndex) : (int)rowCount;
                        if (col.Name.Equals("Email", StringComparison.OrdinalIgnoreCase))
                        {
                            await writer.WriteAsync($"demo_user_{userId}@wordsoul.test", NpgsqlDbType.Citext);
                            continue;
                        }
                        if (col.Name.Equals("Username", StringComparison.OrdinalIgnoreCase))
                        {
                            await writer.WriteAsync($"demo_user_{userId}", NpgsqlDbType.Citext);
                            continue;
                        }
                        if (col.Name.Equals("ExternalLoginEmail", StringComparison.OrdinalIgnoreCase) ||
                            col.Name.Equals("ExternalLoginProvider", StringComparison.OrdinalIgnoreCase) ||
                            col.Name.Equals("ExternalLoginProviderKey", StringComparison.OrdinalIgnoreCase) ||
                            col.Name.Equals("FcmToken", StringComparison.OrdinalIgnoreCase) ||
                            col.Name.Equals("RefreshToken", StringComparison.OrdinalIgnoreCase))
                        {
                            await writer.WriteNullAsync();
                            continue;
                        }
                    }

                    if (reader.IsDBNull(i))
                    {
                        await writer.WriteNullAsync();
                        continue;
                    }

                    if (col.IsCitext)
                    {
                        var s = reader.GetString(i);
                        if (s.Contains('\0'))
                        {
                            s = s.Replace("\0", string.Empty);
                            sanitizedNullChars++;
                        }
                        await writer.WriteAsync(s, NpgsqlDbType.Citext);
                    }
                    else if (col.IsDateTime)
                    {
                        var dt = reader.GetDateTime(i);
                        if (table.Name.Equals("Items", StringComparison.OrdinalIgnoreCase) &&
                            col.Name.Equals("CreatedDate", StringComparison.OrdinalIgnoreCase))
                        {
                            // Convert from UTC+7 to UTC
                            dt = DateTime.SpecifyKind(dt, DateTimeKind.Unspecified);
                            dt = TimeZoneInfo.ConvertTimeToUtc(dt, VnTimeZone);
                        }
                        else
                        {
                            dt = DateTime.SpecifyKind(dt, DateTimeKind.Utc);
                        }
                        await writer.WriteAsync(dt, NpgsqlDbType.TimestampTz);
                    }
                    else if (col.IsRowVersion)
                    {
                        var bytes = (byte[])reader.GetValue(i);
                        await writer.WriteAsync(bytes, NpgsqlDbType.Bytea);
                    }
                    else if (col.PgUdtName.Equals("bool", StringComparison.OrdinalIgnoreCase) ||
                             col.PgUdtName.Equals("boolean", StringComparison.OrdinalIgnoreCase))
                    {
                        var b = reader.GetBoolean(i);
                        await writer.WriteAsync(b, NpgsqlDbType.Boolean);
                    }
                    else if (col.PgUdtName.Equals("uuid", StringComparison.OrdinalIgnoreCase))
                    {
                        var g = reader.GetGuid(i);
                        await writer.WriteAsync(g, NpgsqlDbType.Uuid);
                    }
                    else if (col.PgUdtName.Equals("numeric", StringComparison.OrdinalIgnoreCase))
                    {
                        var dec = reader.GetDecimal(i);
                        await writer.WriteAsync(dec, NpgsqlDbType.Numeric);
                    }
                    else if (reader.GetFieldType(i) == typeof(string))
                    {
                        var s = reader.GetString(i);
                        if (s.Contains('\0'))
                        {
                            s = s.Replace("\0", string.Empty);
                            sanitizedNullChars++;
                        }
                        await writer.WriteAsync(s, col.NpgsqlDbType);
                    }
                    else
                    {
                        var val = reader.GetValue(i);
                        await writer.WriteAsync(val, col.NpgsqlDbType);
                    }
                }
            }

            await writer.CompleteAsync();
        }

        return new TableMigrationResult
        {
            TableName = table.Name,
            RowsMigrated = rowCount,
            SanitizedNullChars = sanitizedNullChars
        };
    }

    private async Task ResetSequencesAsync(NpgsqlConnection pgConn)
    {
        Console.WriteLine("\n[SEQUENCES] Resetting all 43 identity sequences to MAX(Id)...");

        var sql = @"
            DO $$
            DECLARE
                r RECORD;
                v_sql TEXT;
            BEGIN
                FOR r IN (
                    SELECT 
                        c.relname as table_name,
                        a.attname as column_name,
                        pg_get_serial_sequence('""' || c.relname || '""', a.attname) as seq_name
                    FROM pg_class c
                    JOIN pg_attribute a ON a.attrelid = c.oid
                    WHERE a.attidentity != '' AND c.relkind = 'r'
                ) LOOP
                    IF r.seq_name IS NOT NULL THEN
                        v_sql := format('SELECT setval(%L, GREATEST(COALESCE((SELECT MAX(%I) FROM %I), 1), 1), (SELECT MAX(%I) IS NOT NULL FROM %I));',
                                        r.seq_name, r.column_name, r.table_name, r.column_name, r.table_name);
                        EXECUTE v_sql;
                    END IF;
                END LOOP;
            END $$;";

        await using var cmd = pgConn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();
        Console.WriteLine("[SEQUENCES] All identity sequences successfully reset.");
    }

    private static readonly HashSet<string> SeedTables = new(StringComparer.OrdinalIgnoreCase)
    {
        "Achievements",
        "GymLeaders",
        "GymLeaderPets",
        "Items",
        "Pets",
        "PetEffectDefinitions",
        "CombatRulesetVersions",
        "SystemConfigurations",
        "Vocabularies",
        "VocabularySets",
        "SetVocabularies",
        "SetRewardConfigurations",
        "SetRewardPets"
    };

    private static bool IsSeedTable(string tableName) => SeedTables.Contains(tableName);

    private async Task VacuumAnalyzeAsync(NpgsqlConnection pgConn)
    {
        Console.WriteLine("\n[OPTIMIZATION] Running VACUUM ANALYZE across PostgreSQL database...");
        await using var cmd = pgConn.CreateCommand();
        cmd.CommandText = "VACUUM ANALYZE;";
        cmd.CommandTimeout = 120;
        await cmd.ExecuteNonQueryAsync();
        Console.WriteLine("[OPTIMIZATION] VACUUM ANALYZE completed.");
    }
}

public class MigrationResult
{
    public TimeSpan TotalDuration { get; set; }
    public List<TableMigrationResult> TableResults { get; set; } = new();
    public long TotalRows => TableResults.Sum(t => t.RowsMigrated);
}

public class TableMigrationResult
{
    public required string TableName { get; set; }
    public long RowsMigrated { get; set; }
    public int SanitizedNullChars { get; set; }
}

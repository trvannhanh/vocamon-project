using System;
using System.Collections.Generic;
using NpgsqlTypes;

namespace WordSoul.DataMigration;

public class ColumnMetadata
{
    public required string Name { get; set; }
    public required string SqlDataType { get; set; }
    public required string PgDataType { get; set; }
    public required string PgUdtName { get; set; }
    public bool IsNullable { get; set; }
    public bool IsCitext => PgUdtName.Equals("citext", StringComparison.OrdinalIgnoreCase);
    public bool IsDateTime => PgDataType.Contains("timestamp", StringComparison.OrdinalIgnoreCase) ||
                              SqlDataType.Contains("date", StringComparison.OrdinalIgnoreCase);
    public bool IsRowVersion => SqlDataType.Equals("timestamp", StringComparison.OrdinalIgnoreCase) ||
                                SqlDataType.Equals("rowversion", StringComparison.OrdinalIgnoreCase);

    public NpgsqlDbType NpgsqlDbType => PgUdtName.ToLowerInvariant() switch
    {
        "int4" or "integer" => NpgsqlDbType.Integer,
        "int8" or "bigint" => NpgsqlDbType.Bigint,
        "int2" or "smallint" => NpgsqlDbType.Smallint,
        "bool" or "boolean" => NpgsqlDbType.Boolean,
        "varchar" => NpgsqlDbType.Varchar,
        "text" => NpgsqlDbType.Text,
        "citext" => NpgsqlDbType.Citext,
        "timestamptz" => NpgsqlDbType.TimestampTz,
        "timestamp" => NpgsqlDbType.Timestamp,
        "uuid" => NpgsqlDbType.Uuid,
        "numeric" => NpgsqlDbType.Numeric,
        "float4" or "real" => NpgsqlDbType.Real,
        "float8" => NpgsqlDbType.Double,
        "bytea" => NpgsqlDbType.Bytea,
        "bpchar" => NpgsqlDbType.Char,
        "json" => NpgsqlDbType.Json,
        "jsonb" => NpgsqlDbType.Jsonb,
        _ => NpgsqlDbType.Text
    };
}

public class TableMetadata
{
    public required string Name { get; set; }
    public List<ColumnMetadata> Columns { get; set; } = new();
    public List<string> PrimaryKeyColumns { get; set; } = new();
    public List<string> ReferencedTables { get; set; } = new();
    public bool HasIdentity { get; set; }
}

public class ForeignKeyMetadata
{
    public required string ConstraintName { get; set; }
    public required string DependentTable { get; set; }
    public required string DependentColumn { get; set; }
    public required string ReferencedTable { get; set; }
    public required string ReferencedColumn { get; set; }
}

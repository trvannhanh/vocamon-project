using System.Text.RegularExpressions;

namespace WordSoul.Infrastructure.Persistence;

public static class SqlDialectHelper
{
    private static readonly string[] BoolColumns = ["IsActive", "IsPublic", "IsDefault"];

    public static string AdaptSql(string sqlServerSql, bool isNpgsql)
    {
        if (!isNpgsql || string.IsNullOrWhiteSpace(sqlServerSql))
            return sqlServerSql;

        var result = sqlServerSql;

        // 1. Translate boolean comparisons for PostgreSQL: [IsActive] = 1 -> "IsActive" = TRUE
        foreach (var col in BoolColumns)
        {
            result = Regex.Replace(result, $@"\[{col}\]\s*=\s*1", $"\"{col}\" = TRUE", RegexOptions.IgnoreCase);
            result = Regex.Replace(result, $@"\[{col}\]\s*=\s*0", $"\"{col}\" = FALSE", RegexOptions.IgnoreCase);
        }

        // 2. Translate SQL Server square bracket delimiters [Column] -> "Column"
        result = Regex.Replace(result, @"\[([A-Za-z0-9_]+)\]", "\"$1\"");

        return result;
    }
}

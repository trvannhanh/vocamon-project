using WordSoul.Infrastructure.Persistence;
using Xunit;

namespace WordSoul.Tests.Persistence;

public class SqlDialectHelperTests
{
    [Theory]
    [InlineData(null, false, null)]
    [InlineData("", false, "")]
    [InlineData("   ", false, "   ")]
    [InlineData("[IsActive] = 1", false, "[IsActive] = 1")]
    [InlineData("[VocabularyId] IS NOT NULL", false, "[VocabularyId] IS NOT NULL")]
    public void AdaptSql_WhenNotNpgsql_ReturnsOriginalSql(string? input, bool isNpgsql, string? expected)
    {
        var result = SqlDialectHelper.AdaptSql(input!, isNpgsql);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("[VocabularyId] IS NOT NULL", "\"VocabularyId\" IS NOT NULL")]
    [InlineData("[OperationId] IS NOT NULL", "\"OperationId\" IS NOT NULL")]
    [InlineData("[IsActive] = 1", "\"IsActive\" = TRUE")]
    [InlineData("[IsActive] = 0", "\"IsActive\" = FALSE")]
    [InlineData("[Status] = 'ACTIVE'", "\"Status\" = 'ACTIVE'")]
    [InlineData("[TierGroupCode] IS NOT NULL", "\"TierGroupCode\" IS NOT NULL")]
    [InlineData("[Type] = 0 AND [Status] IN (0, 1, 4)", "\"Type\" = 0 AND \"Status\" IN (0, 1, 4)")]
    [InlineData("[RequestedItemCount] > 0 AND [ReservedTokens] >= 0", "\"RequestedItemCount\" > 0 AND \"ReservedTokens\" >= 0")]
    [InlineData("[BestScore] >= 0 AND [BestScore] <= 100", "\"BestScore\" >= 0 AND \"BestScore\" <= 100")]
    [InlineData("[PrerequisiteGymLeaderId] IS NULL OR [PrerequisiteGymLeaderId] <> [Id]", "\"PrerequisiteGymLeaderId\" IS NULL OR \"PrerequisiteGymLeaderId\" <> \"Id\"")]
    public void AdaptSql_WhenNpgsql_TranslatesCorrectly(string sqlServerSql, string expectedNpgsqlSql)
    {
        var result = SqlDialectHelper.AdaptSql(sqlServerSql, isNpgsql: true);
        Assert.Equal(expectedNpgsqlSql, result);
    }
}

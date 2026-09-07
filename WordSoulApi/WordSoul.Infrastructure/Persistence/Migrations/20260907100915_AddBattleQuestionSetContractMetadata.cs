using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBattleQuestionSetContractMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "QuestionGradingPolicyVersion",
                table: "BattleSessions",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "QuestionSetContentVersion",
                table: "BattleSessions",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "QuestionSetContractVersion",
                table: "BattleSessions",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(
                """
                UPDATE [BattleSessions]
                SET [QuestionSetContractVersion] = 'LEGACY_UNVERIFIED',
                    [QuestionSetContentVersion] = REPLICATE('0', 64),
                    [QuestionGradingPolicyVersion] = 'LEGACY_UNVERIFIED'
                WHERE [Status] <> 0
                  AND [QuestionSetContractVersion] = '';
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_BattleSessions_QuestionSetContractBoundary",
                table: "BattleSessions",
                sql: "[Status] = 0 OR ([QuestionSetContractVersion] <> '' AND [QuestionSetContentVersion] <> '' AND [QuestionGradingPolicyVersion] <> '')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_BattleSessions_QuestionSetContractBoundary",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "QuestionGradingPolicyVersion",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "QuestionSetContentVersion",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "QuestionSetContractVersion",
                table: "BattleSessions");
        }
    }
}

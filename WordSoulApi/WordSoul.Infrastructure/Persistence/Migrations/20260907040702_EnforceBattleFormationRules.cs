using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnforceBattleFormationRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ChallengerFormationDigest",
                table: "BattleSessions",
                type: "nchar(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FormationPolicyVersion",
                table: "BattleSessions",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OpponentFormationDigest",
                table: "BattleSessions",
                type: "nchar(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChallengerFormationDigest",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "FormationPolicyVersion",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "OpponentFormationDigest",
                table: "BattleSessions");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCombatRulesetSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RulesetDigest",
                table: "BattleSessions",
                type: "nchar(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RulesetSnapshotJson",
                table: "BattleSessions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RulesetVersion",
                table: "BattleSessions",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "CombatRulesetVersions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Version = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    SnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SnapshotDigest = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ActivatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeactivatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CombatRulesetVersions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CombatRulesetVersions_IsActive",
                table: "CombatRulesetVersions",
                column: "IsActive",
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CombatRulesetVersions_Version",
                table: "CombatRulesetVersions",
                column: "Version",
                unique: true);

            const string snapshotJson = "{\"schemaVersion\":\"M08-RULESET-SNAPSHOT-1.0\",\"version\":\"v1.0.0\",\"damageFormulaVersion\":\"M08-STANDARD-MATCH-RULES-1.0\",\"turnTimeLimitMs\":10000,\"roundTransitionDelayMs\":2500,\"pveRoundCount\":10,\"pvpRoundCount\":7,\"maxCombatTurns\":20,\"baseAttack\":100,\"bossCounterAttack\":30,\"baseCriticalChance\":0.1,\"criticalMultiplier\":1.5,\"comboBonusPerPriorCorrectAnswer\":0.1,\"maximumComboBonus\":0.5}";
            const string snapshotDigest = "20d2d442fcf4cb1f58b8febae03106406246cbed062230175439f277f1df246b";

            migrationBuilder.Sql($$"""
                UPDATE [BattleSessions]
                SET [RulesetVersion] = N'v1.0.0',
                    [RulesetSnapshotJson] = N'{{snapshotJson}}',
                    [RulesetDigest] = N'{{snapshotDigest}}'
                WHERE [RulesetVersion] = N'';

                INSERT INTO [CombatRulesetVersions]
                    ([Version], [SnapshotJson], [SnapshotDigest], [IsActive], [CreatedAtUtc], [ActivatedAtUtc], [DeactivatedAtUtc], [CreatedBy])
                VALUES
                    (N'v1.0.0', N'{{snapshotJson}}', N'{{snapshotDigest}}', 1, '2026-09-05T16:40:18Z', '2026-09-05T16:40:18Z', NULL, N'SystemMigration');
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_BattleSessions_RulesetSnapshot",
                table: "BattleSessions",
                sql: "[RulesetVersion] <> N'' AND LEN([RulesetDigest]) = 64 AND ISJSON([RulesetSnapshotJson]) = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CombatRulesetVersions_Snapshot",
                table: "CombatRulesetVersions",
                sql: "[Version] <> N'' AND LEN([SnapshotDigest]) = 64 AND ISJSON([SnapshotJson]) = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_BattleSessions_RulesetSnapshot",
                table: "BattleSessions");

            migrationBuilder.DropTable(
                name: "CombatRulesetVersions");

            migrationBuilder.DropColumn(
                name: "RulesetDigest",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "RulesetSnapshotJson",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "RulesetVersion",
                table: "BattleSessions");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVersionedPetContextSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BattlePetStates_BattleSessionId",
                table: "BattlePetStates");

            migrationBuilder.AddColumn<string>(
                name: "PetEffectPolicyVersion",
                table: "LearningSessions",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PetEffectSnapshottedAtUtc",
                table: "LearningSessions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PetEffectValidUntilUtc",
                table: "LearningSessions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LevelSnapshot",
                table: "BattlePetStates",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PetIdSnapshot",
                table: "BattlePetStates",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RaritySnapshot",
                table: "BattlePetStates",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SnapshotPolicyVersion",
                table: "BattlePetStates",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SnapshottedAtUtc",
                table: "BattlePetStates",
                type: "datetime2",
                nullable: true);

            migrationBuilder.Sql(
                """
                IF EXISTS (
                    SELECT 1
                    FROM [BattlePetStates]
                    GROUP BY [BattleSessionId], [PlayerIndex], [SlotIndex]
                    HAVING COUNT(*) > 1
                )
                    THROW 51000, 'Cannot enforce unique battle pet slots: duplicate snapshots exist.', 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_BattlePetStates_BattleSessionId_PlayerIndex_SlotIndex",
                table: "BattlePetStates",
                columns: new[] { "BattleSessionId", "PlayerIndex", "SlotIndex" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BattlePetStates_BattleSessionId_PlayerIndex_SlotIndex",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "PetEffectPolicyVersion",
                table: "LearningSessions");

            migrationBuilder.DropColumn(
                name: "PetEffectSnapshottedAtUtc",
                table: "LearningSessions");

            migrationBuilder.DropColumn(
                name: "PetEffectValidUntilUtc",
                table: "LearningSessions");

            migrationBuilder.DropColumn(
                name: "LevelSnapshot",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "PetIdSnapshot",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "RaritySnapshot",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "SnapshotPolicyVersion",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "SnapshottedAtUtc",
                table: "BattlePetStates");

            migrationBuilder.CreateIndex(
                name: "IX_BattlePetStates_BattleSessionId",
                table: "BattlePetStates",
                column: "BattleSessionId");
        }
    }
}

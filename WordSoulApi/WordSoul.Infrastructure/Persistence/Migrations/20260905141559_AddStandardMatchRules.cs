using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStandardMatchRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ActivatedAtUtc",
                table: "BattleRounds",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "P1ComboCount",
                table: "BattleRounds",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "P1Critical",
                table: "BattleRounds",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<double>(
                name: "P1SpeedMultiplier",
                table: "BattleRounds",
                type: "float",
                nullable: false,
                defaultValue: 1.0);

            migrationBuilder.AddColumn<int>(
                name: "P2ComboCount",
                table: "BattleRounds",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "P2Critical",
                table: "BattleRounds",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<double>(
                name: "P2SpeedMultiplier",
                table: "BattleRounds",
                type: "float",
                nullable: false,
                defaultValue: 1.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActivatedAtUtc",
                table: "BattleRounds");

            migrationBuilder.DropColumn(
                name: "P1ComboCount",
                table: "BattleRounds");

            migrationBuilder.DropColumn(
                name: "P1Critical",
                table: "BattleRounds");

            migrationBuilder.DropColumn(
                name: "P1SpeedMultiplier",
                table: "BattleRounds");

            migrationBuilder.DropColumn(
                name: "P2ComboCount",
                table: "BattleRounds");

            migrationBuilder.DropColumn(
                name: "P2Critical",
                table: "BattleRounds");

            migrationBuilder.DropColumn(
                name: "P2SpeedMultiplier",
                table: "BattleRounds");
        }
    }
}

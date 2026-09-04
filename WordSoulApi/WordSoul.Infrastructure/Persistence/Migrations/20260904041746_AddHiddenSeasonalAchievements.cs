using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHiddenSeasonalAchievements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "HiddenHint",
                table: "Achievements",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RewardClaimUntilUtc",
                table: "Achievements",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SeasonCode",
                table: "Achievements",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Visibility",
                table: "Achievements",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Achievements_SeasonCode",
                table: "Achievements",
                column: "SeasonCode");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Achievements_SeasonCode",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "HiddenHint",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "RewardClaimUntilUtc",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "SeasonCode",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "Visibility",
                table: "Achievements");
        }
    }
}

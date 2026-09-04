using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLongTermAchievementDefinition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DefinitionVersion",
                table: "Achievements",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EffectiveFromUtc",
                table: "Achievements",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EffectiveUntilUtc",
                table: "Achievements",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LearningValue",
                table: "Achievements",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProgressUnit",
                table: "Achievements",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RewardPackageCode",
                table: "Achievements",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceEventType",
                table: "Achievements",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DefinitionVersion",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "EffectiveFromUtc",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "EffectiveUntilUtc",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "LearningValue",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "ProgressUnit",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "RewardPackageCode",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "SourceEventType",
                table: "Achievements");
        }
    }
}

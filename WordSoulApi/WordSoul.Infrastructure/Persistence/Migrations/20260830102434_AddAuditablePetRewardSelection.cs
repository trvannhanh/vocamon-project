using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditablePetRewardSelection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ConfigVersion",
                table: "SetRewardPets",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAtUtc",
                table: "SetRewardPets",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(2026, 8, 30, 10, 24, 34, DateTimeKind.Utc));

            migrationBuilder.AddColumn<string>(
                name: "PetRewardConfigDigest",
                table: "LearningSessions",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PetRewardConfigSnapshotJson",
                table: "LearningSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PetRewardConfigVersion",
                table: "LearningSessions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PetRewardPolicyVersion",
                table: "LearningSessions",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "PetRewardRoll",
                table: "LearningSessions",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PetRewardSelectedAtUtc",
                table: "LearningSessions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "PetRewardTotalWeight",
                table: "LearningSessions",
                type: "float",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConfigVersion",
                table: "SetRewardPets");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "SetRewardPets");

            migrationBuilder.DropColumn(
                name: "PetRewardConfigDigest",
                table: "LearningSessions");

            migrationBuilder.DropColumn(
                name: "PetRewardConfigSnapshotJson",
                table: "LearningSessions");

            migrationBuilder.DropColumn(
                name: "PetRewardConfigVersion",
                table: "LearningSessions");

            migrationBuilder.DropColumn(
                name: "PetRewardPolicyVersion",
                table: "LearningSessions");

            migrationBuilder.DropColumn(
                name: "PetRewardRoll",
                table: "LearningSessions");

            migrationBuilder.DropColumn(
                name: "PetRewardSelectedAtUtc",
                table: "LearningSessions");

            migrationBuilder.DropColumn(
                name: "PetRewardTotalWeight",
                table: "LearningSessions");
        }
    }
}

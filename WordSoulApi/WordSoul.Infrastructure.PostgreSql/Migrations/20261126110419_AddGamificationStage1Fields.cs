using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class AddGamificationStage1Fields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "PetHintShieldConsumed",
                table: "LearningSessions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "AchievementDispatchedAtUtc",
                table: "LearningSessionCompletedOutboxMessages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsNewPetCaught",
                table: "LearningSessionCompletedOutboxMessages",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsVocabularySetNewlyCompleted",
                table: "LearningSessionCompletedOutboxMessages",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                table: "SystemConfigurations",
                keyColumn: "Key",
                keyValue: "XpRewardNewSession",
                column: "Value",
                value: "70");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PetHintShieldConsumed",
                table: "LearningSessions");

            migrationBuilder.DropColumn(
                name: "AchievementDispatchedAtUtc",
                table: "LearningSessionCompletedOutboxMessages");

            migrationBuilder.DropColumn(
                name: "IsNewPetCaught",
                table: "LearningSessionCompletedOutboxMessages");

            migrationBuilder.DropColumn(
                name: "IsVocabularySetNewlyCompleted",
                table: "LearningSessionCompletedOutboxMessages");

            migrationBuilder.UpdateData(
                table: "SystemConfigurations",
                keyColumn: "Key",
                keyValue: "XpRewardNewSession",
                column: "Value",
                value: "20");
        }
    }
}

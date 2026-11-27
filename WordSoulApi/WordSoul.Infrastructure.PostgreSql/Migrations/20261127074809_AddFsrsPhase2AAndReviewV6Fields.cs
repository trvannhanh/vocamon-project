using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WordSoul.Infrastructure.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class AddFsrsPhase2AAndReviewV6Fields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "FsrsDifficultyAfter",
                table: "VocabularyReviewHistories",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "FsrsDifficultyBefore",
                table: "VocabularyReviewHistories",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FsrsParameterVersion",
                table: "VocabularyReviewHistories",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "FsrsPredictedRetrievability",
                table: "VocabularyReviewHistories",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FsrsRating",
                table: "VocabularyReviewHistories",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FsrsScheduledIntervalDays",
                table: "VocabularyReviewHistories",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "FsrsStabilityAfter",
                table: "VocabularyReviewHistories",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "FsrsStabilityBefore",
                table: "VocabularyReviewHistories",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Difficulty",
                table: "UserVocabularyProgresses",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastReviewedAt",
                table: "UserVocabularyProgresses",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Retrievability",
                table: "UserVocabularyProgresses",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Stability",
                table: "UserVocabularyProgresses",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "InitialQuestionType",
                table: "SessionVocabularies",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "InitialVariant",
                table: "SessionVocabularies",
                type: "integer",
                nullable: true);

            migrationBuilder.InsertData(
                table: "SystemConfigurations",
                columns: new[] { "Key", "Category", "DataType", "Description", "IsLiveEditable", "LastUpdatedAt", "LastUpdatedBy", "MaxValue", "MinValue", "Value" },
                values: new object[,]
                {
                    { "SrsDesiredRetention", "SRS", "Float", "Target FSRS recall probability for interval scheduling (0.70-0.99)", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 0.98999999999999999, 0.69999999999999996, "0.90" },
                    { "SrsFsrsShadowEnabled", "SRS", "Boolean", "Compute and log FSRS-5 shadow D/S/R metrics alongside SM-2", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "true" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "SystemConfigurations",
                keyColumn: "Key",
                keyValue: "SrsDesiredRetention");

            migrationBuilder.DeleteData(
                table: "SystemConfigurations",
                keyColumn: "Key",
                keyValue: "SrsFsrsShadowEnabled");

            migrationBuilder.DropColumn(
                name: "FsrsDifficultyAfter",
                table: "VocabularyReviewHistories");

            migrationBuilder.DropColumn(
                name: "FsrsDifficultyBefore",
                table: "VocabularyReviewHistories");

            migrationBuilder.DropColumn(
                name: "FsrsParameterVersion",
                table: "VocabularyReviewHistories");

            migrationBuilder.DropColumn(
                name: "FsrsPredictedRetrievability",
                table: "VocabularyReviewHistories");

            migrationBuilder.DropColumn(
                name: "FsrsRating",
                table: "VocabularyReviewHistories");

            migrationBuilder.DropColumn(
                name: "FsrsScheduledIntervalDays",
                table: "VocabularyReviewHistories");

            migrationBuilder.DropColumn(
                name: "FsrsStabilityAfter",
                table: "VocabularyReviewHistories");

            migrationBuilder.DropColumn(
                name: "FsrsStabilityBefore",
                table: "VocabularyReviewHistories");

            migrationBuilder.DropColumn(
                name: "Difficulty",
                table: "UserVocabularyProgresses");

            migrationBuilder.DropColumn(
                name: "LastReviewedAt",
                table: "UserVocabularyProgresses");

            migrationBuilder.DropColumn(
                name: "Retrievability",
                table: "UserVocabularyProgresses");

            migrationBuilder.DropColumn(
                name: "Stability",
                table: "UserVocabularyProgresses");

            migrationBuilder.DropColumn(
                name: "InitialQuestionType",
                table: "SessionVocabularies");

            migrationBuilder.DropColumn(
                name: "InitialVariant",
                table: "SessionVocabularies");
        }
    }
}

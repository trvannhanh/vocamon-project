using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeparatePronunciationSkillProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastPronunciationAt",
                table: "UserVocabularyProgresses");

            migrationBuilder.DropColumn(
                name: "PronunciationPerfectStreak",
                table: "UserVocabularyProgresses");

            migrationBuilder.DropColumn(
                name: "PronunciationWrongCount",
                table: "UserVocabularyProgresses");

            migrationBuilder.CreateTable(
                name: "PronunciationSkillEvidences",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AudioAttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    VocabularyId = table.Column<int>(type: "int", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TargetAccent = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AccuracyScore = table.Column<double>(type: "float", nullable: false),
                    FluencyScore = table.Column<double>(type: "float", nullable: false),
                    CompletenessScore = table.Column<double>(type: "float", nullable: false),
                    PronunciationScore = table.Column<double>(type: "float", nullable: false),
                    Classification = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ResultCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ScoreCapReason = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AssessmentPolicyVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PublicationPolicyVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ProviderVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EligibilityReasonCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ImpactDisposition = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ImpactReasonCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ImpactPolicyVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PayloadDigest = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ProcessedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronunciationSkillEvidences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PronunciationSkillEvidences_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PronunciationSkillEvidences_Vocabularies_VocabularyId",
                        column: x => x.VocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PronunciationSkillProfiles",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    VocabularyId = table.Column<int>(type: "int", nullable: false),
                    TargetAccent = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AssessmentPolicyVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ProviderVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ImpactPolicyVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TotalEvidenceCount = table.Column<int>(type: "int", nullable: false),
                    MasteredCount = table.Column<int>(type: "int", nullable: false),
                    GoodCount = table.Column<int>(type: "int", nullable: false),
                    NeedsPracticeCount = table.Column<int>(type: "int", nullable: false),
                    SubstandardCount = table.Column<int>(type: "int", nullable: false),
                    CurrentMasteredStreak = table.Column<int>(type: "int", nullable: false),
                    LastPronunciationScore = table.Column<double>(type: "float", nullable: true),
                    LastClassification = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    LastEvidenceAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastEventId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronunciationSkillProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PronunciationSkillProfiles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PronunciationSkillProfiles_Vocabularies_VocabularyId",
                        column: x => x.VocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillEvidences_AudioAttemptId",
                table: "PronunciationSkillEvidences",
                column: "AudioAttemptId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillEvidences_EventId",
                table: "PronunciationSkillEvidences",
                column: "EventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillEvidences_UserId_VocabularyId_OccurredAtUtc",
                table: "PronunciationSkillEvidences",
                columns: new[] { "UserId", "VocabularyId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillEvidences_VocabularyId",
                table: "PronunciationSkillEvidences",
                column: "VocabularyId");

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillProfiles_UserId_VocabularyId_TargetAccent_AssessmentPolicyVersion_Provider_ProviderVersion",
                table: "PronunciationSkillProfiles",
                columns: new[] { "UserId", "VocabularyId", "TargetAccent", "AssessmentPolicyVersion", "Provider", "ProviderVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillProfiles_VocabularyId",
                table: "PronunciationSkillProfiles",
                column: "VocabularyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PronunciationSkillEvidences");

            migrationBuilder.DropTable(
                name: "PronunciationSkillProfiles");

            migrationBuilder.AddColumn<DateTime>(
                name: "LastPronunciationAt",
                table: "UserVocabularyProgresses",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PronunciationPerfectStreak",
                table: "UserVocabularyProgresses",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PronunciationWrongCount",
                table: "UserVocabularyProgresses",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}

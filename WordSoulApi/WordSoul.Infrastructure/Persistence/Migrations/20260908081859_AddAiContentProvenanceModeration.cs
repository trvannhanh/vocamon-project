using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAiContentProvenanceModeration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiVocabularyContentRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestedByUserId = table.Column<int>(type: "int", nullable: false),
                    RequestItemId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Headword = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    OriginalContentJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CurrentContentJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OriginalContentSha256 = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    CurrentContentSha256 = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ContractVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModelName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModelVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PromptTemplateId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    QualityPolicyVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    GeneratedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GenerationCostTokens = table.Column<int>(type: "int", nullable: false),
                    ModerationStatus = table.Column<int>(type: "int", nullable: false),
                    CurrentRevision = table.Column<int>(type: "int", nullable: false),
                    RightsCleared = table.Column<bool>(type: "bit", nullable: false),
                    ApprovedByUserId = table.Column<int>(type: "int", nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VocabularyId = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiVocabularyContentRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AiVocabularyContentRecords_Vocabularies_VocabularyId",
                        column: x => x.VocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "AiVocabularyContentRevisions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AiVocabularyContentRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RevisionNumber = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ActorUserId = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ContentSnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ContentSha256 = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RightsCleared = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiVocabularyContentRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AiVocabularyContentRevisions_AiVocabularyContentRecords_AiVocabularyContentRecordId",
                        column: x => x.AiVocabularyContentRecordId,
                        principalTable: "AiVocabularyContentRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiVocabularyContentRecords_ModerationStatus_GeneratedAtUtc",
                table: "AiVocabularyContentRecords",
                columns: new[] { "ModerationStatus", "GeneratedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AiVocabularyContentRecords_VocabularyId",
                table: "AiVocabularyContentRecords",
                column: "VocabularyId",
                unique: true,
                filter: "[VocabularyId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AiVocabularyContentRevisions_AiVocabularyContentRecordId_RevisionNumber",
                table: "AiVocabularyContentRevisions",
                columns: new[] { "AiVocabularyContentRecordId", "RevisionNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiVocabularyContentRevisions");

            migrationBuilder.DropTable(
                name: "AiVocabularyContentRecords");
        }
    }
}

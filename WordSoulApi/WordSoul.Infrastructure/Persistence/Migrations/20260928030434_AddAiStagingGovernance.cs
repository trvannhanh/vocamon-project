using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAiStagingGovernance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ArchivedAtUtc",
                table: "AiVocabularyContentRecords",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpiresAtUtc",
                table: "AiVocabularyContentRecords",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PartOfSpeech",
                table: "AiVocabularyContentRecords",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE [AiVocabularyContentRecords]
                SET [ExpiresAtUtc] = DATEADD(day, 14, [GeneratedAtUtc]),
                    [PartOfSpeech] = COALESCE(NULLIF(JSON_VALUE([CurrentContentJson], '$.partOfSpeech'), ''), 'unknown');
                """);

            migrationBuilder.AlterColumn<DateTime>(
                name: "ExpiresAtUtc",
                table: "AiVocabularyContentRecords",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartOfSpeech",
                table: "AiVocabularyContentRecords",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "AiContentGovernanceAuditLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AiVocabularyContentRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Action = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ActorUserId = table.Column<int>(type: "int", nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AffectedRecords = table.Column<int>(type: "int", nullable: false),
                    StorageBytesReclaimed = table.Column<long>(type: "bigint", nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiContentGovernanceAuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AiContentRejectionBlocks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NormalizedHeadword = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    PartOfSpeech = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ReasonCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiContentRejectionBlocks", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiVocabularyContentRecords_ModerationStatus_ExpiresAtUtc",
                table: "AiVocabularyContentRecords",
                columns: new[] { "ModerationStatus", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AiContentGovernanceAuditLogs_Action_OccurredAtUtc",
                table: "AiContentGovernanceAuditLogs",
                columns: new[] { "Action", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AiContentRejectionBlocks_NormalizedHeadword_PartOfSpeech",
                table: "AiContentRejectionBlocks",
                columns: new[] { "NormalizedHeadword", "PartOfSpeech" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiContentGovernanceAuditLogs");

            migrationBuilder.DropTable(
                name: "AiContentRejectionBlocks");

            migrationBuilder.DropIndex(
                name: "IX_AiVocabularyContentRecords_ModerationStatus_ExpiresAtUtc",
                table: "AiVocabularyContentRecords");

            migrationBuilder.DropColumn(
                name: "ArchivedAtUtc",
                table: "AiVocabularyContentRecords");

            migrationBuilder.DropColumn(
                name: "ExpiresAtUtc",
                table: "AiVocabularyContentRecords");

            migrationBuilder.DropColumn(
                name: "PartOfSpeech",
                table: "AiVocabularyContentRecords");
        }
    }
}

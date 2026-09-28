using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAiContentCollaboration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Details",
                table: "AiContentGovernanceAuditLogs",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AiContentRebaseCommitRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AiVocabularyContentRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConflictId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BaseVersionDigest = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    TargetVersionDigest = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RebasedByUserId = table.Column<int>(type: "int", nullable: false),
                    ResolvedFieldsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CommittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiContentRebaseCommitRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AiContentRebaseCommitRecords_AiVocabularyContentRecords_AiVocabularyContentRecordId",
                        column: x => x.AiVocabularyContentRecordId,
                        principalTable: "AiVocabularyContentRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AiContentRebaseCommitRecords_Users_RebasedByUserId",
                        column: x => x.RebasedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiContentRebaseCommitRecords_AiVocabularyContentRecordId_CommittedAtUtc",
                table: "AiContentRebaseCommitRecords",
                columns: new[] { "AiVocabularyContentRecordId", "CommittedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AiContentRebaseCommitRecords_ConflictId",
                table: "AiContentRebaseCommitRecords",
                column: "ConflictId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AiContentRebaseCommitRecords_RebasedByUserId",
                table: "AiContentRebaseCommitRecords",
                column: "RebasedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiContentRebaseCommitRecords");

            migrationBuilder.DropColumn(
                name: "Details",
                table: "AiContentGovernanceAuditLogs");
        }
    }
}

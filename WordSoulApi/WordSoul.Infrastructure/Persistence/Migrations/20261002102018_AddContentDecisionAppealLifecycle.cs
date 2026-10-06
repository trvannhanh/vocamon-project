using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddContentDecisionAppealLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DecisionCategory",
                table: "AiVocabularyContentRevisions",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "OTHER");

            migrationBuilder.CreateTable(
                name: "ContentDecisionAppealEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AppealId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Action = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    PreviousState = table.Column<int>(type: "int", nullable: true),
                    ResultState = table.Column<int>(type: "int", nullable: false),
                    ActorUserId = table.Column<int>(type: "int", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    PolicyVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContentDecisionAppealEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ContentDecisionAppeals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AiVocabularyContentRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DecisionRevision = table.Column<int>(type: "int", nullable: false),
                    OwnerUserId = table.Column<int>(type: "int", nullable: false),
                    OriginalModeratorId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    RightsEvidenceId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    State = table.Column<int>(type: "int", nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AssignedReviewerId = table.Column<int>(type: "int", nullable: true),
                    EvidenceDueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResolvedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewerNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "int", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContentDecisionAppeals", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContentDecisionAppealEvents_AppealId_OccurredAtUtc",
                table: "ContentDecisionAppealEvents",
                columns: new[] { "AppealId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ContentDecisionAppealEvents_AppealId_OperationId",
                table: "ContentDecisionAppealEvents",
                columns: new[] { "AppealId", "OperationId" },
                unique: true,
                filter: "[OperationId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ContentDecisionAppeals_AiVocabularyContentRecordId_DecisionRevision",
                table: "ContentDecisionAppeals",
                columns: new[] { "AiVocabularyContentRecordId", "DecisionRevision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContentDecisionAppeals_State_SubmittedAtUtc",
                table: "ContentDecisionAppeals",
                columns: new[] { "State", "SubmittedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ContentDecisionAppealEvents");

            migrationBuilder.DropTable(
                name: "ContentDecisionAppeals");

            migrationBuilder.DropColumn(
                name: "DecisionCategory",
                table: "AiVocabularyContentRevisions");
        }
    }
}

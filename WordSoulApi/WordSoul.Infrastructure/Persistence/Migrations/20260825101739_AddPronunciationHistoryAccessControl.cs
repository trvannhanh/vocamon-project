using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPronunciationHistoryAccessControl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PronunciationHistoryAccessAudits",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ActorUserId = table.Column<int>(type: "int", nullable: false),
                    SubjectUserId = table.Column<int>(type: "int", nullable: false),
                    VocabularyId = table.Column<int>(type: "int", nullable: false),
                    GrantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActionId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PermissionId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CaseReference = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DataProfile = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    HistoryKind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PageNumber = table.Column<int>(type: "int", nullable: false),
                    PageSize = table.Column<int>(type: "int", nullable: false),
                    ReturnedCount = table.Column<int>(type: "int", nullable: false),
                    Outcome = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PreviousEventHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    EventHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronunciationHistoryAccessAudits", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PronunciationSupportAccessGrants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubjectUserId = table.Column<int>(type: "int", nullable: false),
                    VocabularyId = table.Column<int>(type: "int", nullable: false),
                    CaseReference = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronunciationSupportAccessGrants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PronunciationSupportAccessGrants_Users_SubjectUserId",
                        column: x => x.SubjectUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationHistoryAccessAudits_ActorUserId_OccurredAtUtc",
                table: "PronunciationHistoryAccessAudits",
                columns: new[] { "ActorUserId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationHistoryAccessAudits_EventHash",
                table: "PronunciationHistoryAccessAudits",
                column: "EventHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationHistoryAccessAudits_EventId",
                table: "PronunciationHistoryAccessAudits",
                column: "EventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationHistoryAccessAudits_PreviousEventHash",
                table: "PronunciationHistoryAccessAudits",
                column: "PreviousEventHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationHistoryAccessAudits_SubjectUserId_OccurredAtUtc",
                table: "PronunciationHistoryAccessAudits",
                columns: new[] { "SubjectUserId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSupportAccessGrants_SubjectUserId_VocabularyId_CaseReference_ExpiresAtUtc",
                table: "PronunciationSupportAccessGrants",
                columns: new[] { "SubjectUserId", "VocabularyId", "CaseReference", "ExpiresAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PronunciationHistoryAccessAudits");

            migrationBuilder.DropTable(
                name: "PronunciationSupportAccessGrants");
        }
    }
}

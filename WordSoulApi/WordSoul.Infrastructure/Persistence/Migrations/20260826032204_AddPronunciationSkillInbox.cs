using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPronunciationSkillInbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PronunciationSkillInboxClaims",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConsumerId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AudioAttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    DeduplicationKey = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    PayloadDigest = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ClaimedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastSeenAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DeliveryCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronunciationSkillInboxClaims", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PronunciationSkillQuarantineRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConsumerId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AudioAttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    DeduplicationKey = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    PayloadDigest = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ReasonCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FirstSeenAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastSeenAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DeliveryCount = table.Column<int>(type: "int", nullable: false),
                    LastReconciledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReconcileOutcome = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronunciationSkillQuarantineRecords", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillInboxClaims_ConsumerId_EventId",
                table: "PronunciationSkillInboxClaims",
                columns: new[] { "ConsumerId", "EventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillInboxClaims_ConsumerId_Source_AudioAttemptId_EventType",
                table: "PronunciationSkillInboxClaims",
                columns: new[] { "ConsumerId", "Source", "AudioAttemptId", "EventType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillQuarantineRecords_ConsumerId_EventId_PayloadDigest_ReasonCode",
                table: "PronunciationSkillQuarantineRecords",
                columns: new[] { "ConsumerId", "EventId", "PayloadDigest", "ReasonCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillQuarantineRecords_Status_LastSeenAtUtc",
                table: "PronunciationSkillQuarantineRecords",
                columns: new[] { "Status", "LastSeenAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PronunciationSkillInboxClaims");

            migrationBuilder.DropTable(
                name: "PronunciationSkillQuarantineRecords");
        }
    }
}

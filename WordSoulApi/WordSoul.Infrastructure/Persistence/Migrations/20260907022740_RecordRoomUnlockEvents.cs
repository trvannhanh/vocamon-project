using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecordRoomUnlockEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UnlockCriteriaVersion",
                table: "UserGymProgresses",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UnlockEventId",
                table: "UserGymProgresses",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UnlockEvidenceJson",
                table: "UserGymProgresses",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UnlockTriggerSource",
                table: "UserGymProgresses",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UnlockedAtUtc",
                table: "UserGymProgresses",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RoomUnlockedOutboxMessages",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    RoomId = table.Column<int>(type: "int", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TriggerSource = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CriteriaVersion = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DispatchedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoomUnlockedOutboxMessages", x => x.Id);
                });

            migrationBuilder.Sql(
                """
                UPDATE UserGymProgresses
                SET UnlockEventId = NEWID(),
                    UnlockedAtUtc = COALESCE(DefeatedAt, LastAttemptAt, SYSUTCDATETIME()),
                    UnlockTriggerSource = 'MIGRATION_BACKFILL',
                    UnlockCriteriaVersion = 'M08-ROOM-UNLOCK-CRITERIA-1.0',
                    UnlockEvidenceJson = CONCAT(
                        '{"backfilled":true,"userId":', UserId,
                        ',"roomId":', GymLeaderId,
                        ',"previousStatus":', Status, '}')
                WHERE Status <> 0 AND UnlockEventId IS NULL;

                INSERT INTO RoomUnlockedOutboxMessages
                    (EventId, UserId, RoomId, OccurredAtUtc, TriggerSource,
                     CriteriaVersion, PayloadJson, DispatchedAtUtc)
                SELECT UnlockEventId, UserId, GymLeaderId, UnlockedAtUtc,
                       UnlockTriggerSource, UnlockCriteriaVersion,
                       UnlockEvidenceJson, NULL
                FROM UserGymProgresses
                WHERE Status <> 0 AND UnlockEventId IS NOT NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_UserGymProgresses_UnlockEventId",
                table: "UserGymProgresses",
                column: "UnlockEventId",
                unique: true,
                filter: "[UnlockEventId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RoomUnlockedOutboxMessages_EventId",
                table: "RoomUnlockedOutboxMessages",
                column: "EventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RoomUnlockedOutboxMessages_UserId_RoomId",
                table: "RoomUnlockedOutboxMessages",
                columns: new[] { "UserId", "RoomId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RoomUnlockedOutboxMessages");

            migrationBuilder.DropIndex(
                name: "IX_UserGymProgresses_UnlockEventId",
                table: "UserGymProgresses");

            migrationBuilder.DropColumn(
                name: "UnlockCriteriaVersion",
                table: "UserGymProgresses");

            migrationBuilder.DropColumn(
                name: "UnlockEventId",
                table: "UserGymProgresses");

            migrationBuilder.DropColumn(
                name: "UnlockEvidenceJson",
                table: "UserGymProgresses");

            migrationBuilder.DropColumn(
                name: "UnlockTriggerSource",
                table: "UserGymProgresses");

            migrationBuilder.DropColumn(
                name: "UnlockedAtUtc",
                table: "UserGymProgresses");
        }
    }
}

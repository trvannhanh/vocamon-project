using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TrackPveFirstClearAndHighScore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BestStarRating",
                table: "UserGymProgresses",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ClearPolicyVersion",
                table: "UserGymProgresses",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FirstClearEventId",
                table: "UserGymProgresses",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FirstClearRewardDisposition",
                table: "UserGymProgresses",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FirstClearedAtUtc",
                table: "UserGymProgresses",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TotalClearsCount",
                table: "UserGymProgresses",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(
                """
                UPDATE [UserGymProgresses]
                SET [BestScore] =
                        CASE
                            WHEN [BestScore] < 0 THEN 0
                            WHEN [BestScore] > 100 THEN 100
                            ELSE [BestScore]
                        END;

                UPDATE [UserGymProgresses]
                SET [FirstClearedAtUtc] = [DefeatedAt],
                    [TotalClearsCount] = 1,
                    [ClearPolicyVersion] = 'M08-LEGACY-CLEAR-BACKFILL-1.0',
                    [FirstClearRewardDisposition] = 'LEGACY_CLEAR_NO_REPLAY'
                WHERE [Status] = 2;
                """);

            migrationBuilder.CreateTable(
                name: "PveRoomFirstClearedOutboxMessages",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    GymLeaderId = table.Column<int>(type: "int", nullable: false),
                    BattleSessionId = table.Column<int>(type: "int", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ScorePercent = table.Column<int>(type: "int", nullable: false),
                    StarRating = table.Column<int>(type: "int", nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    RewardDisposition = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DispatchedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PveRoomFirstClearedOutboxMessages", x => x.Id);
                    table.CheckConstraint("CK_PveRoomFirstClear_Score", "[ScorePercent] >= 0 AND [ScorePercent] <= 100");
                    table.CheckConstraint("CK_PveRoomFirstClear_Star", "[StarRating] >= 1 AND [StarRating] <= 3");
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserGymProgresses_FirstClearEventId",
                table: "UserGymProgresses",
                column: "FirstClearEventId",
                unique: true,
                filter: "[FirstClearEventId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_UserGymProgresses_BestScore",
                table: "UserGymProgresses",
                sql: "[BestScore] >= 0 AND [BestScore] <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_UserGymProgresses_BestStarRating",
                table: "UserGymProgresses",
                sql: "[BestStarRating] >= 0 AND [BestStarRating] <= 3");

            migrationBuilder.AddCheckConstraint(
                name: "CK_UserGymProgresses_FirstClearEvent",
                table: "UserGymProgresses",
                sql: "[FirstClearEventId] IS NULL OR [FirstClearedAtUtc] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_UserGymProgresses_TotalClearsCount",
                table: "UserGymProgresses",
                sql: "[TotalClearsCount] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_PveRoomFirstClearedOutboxMessages_BattleSessionId",
                table: "PveRoomFirstClearedOutboxMessages",
                column: "BattleSessionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PveRoomFirstClearedOutboxMessages_EventId",
                table: "PveRoomFirstClearedOutboxMessages",
                column: "EventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PveRoomFirstClearedOutboxMessages_UserId_GymLeaderId",
                table: "PveRoomFirstClearedOutboxMessages",
                columns: new[] { "UserId", "GymLeaderId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PveRoomFirstClearedOutboxMessages");

            migrationBuilder.DropIndex(
                name: "IX_UserGymProgresses_FirstClearEventId",
                table: "UserGymProgresses");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UserGymProgresses_BestScore",
                table: "UserGymProgresses");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UserGymProgresses_BestStarRating",
                table: "UserGymProgresses");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UserGymProgresses_FirstClearEvent",
                table: "UserGymProgresses");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UserGymProgresses_TotalClearsCount",
                table: "UserGymProgresses");

            migrationBuilder.DropColumn(
                name: "BestStarRating",
                table: "UserGymProgresses");

            migrationBuilder.DropColumn(
                name: "ClearPolicyVersion",
                table: "UserGymProgresses");

            migrationBuilder.DropColumn(
                name: "FirstClearEventId",
                table: "UserGymProgresses");

            migrationBuilder.DropColumn(
                name: "FirstClearRewardDisposition",
                table: "UserGymProgresses");

            migrationBuilder.DropColumn(
                name: "FirstClearedAtUtc",
                table: "UserGymProgresses");

            migrationBuilder.DropColumn(
                name: "TotalClearsCount",
                table: "UserGymProgresses");
        }
    }
}

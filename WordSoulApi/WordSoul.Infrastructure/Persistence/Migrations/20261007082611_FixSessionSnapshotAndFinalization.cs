using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixSessionSnapshotAndFinalization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CompletionSummaryJson",
                table: "LearningSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FinalizationConcurrencyToken",
                table: "LearningSessions",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "CorrectAnswerSnapshot",
                table: "AnswerRecords",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LearningSessionCompletedOutboxMessages",
                columns: table => new
                {
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    SessionType = table.Column<int>(type: "int", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ContractVersion = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    QuestDispatchedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GymDispatchedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveryConcurrencyToken = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningSessionCompletedOutboxMessages", x => x.EventId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LearningSessionCompletedOutboxMessages_SessionId",
                table: "LearningSessionCompletedOutboxMessages",
                column: "SessionId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LearningSessionCompletedOutboxMessages");

            migrationBuilder.DropColumn(
                name: "CompletionSummaryJson",
                table: "LearningSessions");

            migrationBuilder.DropColumn(
                name: "FinalizationConcurrencyToken",
                table: "LearningSessions");

            migrationBuilder.DropColumn(
                name: "CorrectAnswerSnapshot",
                table: "AnswerRecords");
        }
    }
}

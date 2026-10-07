using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSetMutationRuntime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ContentVersion",
                table: "VocabularySets",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateTable(
                name: "SetMutationConsumerCursors",
                columns: table => new
                {
                    VocabularySetId = table.Column<int>(type: "int", nullable: false),
                    Consumer = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ContentVersion = table.Column<long>(type: "bigint", nullable: false),
                    LastEventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SetMutationConsumerCursors", x => new { x.VocabularySetId, x.Consumer });
                });

            migrationBuilder.CreateTable(
                name: "SetMutationInboxClaims",
                columns: table => new
                {
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Consumer = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ProcessedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SetMutationInboxClaims", x => new { x.EventId, x.Consumer });
                });

            migrationBuilder.CreateTable(
                name: "SetMutationOutboxMessages",
                columns: table => new
                {
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VocabularySetId = table.Column<int>(type: "int", nullable: false),
                    ContentVersion = table.Column<long>(type: "bigint", nullable: false),
                    ContractVersion = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    MutationType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CacheInvalidatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    M03DispatchedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    M04DispatchedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveryFailureCount = table.Column<int>(type: "int", nullable: false),
                    RetryAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveryConcurrencyToken = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SetMutationOutboxMessages", x => x.EventId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SetMutationOutboxMessages_RetryAtUtc_OccurredAtUtc",
                table: "SetMutationOutboxMessages",
                columns: new[] { "RetryAtUtc", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SetMutationOutboxMessages_VocabularySetId_ContentVersion",
                table: "SetMutationOutboxMessages",
                columns: new[] { "VocabularySetId", "ContentVersion" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SetMutationConsumerCursors");

            migrationBuilder.DropTable(
                name: "SetMutationInboxClaims");

            migrationBuilder.DropTable(
                name: "SetMutationOutboxMessages");

            migrationBuilder.DropColumn(
                name: "ContentVersion",
                table: "VocabularySets");
        }
    }
}

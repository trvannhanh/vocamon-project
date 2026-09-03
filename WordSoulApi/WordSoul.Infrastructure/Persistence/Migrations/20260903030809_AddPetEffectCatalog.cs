using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPetEffectCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PetEffectDefinitions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ConsumerModule = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MinimumValue = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    MaximumValue = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ApplicationOrder = table.Column<int>(type: "int", nullable: false),
                    MissingBehavior = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MissingValue = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetEffectDefinitions", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "PetEffectDefinitions",
                columns: new[] { "Id", "ApplicationOrder", "Code", "ConsumerModule", "CreatedAtUtc", "Description", "DisplayName", "MaximumValue", "MinimumValue", "MissingBehavior", "MissingValue", "Unit", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 1, 100, "LEARNING_XP_MULTIPLIER", "M03", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Canonical definition for learning xp multiplier.", "Learning XP multiplier", 1.4m, 1m, "USE_BASELINE", 1m, "MULTIPLIER", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 2, 200, "CATCH_RATE_BONUS", "M03", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Canonical definition for catch-rate bonus.", "Catch-rate bonus", 0.2m, 0m, "NO_EFFECT", null, "RATIO_DELTA", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 3, 300, "SESSION_HINT_SHIELD", "M03", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Canonical definition for session hint shield.", "Session hint shield", 1m, 0m, "NO_EFFECT", null, "COUNT", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 4, 400, "WRONG_ANSWER_PENALTY_SHIELD", "M03", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Canonical definition for wrong-answer penalty shield.", "Wrong-answer penalty shield", 1m, 0m, "NO_EFFECT", null, "COUNT", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_PetEffectDefinitions_Code",
                table: "PetEffectDefinitions",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetEffectDefinitions_ConsumerModule_ApplicationOrder",
                table: "PetEffectDefinitions",
                columns: new[] { "ConsumerModule", "ApplicationOrder" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PetEffectDefinitions");
        }
    }
}

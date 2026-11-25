using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class AddAnswerRecordAdaptiveTelemetry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ConfusedWithWord",
                table: "AnswerRecords",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LevenshteinDistance",
                table: "AnswerRecords",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Outcome",
                table: "AnswerRecords",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Variant",
                table: "AnswerRecords",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConfusedWithWord",
                table: "AnswerRecords");

            migrationBuilder.DropColumn(
                name: "LevenshteinDistance",
                table: "AnswerRecords");

            migrationBuilder.DropColumn(
                name: "Outcome",
                table: "AnswerRecords");

            migrationBuilder.DropColumn(
                name: "Variant",
                table: "AnswerRecords");
        }
    }
}

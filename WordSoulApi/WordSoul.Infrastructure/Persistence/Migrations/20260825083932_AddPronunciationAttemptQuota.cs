using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPronunciationAttemptQuota : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "QuotaPolicyVersion",
                table: "PronunciationAttempts",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "legacy-unmetered");

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationAttempts_UserId_AttemptTime_Status",
                table: "PronunciationAttempts",
                columns: new[] { "UserId", "AttemptTime", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PronunciationAttempts_UserId_AttemptTime_Status",
                table: "PronunciationAttempts");

            migrationBuilder.DropColumn(
                name: "QuotaPolicyVersion",
                table: "PronunciationAttempts");
        }
    }
}

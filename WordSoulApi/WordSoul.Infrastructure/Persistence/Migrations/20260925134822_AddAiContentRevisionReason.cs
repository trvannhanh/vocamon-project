using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WordSoul.Infrastructure.Persistence;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(WordSoulDbContext))]
    [Migration("20260925134822_AddAiContentRevisionReason")]
    public partial class AddAiContentRevisionReason : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Reason",
                table: "AiVocabularyContentRevisions",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Reason",
                table: "AiVocabularyContentRevisions");
        }
    }
}

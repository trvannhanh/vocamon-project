using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LimitPetAcademicEffects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AppliedPetEffectsJson",
                table: "AnswerRecords",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "CatchRateAfter",
                table: "AnswerRecords",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PetEffectBoundaryPolicyVersion",
                table: "AnswerRecords",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PetEffectCompositionVersion",
                table: "AnswerRecords",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PetEffectPolicyVersion",
                table: "AnswerRecords",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AppliedPetEffectsJson",
                table: "AnswerRecords");

            migrationBuilder.DropColumn(
                name: "CatchRateAfter",
                table: "AnswerRecords");

            migrationBuilder.DropColumn(
                name: "PetEffectBoundaryPolicyVersion",
                table: "AnswerRecords");

            migrationBuilder.DropColumn(
                name: "PetEffectCompositionVersion",
                table: "AnswerRecords");

            migrationBuilder.DropColumn(
                name: "PetEffectPolicyVersion",
                table: "AnswerRecords");
        }
    }
}

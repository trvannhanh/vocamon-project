using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnforceBattlePetEffectBoundaries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PetEffectBoundaryPolicyVersion",
                table: "BattlePetStates",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PetEffectSnapshotJson",
                table: "BattlePetStates",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PetEffectBoundaryPolicyVersion",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "PetEffectSnapshotJson",
                table: "BattlePetStates");
        }
    }
}

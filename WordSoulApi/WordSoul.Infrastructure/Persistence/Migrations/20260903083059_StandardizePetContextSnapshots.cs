using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StandardizePetContextSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "PetEffectPolicyVersion",
                table: "LearningSessions",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PetEffectCompositionVersion",
                table: "LearningSessions",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PetEffectsEmergencyDisabled",
                table: "LearningSessions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PetSnapshotContractVersion",
                table: "LearningSessions",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ImageAssetVersionSnapshot",
                table: "BattlePetStates",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PetEffectCompositionVersion",
                table: "BattlePetStates",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PetEffectPolicyVersion",
                table: "BattlePetStates",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PetEffectsEmergencyDisabled",
                table: "BattlePetStates",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PetEffectCompositionVersion",
                table: "LearningSessions");

            migrationBuilder.DropColumn(
                name: "PetEffectsEmergencyDisabled",
                table: "LearningSessions");

            migrationBuilder.DropColumn(
                name: "PetSnapshotContractVersion",
                table: "LearningSessions");

            migrationBuilder.DropColumn(
                name: "ImageAssetVersionSnapshot",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "PetEffectCompositionVersion",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "PetEffectPolicyVersion",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "PetEffectsEmergencyDisabled",
                table: "BattlePetStates");

            migrationBuilder.AlterColumn<string>(
                name: "PetEffectPolicyVersion",
                table: "LearningSessions",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldNullable: true);
        }
    }
}

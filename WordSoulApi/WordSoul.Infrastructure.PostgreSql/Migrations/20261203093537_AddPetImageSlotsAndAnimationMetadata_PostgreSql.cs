using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class AddPetImageSlotsAndAnimationMetadata_PostgreSql : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PetImageAssets_PetId",
                table: "PetImageAssets");

            migrationBuilder.DropIndex(
                name: "IX_PetImageAssets_PetId_Version",
                table: "PetImageAssets");

            migrationBuilder.AddColumn<double>(
                name: "Fps",
                table: "PetImageAssets",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FrameCount",
                table: "PetImageAssets",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FrameHeight",
                table: "PetImageAssets",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FrameWidth",
                table: "PetImageAssets",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Slot",
                table: "PetImageAssets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_PetImageAssets_PetId_Slot",
                table: "PetImageAssets",
                columns: new[] { "PetId", "Slot" },
                unique: true,
                filter: "\"Status\" = 'ACTIVE'");

            migrationBuilder.CreateIndex(
                name: "IX_PetImageAssets_PetId_Slot_Version",
                table: "PetImageAssets",
                columns: new[] { "PetId", "Slot", "Version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PetImageAssets_PetId_Slot",
                table: "PetImageAssets");

            migrationBuilder.DropIndex(
                name: "IX_PetImageAssets_PetId_Slot_Version",
                table: "PetImageAssets");

            migrationBuilder.DropColumn(
                name: "Fps",
                table: "PetImageAssets");

            migrationBuilder.DropColumn(
                name: "FrameCount",
                table: "PetImageAssets");

            migrationBuilder.DropColumn(
                name: "FrameHeight",
                table: "PetImageAssets");

            migrationBuilder.DropColumn(
                name: "FrameWidth",
                table: "PetImageAssets");

            migrationBuilder.DropColumn(
                name: "Slot",
                table: "PetImageAssets");

            migrationBuilder.CreateIndex(
                name: "IX_PetImageAssets_PetId",
                table: "PetImageAssets",
                column: "PetId",
                unique: true,
                filter: "\"Status\" = 'ACTIVE'");

            migrationBuilder.CreateIndex(
                name: "IX_PetImageAssets_PetId_Version",
                table: "PetImageAssets",
                columns: new[] { "PetId", "Version" },
                unique: true);
        }
    }
}

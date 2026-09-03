using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class VersionPetEffectCatalogReleases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PetEffectDefinitions_Code",
                table: "PetEffectDefinitions");

            migrationBuilder.DropIndex(
                name: "IX_PetEffectDefinitions_ConsumerModule_ApplicationOrder",
                table: "PetEffectDefinitions");

            migrationBuilder.AddColumn<int>(
                name: "CatalogReleaseId",
                table: "PetEffectDefinitions",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "PetEffectCatalogReleases",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Version = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EffectiveUntilUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsEmergencyDisabled = table.Column<bool>(type: "bit", nullable: false),
                    EmergencyDisabledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EmergencyDisabledByUserId = table.Column<int>(type: "int", nullable: true),
                    EmergencyDisableReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetEffectCatalogReleases", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "PetEffectCatalogReleases",
                columns: new[] { "Id", "CreatedAtUtc", "EffectiveFromUtc", "EffectiveUntilUtc", "EmergencyDisableReason", "EmergencyDisabledAtUtc", "EmergencyDisabledByUserId", "IsEmergencyDisabled", "Version" },
                values: new object[] { 1, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, null, false, "PET-EFFECTS-1.0.0" });

            migrationBuilder.UpdateData(
                table: "PetEffectDefinitions",
                keyColumn: "Id",
                keyValue: 1,
                column: "CatalogReleaseId",
                value: 1);

            migrationBuilder.UpdateData(
                table: "PetEffectDefinitions",
                keyColumn: "Id",
                keyValue: 2,
                column: "CatalogReleaseId",
                value: 1);

            migrationBuilder.UpdateData(
                table: "PetEffectDefinitions",
                keyColumn: "Id",
                keyValue: 3,
                column: "CatalogReleaseId",
                value: 1);

            migrationBuilder.UpdateData(
                table: "PetEffectDefinitions",
                keyColumn: "Id",
                keyValue: 4,
                column: "CatalogReleaseId",
                value: 1);

            migrationBuilder.CreateIndex(
                name: "IX_PetEffectDefinitions_CatalogReleaseId_Code",
                table: "PetEffectDefinitions",
                columns: new[] { "CatalogReleaseId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetEffectDefinitions_CatalogReleaseId_ConsumerModule_ApplicationOrder",
                table: "PetEffectDefinitions",
                columns: new[] { "CatalogReleaseId", "ConsumerModule", "ApplicationOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetEffectCatalogReleases_EffectiveFromUtc",
                table: "PetEffectCatalogReleases",
                column: "EffectiveFromUtc",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetEffectCatalogReleases_Version",
                table: "PetEffectCatalogReleases",
                column: "Version",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_PetEffectDefinitions_PetEffectCatalogReleases_CatalogReleaseId",
                table: "PetEffectDefinitions",
                column: "CatalogReleaseId",
                principalTable: "PetEffectCatalogReleases",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PetEffectDefinitions_PetEffectCatalogReleases_CatalogReleaseId",
                table: "PetEffectDefinitions");

            migrationBuilder.DropTable(
                name: "PetEffectCatalogReleases");

            migrationBuilder.DropIndex(
                name: "IX_PetEffectDefinitions_CatalogReleaseId_Code",
                table: "PetEffectDefinitions");

            migrationBuilder.DropIndex(
                name: "IX_PetEffectDefinitions_CatalogReleaseId_ConsumerModule_ApplicationOrder",
                table: "PetEffectDefinitions");

            migrationBuilder.DropColumn(
                name: "CatalogReleaseId",
                table: "PetEffectDefinitions");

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
    }
}

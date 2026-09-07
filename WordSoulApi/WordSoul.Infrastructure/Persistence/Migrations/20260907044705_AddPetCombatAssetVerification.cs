using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPetCombatAssetVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AssetStatus",
                table: "UserOwnedPets",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "AssetVersion",
                table: "UserOwnedPets",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<DateTime>(
                name: "CombatEligibleUntilUtc",
                table: "UserOwnedPets",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_UserOwnedPets_AssetVersion",
                table: "UserOwnedPets",
                sql: "[AssetVersion] >= 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_UserOwnedPets_AssetVersion",
                table: "UserOwnedPets");

            migrationBuilder.DropColumn(
                name: "AssetStatus",
                table: "UserOwnedPets");

            migrationBuilder.DropColumn(
                name: "AssetVersion",
                table: "UserOwnedPets");

            migrationBuilder.DropColumn(
                name: "CombatEligibleUntilUtc",
                table: "UserOwnedPets");
        }
    }
}

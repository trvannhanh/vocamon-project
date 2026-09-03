using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GovernPetEffectBalanceChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApprovalNote",
                table: "PetEffectCatalogReleases",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAtUtc",
                table: "PetEffectCatalogReleases",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ApprovedByUserId",
                table: "PetEffectCatalogReleases",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssetMutationPolicy",
                table: "PetEffectCatalogReleases",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BalanceSimulationDecision",
                table: "PetEffectCatalogReleases",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BalanceSimulationFingerprint",
                table: "PetEffectCatalogReleases",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BalanceSimulationPolicyVersion",
                table: "PetEffectCatalogReleases",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GovernanceContractVersion",
                table: "PetEffectCatalogReleases",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "PetEffectCatalogReleases",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ApprovalNote", "ApprovedAtUtc", "ApprovedByUserId", "AssetMutationPolicy", "BalanceSimulationDecision", "BalanceSimulationFingerprint", "BalanceSimulationPolicyVersion", "GovernanceContractVersion" },
                values: new object[] { null, null, null, null, null, null, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApprovalNote",
                table: "PetEffectCatalogReleases");

            migrationBuilder.DropColumn(
                name: "ApprovedAtUtc",
                table: "PetEffectCatalogReleases");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                table: "PetEffectCatalogReleases");

            migrationBuilder.DropColumn(
                name: "AssetMutationPolicy",
                table: "PetEffectCatalogReleases");

            migrationBuilder.DropColumn(
                name: "BalanceSimulationDecision",
                table: "PetEffectCatalogReleases");

            migrationBuilder.DropColumn(
                name: "BalanceSimulationFingerprint",
                table: "PetEffectCatalogReleases");

            migrationBuilder.DropColumn(
                name: "BalanceSimulationPolicyVersion",
                table: "PetEffectCatalogReleases");

            migrationBuilder.DropColumn(
                name: "GovernanceContractVersion",
                table: "PetEffectCatalogReleases");
        }
    }
}

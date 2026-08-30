using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPetDuplicatePolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "StarLevel",
                table: "UserOwnedPets",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "StarProgress",
                table: "UserOwnedPets",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "PetDuplicateClaims",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcquisitionOperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    PetId = table.Column<int>(type: "int", nullable: false),
                    UserOwnedPetId = table.Column<int>(type: "int", nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    RaritySnapshot = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StarLevelSnapshot = table.Column<int>(type: "int", nullable: false),
                    StarUnits = table.Column<int>(type: "int", nullable: false),
                    GrowthMaterialAmount = table.Column<int>(type: "int", nullable: false),
                    State = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ResolutionOperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ResolutionAction = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResolvedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetDuplicateClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PetDuplicateClaims_PetAcquisitionOperations_AcquisitionOperationId",
                        column: x => x.AcquisitionOperationId,
                        principalTable: "PetAcquisitionOperations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PetDuplicateClaims_UserOwnedPets_UserOwnedPetId",
                        column: x => x.UserOwnedPetId,
                        principalTable: "UserOwnedPets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PetGrowthMaterialBalances",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetGrowthMaterialBalances", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_PetGrowthMaterialBalances_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OwnedPetVariants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserOwnedPetId = table.Column<int>(type: "int", nullable: false),
                    ClaimId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VariantNumber = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OwnedPetVariants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OwnedPetVariants_PetDuplicateClaims_ClaimId",
                        column: x => x.ClaimId,
                        principalTable: "PetDuplicateClaims",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OwnedPetVariants_UserOwnedPets_UserOwnedPetId",
                        column: x => x.UserOwnedPetId,
                        principalTable: "UserOwnedPets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PetDuplicateLedgerEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResolutionOperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    PetId = table.Column<int>(type: "int", nullable: false),
                    RequestFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Action = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    UnitCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Amount = table.Column<int>(type: "int", nullable: false),
                    BeforeValue = table.Column<int>(type: "int", nullable: false),
                    AfterValue = table.Column<int>(type: "int", nullable: false),
                    StarLevelBefore = table.Column<int>(type: "int", nullable: true),
                    StarLevelAfter = table.Column<int>(type: "int", nullable: true),
                    PolicyVersion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetDuplicateLedgerEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PetDuplicateLedgerEntries_PetDuplicateClaims_ClaimId",
                        column: x => x.ClaimId,
                        principalTable: "PetDuplicateClaims",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OwnedPetVariants_ClaimId",
                table: "OwnedPetVariants",
                column: "ClaimId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OwnedPetVariants_UserOwnedPetId_VariantNumber",
                table: "OwnedPetVariants",
                columns: new[] { "UserOwnedPetId", "VariantNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetDuplicateClaims_AcquisitionOperationId",
                table: "PetDuplicateClaims",
                column: "AcquisitionOperationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetDuplicateClaims_UserId_State_CreatedAtUtc",
                table: "PetDuplicateClaims",
                columns: new[] { "UserId", "State", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PetDuplicateClaims_UserOwnedPetId",
                table: "PetDuplicateClaims",
                column: "UserOwnedPetId");

            migrationBuilder.CreateIndex(
                name: "IX_PetDuplicateLedgerEntries_ClaimId",
                table: "PetDuplicateLedgerEntries",
                column: "ClaimId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetDuplicateLedgerEntries_ResolutionOperationId",
                table: "PetDuplicateLedgerEntries",
                column: "ResolutionOperationId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OwnedPetVariants");

            migrationBuilder.DropTable(
                name: "PetDuplicateLedgerEntries");

            migrationBuilder.DropTable(
                name: "PetGrowthMaterialBalances");

            migrationBuilder.DropTable(
                name: "PetDuplicateClaims");

            migrationBuilder.DropColumn(
                name: "StarLevel",
                table: "UserOwnedPets");

            migrationBuilder.DropColumn(
                name: "StarProgress",
                table: "UserOwnedPets");
        }
    }
}

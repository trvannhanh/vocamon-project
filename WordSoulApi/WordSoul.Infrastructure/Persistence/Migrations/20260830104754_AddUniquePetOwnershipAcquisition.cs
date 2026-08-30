using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUniquePetOwnershipAcquisition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserOwnedPets_UserId",
                table: "UserOwnedPets");

            migrationBuilder.AddColumn<Guid>(
                name: "AcquisitionOperationId",
                table: "UserOwnedPets",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AcquisitionReferenceId",
                table: "UserOwnedPets",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AcquisitionSource",
                table: "UserOwnedPets",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "LEGACY");

            migrationBuilder.AddColumn<int>(
                name: "InitialExperience",
                table: "UserOwnedPets",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "InitialLevel",
                table: "UserOwnedPets",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "PetAcquisitionOperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    PetId = table.Column<int>(type: "int", nullable: false),
                    SourceModule = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ReferenceEventId = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    RequestFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    OutcomeCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    UserOwnedPetId = table.Column<int>(type: "int", nullable: true),
                    InitialLevel = table.Column<int>(type: "int", nullable: false),
                    InitialExperience = table.Column<int>(type: "int", nullable: false),
                    InitialActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetAcquisitionOperations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PetAcquisitionOperations_UserOwnedPets_UserOwnedPetId",
                        column: x => x.UserOwnedPetId,
                        principalTable: "UserOwnedPets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.Sql("""
                IF EXISTS (
                    SELECT 1
                    FROM [UserOwnedPets]
                    GROUP BY [UserId], [PetId]
                    HAVING COUNT(*) > 1
                )
                    THROW 51000, 'Duplicate UserOwnedPets must be reconciled before applying the unique ownership constraint.', 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_UserOwnedPets_UserId_PetId",
                table: "UserOwnedPets",
                columns: new[] { "UserId", "PetId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetAcquisitionOperations_SourceModule_ReferenceEventId",
                table: "PetAcquisitionOperations",
                columns: new[] { "SourceModule", "ReferenceEventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetAcquisitionOperations_UserOwnedPetId",
                table: "PetAcquisitionOperations",
                column: "UserOwnedPetId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PetAcquisitionOperations");

            migrationBuilder.DropIndex(
                name: "IX_UserOwnedPets_UserId_PetId",
                table: "UserOwnedPets");

            migrationBuilder.DropColumn(
                name: "AcquisitionOperationId",
                table: "UserOwnedPets");

            migrationBuilder.DropColumn(
                name: "AcquisitionReferenceId",
                table: "UserOwnedPets");

            migrationBuilder.DropColumn(
                name: "AcquisitionSource",
                table: "UserOwnedPets");

            migrationBuilder.DropColumn(
                name: "InitialExperience",
                table: "UserOwnedPets");

            migrationBuilder.DropColumn(
                name: "InitialLevel",
                table: "UserOwnedPets");

            migrationBuilder.CreateIndex(
                name: "IX_UserOwnedPets_UserId",
                table: "UserOwnedPets",
                column: "UserId");
        }
    }
}

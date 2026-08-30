using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAtomicActivePetSelection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PetActiveSelectionOperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    UserOwnedPetId = table.Column<int>(type: "int", nullable: false),
                    PetIdSnapshot = table.Column<int>(type: "int", nullable: false),
                    PreviousUserOwnedPetId = table.Column<int>(type: "int", nullable: true),
                    PreviousPetIdSnapshot = table.Column<int>(type: "int", nullable: true),
                    Changed = table.Column<bool>(type: "bit", nullable: false),
                    RequestFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetActiveSelectionOperations", x => x.Id);
                });

            migrationBuilder.Sql(
                """
                IF EXISTS (
                    SELECT 1
                    FROM [UserOwnedPets]
                    WHERE [IsActive] = 1
                    GROUP BY [UserId]
                    HAVING COUNT(*) > 1)
                BEGIN
                    THROW 51025, 'M06-T025: multiple active pets detected; reconcile legacy ownership state before applying this migration.', 1;
                END
                """);

            migrationBuilder.CreateIndex(
                name: "IX_UserOwnedPets_UserId",
                table: "UserOwnedPets",
                column: "UserId",
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_PetActiveSelectionOperations_UserId_CompletedAtUtc",
                table: "PetActiveSelectionOperations",
                columns: new[] { "UserId", "CompletedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PetActiveSelectionOperations");

            migrationBuilder.DropIndex(
                name: "IX_UserOwnedPets_UserId",
                table: "UserOwnedPets");
        }
    }
}

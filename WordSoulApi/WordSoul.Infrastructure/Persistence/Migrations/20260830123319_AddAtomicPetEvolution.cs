using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAtomicPetEvolution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserItems_UserId",
                table: "UserItems");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "UserItems",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateTable(
                name: "PetEvolutionOperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    UserOwnedPetId = table.Column<int>(type: "int", nullable: false),
                    FromPetId = table.Column<int>(type: "int", nullable: false),
                    ToPetId = table.Column<int>(type: "int", nullable: false),
                    EvolutionItemId = table.Column<int>(type: "int", nullable: false),
                    MaterialQuantity = table.Column<int>(type: "int", nullable: false),
                    MaterialBefore = table.Column<int>(type: "int", nullable: false),
                    MaterialAfter = table.Column<int>(type: "int", nullable: false),
                    LevelSnapshot = table.Column<int>(type: "int", nullable: false),
                    ExperienceSnapshot = table.Column<int>(type: "int", nullable: false),
                    LifetimeExperienceSnapshot = table.Column<long>(type: "bigint", nullable: false),
                    PreviewDigest = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    RequestFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetEvolutionOperations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PetEvolutionOperations_UserOwnedPets_UserOwnedPetId",
                        column: x => x.UserOwnedPetId,
                        principalTable: "UserOwnedPets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql(
                """
                IF EXISTS (
                    SELECT 1
                    FROM [UserItems]
                    GROUP BY [UserId], [ItemId]
                    HAVING COUNT(*) > 1
                )
                    THROW 51000, 'Cannot enforce unique user item inventory: duplicate rows exist.', 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_UserItems_UserId_ItemId",
                table: "UserItems",
                columns: new[] { "UserId", "ItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetEvolutionOperations_UserOwnedPetId_CompletedAtUtc",
                table: "PetEvolutionOperations",
                columns: new[] { "UserOwnedPetId", "CompletedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PetEvolutionOperations");

            migrationBuilder.DropIndex(
                name: "IX_UserItems_UserId_ItemId",
                table: "UserItems");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "UserItems");

            migrationBuilder.CreateIndex(
                name: "IX_UserItems_UserId",
                table: "UserItems",
                column: "UserId");
        }
    }
}

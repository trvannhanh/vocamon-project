using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVersionedPetExperienceLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LevelPolicyVersion",
                table: "UserOwnedPets",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "M06-PET-LEVEL-1.0");

            migrationBuilder.AddColumn<long>(
                name: "LifetimeExperience",
                table: "UserOwnedPets",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            // Preserve the legacy projection without recalculating or reducing an achieved level.
            migrationBuilder.Sql(
                "UPDATE [UserOwnedPets] SET [LifetimeExperience] = " +
                "(CAST(CASE WHEN [Level] > 1 THEN [Level] - 1 ELSE 0 END AS bigint) * 100) + [Experience]");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "UserOwnedPets",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateTable(
                name: "PetExperienceLedgerEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    UserOwnedPetId = table.Column<int>(type: "int", nullable: false),
                    PetIdSnapshot = table.Column<int>(type: "int", nullable: false),
                    SourceModule = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ReferenceEventId = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    RequestFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ExperienceAwarded = table.Column<int>(type: "int", nullable: false),
                    LevelBefore = table.Column<int>(type: "int", nullable: false),
                    LevelAfter = table.Column<int>(type: "int", nullable: false),
                    ExperienceBefore = table.Column<int>(type: "int", nullable: false),
                    ExperienceAfter = table.Column<int>(type: "int", nullable: false),
                    LifetimeExperienceBefore = table.Column<long>(type: "bigint", nullable: false),
                    LifetimeExperienceAfter = table.Column<long>(type: "bigint", nullable: false),
                    NextLevelExperienceRequired = table.Column<int>(type: "int", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetExperienceLedgerEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PetExperienceLedgerEntries_UserOwnedPets_UserOwnedPetId",
                        column: x => x.UserOwnedPetId,
                        principalTable: "UserOwnedPets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PetExperienceLedgerEntries_SourceModule_ReferenceEventId",
                table: "PetExperienceLedgerEntries",
                columns: new[] { "SourceModule", "ReferenceEventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetExperienceLedgerEntries_UserOwnedPetId_CreatedAtUtc",
                table: "PetExperienceLedgerEntries",
                columns: new[] { "UserOwnedPetId", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PetExperienceLedgerEntries");

            migrationBuilder.DropColumn(
                name: "LevelPolicyVersion",
                table: "UserOwnedPets");

            migrationBuilder.DropColumn(
                name: "LifetimeExperience",
                table: "UserOwnedPets");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "UserOwnedPets");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVersionedPetCollectionPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CollectionPosition",
                table: "UserOwnedPets",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(
                """
                ;WITH [RankedCollection] AS (
                    SELECT [Id],
                           ROW_NUMBER() OVER (
                               PARTITION BY [UserId]
                               ORDER BY [AcquiredAt], [Id]) - 1 AS [Position]
                    FROM [UserOwnedPets]
                )
                UPDATE [Owned]
                SET [CollectionPosition] = [Ranked].[Position]
                FROM [UserOwnedPets] AS [Owned]
                INNER JOIN [RankedCollection] AS [Ranked] ON [Owned].[Id] = [Ranked].[Id];
                """);

            migrationBuilder.CreateTable(
                name: "PetCollectionStates",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetCollectionStates", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_PetCollectionStates_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PetCollectionStates");

            migrationBuilder.DropColumn(
                name: "CollectionPosition",
                table: "UserOwnedPets");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPetImageLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ImageAssetVersion",
                table: "Pets",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ImageAttribution",
                table: "Pets",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageLicense",
                table: "Pets",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImagePublicId",
                table: "Pets",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ImageRightsCleared",
                table: "Pets",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ImageSource",
                table: "Pets",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ImageUpdatedAtUtc",
                table: "Pets",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PetImageAssets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PetId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    StoragePublicId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Source = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    License = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Attribution = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    RightsCleared = table.Column<bool>(type: "bit", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SupersededAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetImageAssets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PetImageAssets_Pets_PetId",
                        column: x => x.PetId,
                        principalTable: "Pets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PetImageAssets_PetId",
                table: "PetImageAssets",
                column: "PetId",
                unique: true,
                filter: "[Status] = 'ACTIVE'");

            migrationBuilder.CreateIndex(
                name: "IX_PetImageAssets_PetId_Version",
                table: "PetImageAssets",
                columns: new[] { "PetId", "Version" },
                unique: true);

            migrationBuilder.Sql("""
                UPDATE [Pets]
                SET [ImageUrl] = CASE WHEN [ImageUrl] IS NULL OR LTRIM(RTRIM([ImageUrl])) = ''
                                      THEN '/assets/pet-default.svg' ELSE [ImageUrl] END,
                    [ImageAssetVersion] = 1,
                    [ImageSource] = CASE WHEN [ImageUrl] IS NULL OR LTRIM(RTRIM([ImageUrl])) = ''
                                         THEN 'SYSTEM_DEFAULT' ELSE 'LEGACY_UNKNOWN' END,
                    [ImageLicense] = CASE WHEN [ImageUrl] IS NULL OR LTRIM(RTRIM([ImageUrl])) = ''
                                          THEN 'WORDSOUL_INTERNAL' ELSE 'UNKNOWN' END,
                    [ImageAttribution] = CASE WHEN [ImageUrl] IS NULL OR LTRIM(RTRIM([ImageUrl])) = ''
                                              THEN 'WordSoul' ELSE 'Unknown' END,
                    [ImageRightsCleared] = CASE WHEN [ImageUrl] IS NULL OR LTRIM(RTRIM([ImageUrl])) = ''
                                                THEN 1 ELSE 0 END,
                    [ImageUpdatedAtUtc] = [CreatedAt];

                INSERT INTO [PetImageAssets]
                    ([Id], [PetId], [Version], [Url], [StoragePublicId], [Source], [License],
                     [Attribution], [RightsCleared], [ContentType], [SizeBytes], [Sha256], [Status],
                     [CreatedAtUtc], [SupersededAtUtc])
                SELECT NEWID(), [Id], 1, [ImageUrl], NULL, [ImageSource], [ImageLicense],
                       [ImageAttribution], [ImageRightsCleared], NULL, NULL, NULL, 'ACTIVE',
                       [ImageUpdatedAtUtc], NULL
                FROM [Pets];
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PetImageAssets");

            migrationBuilder.DropColumn(
                name: "ImageAssetVersion",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "ImageAttribution",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "ImageLicense",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "ImagePublicId",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "ImageRightsCleared",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "ImageSource",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "ImageUpdatedAtUtc",
                table: "Pets");
        }
    }
}

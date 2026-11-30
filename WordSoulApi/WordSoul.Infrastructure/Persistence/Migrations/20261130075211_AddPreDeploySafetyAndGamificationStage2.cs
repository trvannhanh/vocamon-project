using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPreDeploySafetyAndGamificationStage2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "StreakFreezeCount",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<double>(
                name: "PityCatchBonus",
                table: "LearningSessions",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.CreateTable(
                name: "PetGrowthMaterialLedgerEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    SourceModule = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ReferenceEventId = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ReasonCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DeltaAmount = table.Column<int>(type: "int", nullable: false),
                    BalanceBefore = table.Column<int>(type: "int", nullable: false),
                    BalanceAfter = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetGrowthMaterialLedgerEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PetGrowthMaterialLedgerEntries_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserStreakFreezeHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    FrozenVietnamDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CostGrowthMaterial = table.Column<int>(type: "int", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserStreakFreezeHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserStreakFreezeHistories_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "SystemConfigurations",
                columns: new[] { "Key", "Category", "DataType", "Description", "IsLiveEditable", "LastUpdatedAt", "LastUpdatedBy", "MaxValue", "MinValue", "Value" },
                values: new object[,]
                {
                    { "MaxStreakFreezes", "GAME_BALANCE", "Integer", "Maximum Streak Freeze charges held per user", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 5.0, 1.0, "2" },
                    { "StreakFreezeCostGrowthMaterial", "GAME_BALANCE", "Integer", "Growth Material required to equip one Streak Freeze charge", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 500.0, 5.0, "30" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_PetGrowthMaterialLedgerEntries_SourceModule_ReferenceEventId",
                table: "PetGrowthMaterialLedgerEntries",
                columns: new[] { "SourceModule", "ReferenceEventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetGrowthMaterialLedgerEntries_UserId_CreatedAtUtc",
                table: "PetGrowthMaterialLedgerEntries",
                columns: new[] { "UserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_UserStreakFreezeHistories_UserId_FrozenVietnamDate",
                table: "UserStreakFreezeHistories",
                columns: new[] { "UserId", "FrozenVietnamDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PetGrowthMaterialLedgerEntries");

            migrationBuilder.DropTable(
                name: "UserStreakFreezeHistories");

            migrationBuilder.DeleteData(
                table: "SystemConfigurations",
                keyColumn: "Key",
                keyValue: "MaxStreakFreezes");

            migrationBuilder.DeleteData(
                table: "SystemConfigurations",
                keyColumn: "Key",
                keyValue: "StreakFreezeCostGrowthMaterial");

            migrationBuilder.DropColumn(
                name: "StreakFreezeCount",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "PityCatchBonus",
                table: "LearningSessions");
        }
    }
}

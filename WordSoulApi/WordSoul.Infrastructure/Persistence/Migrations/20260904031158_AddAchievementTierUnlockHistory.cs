using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAchievementTierUnlockHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserAchievements_UserId",
                table: "UserAchievements");

            migrationBuilder.AddColumn<string>(
                name: "TierGroupCode",
                table: "Achievements",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TierOrder",
                table: "Achievements",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "AchievementUnlockRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserAchievementId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    AchievementId = table.Column<int>(type: "int", nullable: false),
                    ProgressValueAtUnlock = table.Column<int>(type: "int", nullable: false),
                    UnlockedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AchievementUnlockRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AchievementUnlockRecords_UserAchievements_UserAchievementId",
                        column: x => x.UserAchievementId,
                        principalTable: "UserAchievements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserAchievements_UserId_AchievementId",
                table: "UserAchievements",
                columns: new[] { "UserId", "AchievementId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Achievements_ConditionType_TierGroupCode_TierOrder",
                table: "Achievements",
                columns: new[] { "ConditionType", "TierGroupCode", "TierOrder" },
                unique: true,
                filter: "[TierGroupCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AchievementUnlockRecords_UserAchievementId",
                table: "AchievementUnlockRecords",
                column: "UserAchievementId");

            migrationBuilder.CreateIndex(
                name: "IX_AchievementUnlockRecords_UserId_AchievementId",
                table: "AchievementUnlockRecords",
                columns: new[] { "UserId", "AchievementId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AchievementUnlockRecords");

            migrationBuilder.DropIndex(
                name: "IX_UserAchievements_UserId_AchievementId",
                table: "UserAchievements");

            migrationBuilder.DropIndex(
                name: "IX_Achievements_ConditionType_TierGroupCode_TierOrder",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "TierGroupCode",
                table: "Achievements");

            migrationBuilder.DropColumn(
                name: "TierOrder",
                table: "Achievements");

            migrationBuilder.CreateIndex(
                name: "IX_UserAchievements_UserId",
                table: "UserAchievements",
                column: "UserId");
        }
    }
}

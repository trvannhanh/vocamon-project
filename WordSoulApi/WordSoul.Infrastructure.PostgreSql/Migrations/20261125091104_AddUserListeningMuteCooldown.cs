using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class AddUserListeningMuteCooldown : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ListeningMutedUntilUtc",
                table: "Users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.InsertData(
                table: "SystemConfigurations",
                columns: new[] { "Key", "Category", "DataType", "Description", "IsLiveEditable", "LastUpdatedAt", "LastUpdatedBy", "MaxValue", "MinValue", "Value" },
                values: new object[] { "ListeningMuteCooldownMinutes", "LEARNING", "Integer", "Cooldown duration in minutes when a user temporarily disables listening questions", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 1440.0, 1.0, "30" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "SystemConfigurations",
                keyColumn: "Key",
                keyValue: "ListeningMuteCooldownMinutes");

            migrationBuilder.DropColumn(
                name: "ListeningMutedUntilUtc",
                table: "Users");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnforceRoomDependencyGraph : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "GymLeaders",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateIndex(
                name: "IX_GymLeaders_IsActive_GymOrder",
                table: "GymLeaders",
                columns: new[] { "IsActive", "GymOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_GymLeaders_IsActive_GymOrder",
                table: "GymLeaders");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "GymLeaders");
        }
    }
}

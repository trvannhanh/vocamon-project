using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRewardMutationAuditDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ConfirmHighImpactChange",
                table: "SetRewardConfigurationMutations",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<double>(
                name: "PreviousDropRate",
                table: "SetRewardConfigurationMutations",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ResultDropRate",
                table: "SetRewardConfigurationMutations",
                type: "float",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConfirmHighImpactChange",
                table: "SetRewardConfigurationMutations");

            migrationBuilder.DropColumn(
                name: "PreviousDropRate",
                table: "SetRewardConfigurationMutations");

            migrationBuilder.DropColumn(
                name: "ResultDropRate",
                table: "SetRewardConfigurationMutations");
        }
    }
}

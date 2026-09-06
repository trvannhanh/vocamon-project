using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRoomUnlockCriteria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PrerequisiteGymLeaderId",
                table: "GymLeaders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RequiredLevel",
                table: "GymLeaders",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "RequiredSrsMasteredWords",
                table: "GymLeaders",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "UnlockCriteriaVersion",
                table: "GymLeaders",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "M08-ROOM-UNLOCK-CRITERIA-1.0");

            migrationBuilder.Sql(
                """
                UPDATE currentRoom
                SET RequiredLevel = CASE
                        WHEN currentRoom.GymOrder = 1 THEN 1
                        ELSE 1 + (CASE WHEN currentRoom.XpThreshold < 0 THEN 0 ELSE currentRoom.XpThreshold END / 100)
                    END,
                    RequiredSrsMasteredWords = CASE
                        WHEN currentRoom.GymOrder = 1 THEN 0
                        ELSE CASE WHEN currentRoom.VocabThreshold < 0 THEN 0 ELSE currentRoom.VocabThreshold END
                    END,
                    PrerequisiteGymLeaderId = previousRoom.Id,
                    UnlockCriteriaVersion = 'M08-ROOM-UNLOCK-CRITERIA-1.0'
                FROM GymLeaders AS currentRoom
                LEFT JOIN GymLeaders AS previousRoom
                    ON previousRoom.GymOrder = currentRoom.GymOrder - 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_GymLeaders_PrerequisiteGymLeaderId",
                table: "GymLeaders",
                column: "PrerequisiteGymLeaderId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GymLeaders_NoSelfPrerequisite",
                table: "GymLeaders",
                sql: "[PrerequisiteGymLeaderId] IS NULL OR [PrerequisiteGymLeaderId] <> [Id]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GymLeaders_RequiredLevel",
                table: "GymLeaders",
                sql: "[RequiredLevel] >= 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GymLeaders_RequiredSrsMasteredWords",
                table: "GymLeaders",
                sql: "[RequiredSrsMasteredWords] >= 0");

            migrationBuilder.AddForeignKey(
                name: "FK_GymLeaders_GymLeaders_PrerequisiteGymLeaderId",
                table: "GymLeaders",
                column: "PrerequisiteGymLeaderId",
                principalTable: "GymLeaders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GymLeaders_GymLeaders_PrerequisiteGymLeaderId",
                table: "GymLeaders");

            migrationBuilder.DropIndex(
                name: "IX_GymLeaders_PrerequisiteGymLeaderId",
                table: "GymLeaders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GymLeaders_NoSelfPrerequisite",
                table: "GymLeaders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GymLeaders_RequiredLevel",
                table: "GymLeaders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GymLeaders_RequiredSrsMasteredWords",
                table: "GymLeaders");

            migrationBuilder.DropColumn(
                name: "PrerequisiteGymLeaderId",
                table: "GymLeaders");

            migrationBuilder.DropColumn(
                name: "RequiredLevel",
                table: "GymLeaders");

            migrationBuilder.DropColumn(
                name: "RequiredSrsMasteredWords",
                table: "GymLeaders");

            migrationBuilder.DropColumn(
                name: "UnlockCriteriaVersion",
                table: "GymLeaders");
        }
    }
}

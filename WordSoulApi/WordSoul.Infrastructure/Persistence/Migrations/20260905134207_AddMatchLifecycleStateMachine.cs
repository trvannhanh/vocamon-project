using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchLifecycleStateMachine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ExpiresAtUtc",
                table: "BattleSessions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StateChangedAtUtc",
                table: "BattleSessions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE [BattleSessions]
                SET [StateChangedAtUtc] = [StartedAt],
                    [ExpiresAtUtc] = DATEADD(minute, 15, [StartedAt]),
                    [Status] = CASE
                        WHEN [Status] = 2 AND ISNULL([ChallengerWon], 0) = 0 THEN 5
                        ELSE [Status]
                    END;
                """);

            migrationBuilder.AlterColumn<DateTime>(
                name: "ExpiresAtUtc",
                table: "BattleSessions",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "StateChangedAtUtc",
                table: "BattleSessions",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BattleSessions_Status_ExpiresAtUtc",
                table: "BattleSessions",
                columns: new[] { "Status", "ExpiresAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE [BattleSessions]
                SET [Status] = CASE
                    WHEN [Status] = 4 THEN 1
                    WHEN [Status] = 5 THEN 2
                    WHEN [Status] = 6 THEN 3
                    ELSE [Status]
                END;
                """);

            migrationBuilder.DropIndex(
                name: "IX_BattleSessions_Status_ExpiresAtUtc",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "ExpiresAtUtc",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "StateChangedAtUtc",
                table: "BattleSessions");
        }
    }
}

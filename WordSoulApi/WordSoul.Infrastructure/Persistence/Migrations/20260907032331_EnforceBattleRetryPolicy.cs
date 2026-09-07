using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnforceBattleRetryPolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastBattleOutcomeAtUtc",
                table: "UserGymProgresses",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastBattleOutcomeCode",
                table: "UserGymProgresses",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RetryAvailableAtUtc",
                table: "UserGymProgresses",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RetryPolicyVersion",
                table: "UserGymProgresses",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResourceDisposition",
                table: "BattleSessions",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RetryAvailableAtUtc",
                table: "BattleSessions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RetryOutcomeCode",
                table: "BattleSessions",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RetryPolicyVersion",
                table: "BattleSessions",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "StaminaRefundRequired",
                table: "BattleSessions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(
                """
                DECLARE @BackfillAtUtc datetime2 = SYSUTCDATETIME();

                ;WITH RankedActivePve AS
                (
                    SELECT [Id],
                           ROW_NUMBER() OVER
                           (
                               PARTITION BY [ChallengerUserId]
                               ORDER BY [StartedAt] DESC, [Id] DESC
                           ) AS [RowNumber]
                    FROM [BattleSessions]
                    WHERE [Type] = 0 AND [Status] IN (0, 1, 4)
                )
                UPDATE battle
                SET [Status] = 3,
                    [CompletedAt] = COALESCE(battle.[CompletedAt], @BackfillAtUtc),
                    [StateChangedAtUtc] = @BackfillAtUtc,
                    [RetryOutcomeCode] = 'ABANDONED',
                    [RetryAvailableAtUtc] = DATEADD(second, 60, @BackfillAtUtc),
                    [RetryPolicyVersion] = 'M08-RETRY-COOLDOWN-POLICY-1.1',
                    [StaminaRefundRequired] = 0,
                    [ResourceDisposition] = 'CONSUMED_OR_NOT_APPLICABLE'
                FROM [BattleSessions] AS battle
                INNER JOIN RankedActivePve AS ranked ON ranked.[Id] = battle.[Id]
                WHERE ranked.[RowNumber] > 1;

                UPDATE [BattleSessions]
                SET [RetryOutcomeCode] =
                        CASE [Status]
                            WHEN 2 THEN 'VICTORY'
                            WHEN 3 THEN 'ABANDONED'
                            WHEN 5 THEN 'DEFEAT'
                            WHEN 6 THEN 'EXPIRED'
                        END,
                    [RetryAvailableAtUtc] =
                        DATEADD
                        (
                            second,
                            CASE [Status]
                                WHEN 3 THEN 60
                                WHEN 5 THEN 30
                                ELSE 0
                            END,
                            COALESCE([CompletedAt], [StateChangedAtUtc], [StartedAt])
                        ),
                    [RetryPolicyVersion] = 'M08-RETRY-COOLDOWN-POLICY-1.1',
                    [StaminaRefundRequired] = 0,
                    [ResourceDisposition] = 'CONSUMED_OR_NOT_APPLICABLE'
                WHERE [Type] = 0
                  AND [Status] IN (2, 3, 5, 6)
                  AND [RetryOutcomeCode] IS NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "UX_BattleSessions_OneActivePvePerUser",
                table: "BattleSessions",
                column: "ChallengerUserId",
                unique: true,
                filter: "[Type] = 0 AND [Status] IN (0, 1, 4)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_BattleSessions_OneActivePvePerUser",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "LastBattleOutcomeAtUtc",
                table: "UserGymProgresses");

            migrationBuilder.DropColumn(
                name: "LastBattleOutcomeCode",
                table: "UserGymProgresses");

            migrationBuilder.DropColumn(
                name: "RetryAvailableAtUtc",
                table: "UserGymProgresses");

            migrationBuilder.DropColumn(
                name: "RetryPolicyVersion",
                table: "UserGymProgresses");

            migrationBuilder.DropColumn(
                name: "ResourceDisposition",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "RetryAvailableAtUtc",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "RetryOutcomeCode",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "RetryPolicyVersion",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "StaminaRefundRequired",
                table: "BattleSessions");
        }
    }
}

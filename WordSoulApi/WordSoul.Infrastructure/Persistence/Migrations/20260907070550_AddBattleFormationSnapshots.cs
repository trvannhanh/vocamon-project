using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBattleFormationSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FormationSnapshotDigest",
                table: "BattleSessions",
                type: "nchar(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FormationSnapshotJson",
                table: "BattleSessions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FormationSnapshotVersion",
                table: "BattleSessions",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "FormationSnapshottedAtUtc",
                table: "BattleSessions",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "AssetStatusSnapshot",
                table: "BattlePetStates",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssetVerificationContractVersion",
                table: "BattlePetStates",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AssetVerificationValidUntilUtc",
                table: "BattlePetStates",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AssetVerifiedAtUtc",
                table: "BattlePetStates",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AssetVersionSnapshot",
                table: "BattlePetStates",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AttackPowerSnapshot",
                table: "BattlePetStates",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "BaseMaxHpSnapshot",
                table: "BattlePetStates",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "CombatEligibleUntilUtcSnapshot",
                table: "BattlePetStates",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StarLevelSnapshot",
                table: "BattlePetStates",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "StatPolicyVersion",
                table: "BattlePetStates",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE [BattleSessions]
                SET [FormationSnapshotVersion] = 'LEGACY_UNVERIFIED',
                    [FormationSnapshotDigest] = REPLICATE('0', 64),
                    [FormationSnapshotJson] = '{"schemaVersion":"LEGACY_UNVERIFIED","units":[]}',
                    [FormationSnapshottedAtUtc] = COALESCE([StartedAt], SYSUTCDATETIME())
                WHERE [Status] <> 0
                  AND [FormationSnapshotVersion] = '';
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_BattleSessions_FormationSnapshotBoundary",
                table: "BattleSessions",
                sql: "[Status] = 0 OR ([FormationSnapshotJson] <> '' AND [FormationSnapshotDigest] <> '' AND [FormationSnapshotVersion] <> '')");

            migrationBuilder.Sql(
                """
                EXEC(N'CREATE TRIGGER [TR_BattleSessions_ImmutableFormationSnapshot]
                ON [BattleSessions]
                AFTER UPDATE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF UPDATE([FormationSnapshotJson])
                       OR UPDATE([FormationSnapshotDigest])
                       OR UPDATE([FormationSnapshotVersion])
                       OR UPDATE([FormationSnapshottedAtUtc])
                    BEGIN
                        IF EXISTS (
                            SELECT 1
                            FROM inserted i
                            INNER JOIN deleted d ON d.[Id] = i.[Id]
                            WHERE d.[Status] <> 0
                              AND (i.[FormationSnapshotJson] <> d.[FormationSnapshotJson]
                                OR i.[FormationSnapshotDigest] <> d.[FormationSnapshotDigest]
                                OR i.[FormationSnapshotVersion] <> d.[FormationSnapshotVersion]
                                OR i.[FormationSnapshottedAtUtc] <> d.[FormationSnapshottedAtUtc]))
                            THROW 51000, ''Formation snapshot is immutable after MATCH_INIT.'', 1;
                    END
                END')
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [TR_BattleSessions_ImmutableFormationSnapshot]");

            migrationBuilder.DropCheckConstraint(
                name: "CK_BattleSessions_FormationSnapshotBoundary",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "FormationSnapshotDigest",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "FormationSnapshotJson",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "FormationSnapshotVersion",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "FormationSnapshottedAtUtc",
                table: "BattleSessions");

            migrationBuilder.DropColumn(
                name: "AssetStatusSnapshot",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "AssetVerificationContractVersion",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "AssetVerificationValidUntilUtc",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "AssetVerifiedAtUtc",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "AssetVersionSnapshot",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "AttackPowerSnapshot",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "BaseMaxHpSnapshot",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "CombatEligibleUntilUtcSnapshot",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "StarLevelSnapshot",
                table: "BattlePetStates");

            migrationBuilder.DropColumn(
                name: "StatPolicyVersion",
                table: "BattlePetStates");
        }
    }
}

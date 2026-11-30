using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class AddUserBudgetAndUsageGovernance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserBudgetProfiles",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    TierCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    MonthlyBudgetMicroUsdOverride = table.Column<long>(type: "bigint", nullable: true),
                    DailyAiCoachLimitOverride = table.Column<int>(type: "integer", nullable: true),
                    DailyPronunciationLimitOverride = table.Column<int>(type: "integer", nullable: true),
                    DailyAiVocabLimitOverride = table.Column<int>(type: "integer", nullable: true),
                    IsAiBlocked = table.Column<bool>(type: "boolean", nullable: false),
                    BlockedReason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    BlockedUntilUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByAdminId = table.Column<int>(type: "integer", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserBudgetProfiles", x => x.UserId);
                    table.CheckConstraint("CK_UserBudgetProfiles_Overrides", "(\"MonthlyBudgetMicroUsdOverride\" IS NULL OR \"MonthlyBudgetMicroUsdOverride\" >= 0) AND (\"DailyAiCoachLimitOverride\" IS NULL OR \"DailyAiCoachLimitOverride\" >= 0) AND (\"DailyPronunciationLimitOverride\" IS NULL OR \"DailyPronunciationLimitOverride\" >= 0) AND (\"DailyAiVocabLimitOverride\" IS NULL OR \"DailyAiVocabLimitOverride\" >= 0)");
                    table.ForeignKey(
                        name: "FK_UserBudgetProfiles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserMonthlyUsageSummaries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    PeriodMonth = table.Column<string>(type: "character(7)", fixedLength: true, maxLength: 7, nullable: false),
                    Capability = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    RequestCount = table.Column<int>(type: "integer", nullable: false),
                    CacheHitCount = table.Column<int>(type: "integer", nullable: false),
                    TotalUnits = table.Column<long>(type: "bigint", nullable: false),
                    UsedMicroUsd = table.Column<long>(type: "bigint", nullable: false),
                    BlockedCount = table.Column<int>(type: "integer", nullable: false),
                    LastUsedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserMonthlyUsageSummaries", x => x.Id);
                    table.CheckConstraint("CK_UserMonthlyUsageSummaries_Counts", "\"RequestCount\" >= 0 AND \"CacheHitCount\" >= 0 AND \"TotalUnits\" >= 0 AND \"UsedMicroUsd\" >= 0 AND \"BlockedCount\" >= 0");
                    table.ForeignKey(
                        name: "FK_UserMonthlyUsageSummaries_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserUsageLedgerEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    PeriodMonth = table.Column<string>(type: "character(7)", fixedLength: true, maxLength: 7, nullable: false),
                    UsageDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Capability = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    OperationId = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    ProviderCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ModelVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Units = table.Column<int>(type: "integer", nullable: false),
                    ReservedMicroUsd = table.Column<long>(type: "bigint", nullable: false),
                    FinalMicroUsd = table.Column<long>(type: "bigint", nullable: false),
                    CacheHit = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserUsageLedgerEntries", x => x.Id);
                    table.CheckConstraint("CK_UserUsageLedgerEntries_Values", "\"Units\" >= 0 AND \"ReservedMicroUsd\" >= 0 AND \"FinalMicroUsd\" >= 0");
                    table.ForeignKey(
                        name: "FK_UserUsageLedgerEntries_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserBudgetProfiles_TierCode_IsAiBlocked",
                table: "UserBudgetProfiles",
                columns: new[] { "TierCode", "IsAiBlocked" });

            migrationBuilder.CreateIndex(
                name: "IX_UserMonthlyUsageSummaries_PeriodMonth_UsedMicroUsd",
                table: "UserMonthlyUsageSummaries",
                columns: new[] { "PeriodMonth", "UsedMicroUsd" });

            migrationBuilder.CreateIndex(
                name: "IX_UserMonthlyUsageSummaries_UserId_PeriodMonth_Capability",
                table: "UserMonthlyUsageSummaries",
                columns: new[] { "UserId", "PeriodMonth", "Capability" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserUsageLedgerEntries_Status_CreatedAtUtc",
                table: "UserUsageLedgerEntries",
                columns: new[] { "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_UserUsageLedgerEntries_UserId_Capability_OperationId",
                table: "UserUsageLedgerEntries",
                columns: new[] { "UserId", "Capability", "OperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserUsageLedgerEntries_UserId_UsageDateUtc_Capability",
                table: "UserUsageLedgerEntries",
                columns: new[] { "UserId", "UsageDateUtc", "Capability" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserBudgetProfiles");

            migrationBuilder.DropTable(
                name: "UserMonthlyUsageSummaries");

            migrationBuilder.DropTable(
                name: "UserUsageLedgerEntries");
        }
    }
}

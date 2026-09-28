using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAiMetricsCostGovernance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiProviderUsageRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PeriodMonth = table.Column<string>(type: "nchar(7)", fixedLength: true, maxLength: 7, nullable: false),
                    ProviderCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ModelVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PromptVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    QualityPolicyVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PricingVersion = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    RequestedItemCount = table.Column<int>(type: "int", nullable: false),
                    ReservedTokens = table.Column<int>(type: "int", nullable: false),
                    ActualTokens = table.Column<int>(type: "int", nullable: false),
                    ReservedMicroUsd = table.Column<long>(type: "bigint", nullable: false),
                    FinalMicroUsd = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ThresholdCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiProviderUsageRecords", x => x.Id);
                    table.CheckConstraint("CK_AiProviderUsageRecords_Cost", "[ReservedMicroUsd] >= 0 AND [FinalMicroUsd] >= 0");
                    table.CheckConstraint("CK_AiProviderUsageRecords_Tokens", "[RequestedItemCount] > 0 AND [ReservedTokens] >= 0 AND [ActualTokens] >= 0");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiProviderUsageRecords_PeriodMonth_ProviderCode_Status",
                table: "AiProviderUsageRecords",
                columns: new[] { "PeriodMonth", "ProviderCode", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_AiProviderUsageRecords_StartedAtUtc",
                table: "AiProviderUsageRecords",
                column: "StartedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiProviderUsageRecords");
        }
    }
}

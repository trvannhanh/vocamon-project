using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSafePronunciationSlice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AzureRawResponse",
                table: "PronunciationAttempts");

            migrationBuilder.AddColumn<string>(
                name: "QualityFlagsJson",
                table: "PronunciationAttempts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Result",
                table: "PronunciationAttempts",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<double>(
                name: "PronunciationScore",
                table: "PronunciationAttempts",
                type: "float",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "float");

            migrationBuilder.AlterColumn<double>(
                name: "FluencyScore",
                table: "PronunciationAttempts",
                type: "float",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "float");

            migrationBuilder.AlterColumn<double>(
                name: "CompletenessScore",
                table: "PronunciationAttempts",
                type: "float",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "float");

            migrationBuilder.AlterColumn<double>(
                name: "AccuracyScore",
                table: "PronunciationAttempts",
                type: "float",
                nullable: true,
                oldClrType: typeof(double),
                oldType: "float");

            migrationBuilder.AddColumn<Guid>(
                name: "AudioAttemptId",
                table: "PronunciationAttempts",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTime>(
                name: "CompletedAt",
                table: "PronunciationAttempts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FailureCode",
                table: "PronunciationAttempts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Fingerprint",
                table: "PronunciationAttempts",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PhonemeFeedbackJson",
                table: "PronunciationAttempts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PolicyVersion",
                table: "PronunciationAttempts",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Provider",
                table: "PronunciationAttempts",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProviderVersion",
                table: "PronunciationAttempts",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ReferenceTextSnapshot",
                table: "PronunciationAttempts",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "PronunciationAttempts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "TargetAccent",
                table: "PronunciationAttempts",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "VoiceConsentRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Decision = table.Column<int>(type: "int", nullable: false),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VoiceConsentRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VoiceConsentRecords_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("""
                UPDATE PronunciationAttempts
                SET AudioAttemptId = NEWID(),
                    Fingerprint = REPLICATE('0', 64),
                    PolicyVersion = 'legacy',
                    Provider = 'legacy',
                    ProviderVersion = 'legacy',
                    ReferenceTextSnapshot = '',
                    Status = 1,
                    TargetAccent = 'en-US',
                    CompletedAt = AttemptTime
                """);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationAttempts_UserId_AudioAttemptId",
                table: "PronunciationAttempts",
                columns: new[] { "UserId", "AudioAttemptId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VoiceConsentRecords_UserId_PolicyVersion_Id",
                table: "VoiceConsentRecords",
                columns: new[] { "UserId", "PolicyVersion", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VoiceConsentRecords");

            migrationBuilder.DropIndex(
                name: "IX_PronunciationAttempts_UserId_AudioAttemptId",
                table: "PronunciationAttempts");

            migrationBuilder.DropColumn(
                name: "AudioAttemptId",
                table: "PronunciationAttempts");

            migrationBuilder.DropColumn(
                name: "CompletedAt",
                table: "PronunciationAttempts");

            migrationBuilder.DropColumn(
                name: "FailureCode",
                table: "PronunciationAttempts");

            migrationBuilder.DropColumn(
                name: "Fingerprint",
                table: "PronunciationAttempts");

            migrationBuilder.DropColumn(
                name: "PhonemeFeedbackJson",
                table: "PronunciationAttempts");

            migrationBuilder.DropColumn(
                name: "PolicyVersion",
                table: "PronunciationAttempts");

            migrationBuilder.DropColumn(
                name: "Provider",
                table: "PronunciationAttempts");

            migrationBuilder.DropColumn(
                name: "ProviderVersion",
                table: "PronunciationAttempts");

            migrationBuilder.DropColumn(
                name: "ReferenceTextSnapshot",
                table: "PronunciationAttempts");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "PronunciationAttempts");

            migrationBuilder.DropColumn(
                name: "TargetAccent",
                table: "PronunciationAttempts");

            migrationBuilder.DropColumn(
                name: "QualityFlagsJson",
                table: "PronunciationAttempts");

            migrationBuilder.AddColumn<string>(
                name: "AzureRawResponse",
                table: "PronunciationAttempts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Result",
                table: "PronunciationAttempts",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "PronunciationScore",
                table: "PronunciationAttempts",
                type: "float",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "float",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "FluencyScore",
                table: "PronunciationAttempts",
                type: "float",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "float",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "CompletenessScore",
                table: "PronunciationAttempts",
                type: "float",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "float",
                oldNullable: true);

            migrationBuilder.AlterColumn<double>(
                name: "AccuracyScore",
                table: "PronunciationAttempts",
                type: "float",
                nullable: false,
                defaultValue: 0.0,
                oldClrType: typeof(double),
                oldType: "float",
                oldNullable: true);
        }
    }
}

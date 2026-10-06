using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVocabularyLifecycleRuntime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DifficultyScore",
                table: "VocabularySets",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "LifecycleVersion",
                table: "Vocabularies",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<decimal>(
                name: "QualityScore",
                table: "Vocabularies",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "ReplacementVocabularyId",
                table: "Vocabularies",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RetiredAtUtc",
                table: "Vocabularies",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RetirementStatus",
                table: "Vocabularies",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "RightsCleared",
                table: "Vocabularies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Vocabularies",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateTable(
                name: "VocabularyLifecycleOperations",
                columns: table => new
                {
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SourceVocabularyId = table.Column<int>(type: "int", nullable: false),
                    TargetVocabularyId = table.Column<int>(type: "int", nullable: true),
                    VocabularySetId = table.Column<int>(type: "int", nullable: true),
                    ActorUserId = table.Column<int>(type: "int", nullable: false),
                    PayloadFingerprint = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ImpactClassification = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    VocabularySetCount = table.Column<int>(type: "int", nullable: false),
                    ActiveLearningSessionCount = table.Column<int>(type: "int", nullable: false),
                    SrsProgressCount = table.Column<int>(type: "int", nullable: false),
                    ActiveBattleCount = table.Column<int>(type: "int", nullable: false),
                    ActiveLeaderboardCount = table.Column<int>(type: "int", nullable: false),
                    ResultingSourceVersion = table.Column<int>(type: "int", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyLifecycleOperations", x => x.OperationId);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyVariants",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VocabularyId = table.Column<int>(type: "int", nullable: false),
                    SourceVocabularyId = table.Column<int>(type: "int", nullable: true),
                    Value = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NormalizedValue = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyVariants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VocabularyVariants_Vocabularies_VocabularyId",
                        column: x => x.VocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Vocabularies_ReplacementVocabularyId",
                table: "Vocabularies",
                column: "ReplacementVocabularyId");

            migrationBuilder.CreateIndex(
                name: "IX_Vocabularies_RetirementStatus_PublicationStatus",
                table: "Vocabularies",
                columns: new[] { "RetirementStatus", "PublicationStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyLifecycleOperations_SourceVocabularyId_OccurredAtUtc",
                table: "VocabularyLifecycleOperations",
                columns: new[] { "SourceVocabularyId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyVariants_NormalizedValue",
                table: "VocabularyVariants",
                column: "NormalizedValue",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyVariants_VocabularyId",
                table: "VocabularyVariants",
                column: "VocabularyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Vocabularies_Vocabularies_ReplacementVocabularyId",
                table: "Vocabularies",
                column: "ReplacementVocabularyId",
                principalTable: "Vocabularies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Vocabularies_Vocabularies_ReplacementVocabularyId",
                table: "Vocabularies");

            migrationBuilder.DropTable(
                name: "VocabularyLifecycleOperations");

            migrationBuilder.DropTable(
                name: "VocabularyVariants");

            migrationBuilder.DropIndex(
                name: "IX_Vocabularies_ReplacementVocabularyId",
                table: "Vocabularies");

            migrationBuilder.DropIndex(
                name: "IX_Vocabularies_RetirementStatus_PublicationStatus",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "DifficultyScore",
                table: "VocabularySets");

            migrationBuilder.DropColumn(
                name: "LifecycleVersion",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "QualityScore",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "ReplacementVocabularyId",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "RetiredAtUtc",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "RetirementStatus",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "RightsCleared",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Vocabularies");
        }
    }
}

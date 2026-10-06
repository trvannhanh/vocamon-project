using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVocabularyAssetReplacementRuntime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AssetRevisionDigest",
                table: "Vocabularies",
                type: "nchar(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AssetRevisionVersion",
                table: "Vocabularies",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "ImageAssetId",
                table: "Vocabularies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PronunciationAssetId",
                table: "Vocabularies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContentRevisionDigest",
                table: "SessionVocabularies",
                type: "nchar(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContentSnapshotJson",
                table: "SessionVocabularies",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LearningAssets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Uri = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    Sha256 = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    MimeType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RightsCleared = table.Column<bool>(type: "bit", nullable: false),
                    LicenseType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Attribution = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ActiveReferenceCount = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningAssets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyAssetReplacementAudits",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VocabularyId = table.Column<int>(type: "int", nullable: false),
                    ActorUserId = table.Column<int>(type: "int", nullable: false),
                    AssetKind = table.Column<int>(type: "int", nullable: false),
                    OldAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    NewAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ReasonCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    PayloadFingerprint = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyAssetReplacementAudits", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyAssetReplacementOperations",
                columns: table => new
                {
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VocabularyId = table.Column<int>(type: "int", nullable: false),
                    ActorUserId = table.Column<int>(type: "int", nullable: false),
                    AssetKind = table.Column<int>(type: "int", nullable: false),
                    OldAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    NewAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayloadFingerprint = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ResultingRevisionVersion = table.Column<int>(type: "int", nullable: false),
                    ResultingRevisionDigest = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    PreviousQualityScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    ResultingQualityScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyAssetReplacementOperations", x => x.OperationId);
                    table.ForeignKey(
                        name: "FK_VocabularyAssetReplacementOperations_LearningAssets_NewAssetId",
                        column: x => x.NewAssetId,
                        principalTable: "LearningAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VocabularyAssetReplacementOperations_LearningAssets_OldAssetId",
                        column: x => x.OldAssetId,
                        principalTable: "LearningAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyRevisions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VocabularyId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Digest = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    SnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AudioAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ImageAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ActorUserId = table.Column<int>(type: "int", nullable: false),
                    ChangeSummary = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VocabularyRevisions_LearningAssets_AudioAssetId",
                        column: x => x.AudioAssetId,
                        principalTable: "LearningAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VocabularyRevisions_LearningAssets_ImageAssetId",
                        column: x => x.ImageAssetId,
                        principalTable: "LearningAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VocabularyRevisions_Vocabularies_VocabularyId",
                        column: x => x.VocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Vocabularies_ImageAssetId",
                table: "Vocabularies",
                column: "ImageAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_Vocabularies_PronunciationAssetId",
                table: "Vocabularies",
                column: "PronunciationAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningAssets_Sha256",
                table: "LearningAssets",
                column: "Sha256");

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyAssetReplacementAudits_OperationId_EventCode",
                table: "VocabularyAssetReplacementAudits",
                columns: new[] { "OperationId", "EventCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyAssetReplacementAudits_VocabularyId_OccurredAtUtc",
                table: "VocabularyAssetReplacementAudits",
                columns: new[] { "VocabularyId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyAssetReplacementOperations_NewAssetId",
                table: "VocabularyAssetReplacementOperations",
                column: "NewAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyAssetReplacementOperations_OldAssetId",
                table: "VocabularyAssetReplacementOperations",
                column: "OldAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyAssetReplacementOperations_VocabularyId_OccurredAtUtc",
                table: "VocabularyAssetReplacementOperations",
                columns: new[] { "VocabularyId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyRevisions_AudioAssetId",
                table: "VocabularyRevisions",
                column: "AudioAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyRevisions_ImageAssetId",
                table: "VocabularyRevisions",
                column: "ImageAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyRevisions_VocabularyId_Version",
                table: "VocabularyRevisions",
                columns: new[] { "VocabularyId", "Version" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Vocabularies_LearningAssets_ImageAssetId",
                table: "Vocabularies",
                column: "ImageAssetId",
                principalTable: "LearningAssets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Vocabularies_LearningAssets_PronunciationAssetId",
                table: "Vocabularies",
                column: "PronunciationAssetId",
                principalTable: "LearningAssets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Vocabularies_LearningAssets_ImageAssetId",
                table: "Vocabularies");

            migrationBuilder.DropForeignKey(
                name: "FK_Vocabularies_LearningAssets_PronunciationAssetId",
                table: "Vocabularies");

            migrationBuilder.DropTable(
                name: "VocabularyAssetReplacementAudits");

            migrationBuilder.DropTable(
                name: "VocabularyAssetReplacementOperations");

            migrationBuilder.DropTable(
                name: "VocabularyRevisions");

            migrationBuilder.DropTable(
                name: "LearningAssets");

            migrationBuilder.DropIndex(
                name: "IX_Vocabularies_ImageAssetId",
                table: "Vocabularies");

            migrationBuilder.DropIndex(
                name: "IX_Vocabularies_PronunciationAssetId",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "AssetRevisionDigest",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "AssetRevisionVersion",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "ImageAssetId",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "PronunciationAssetId",
                table: "Vocabularies");

            migrationBuilder.DropColumn(
                name: "ContentRevisionDigest",
                table: "SessionVocabularies");

            migrationBuilder.DropColumn(
                name: "ContentSnapshotJson",
                table: "SessionVocabularies");
        }
    }
}

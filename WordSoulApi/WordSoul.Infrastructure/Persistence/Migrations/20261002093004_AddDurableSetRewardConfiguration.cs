using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WordSoul.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDurableSetRewardConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SetRewardConfigurationMutations",
                columns: table => new
                {
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VocabularySetId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PetId = table.Column<int>(type: "int", nullable: false),
                    PayloadFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PreviousVersion = table.Column<int>(type: "int", nullable: false),
                    ResultVersion = table.Column<int>(type: "int", nullable: false),
                    ActorUserId = table.Column<int>(type: "int", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SetRewardConfigurationMutations", x => x.OperationId);
                });

            migrationBuilder.CreateTable(
                name: "SetRewardConfigurations",
                columns: table => new
                {
                    VocabularySetId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SetRewardConfigurations", x => x.VocabularySetId);
                    table.ForeignKey(
                        name: "FK_SetRewardConfigurations_VocabularySets_VocabularySetId",
                        column: x => x.VocabularySetId,
                        principalTable: "VocabularySets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql(
                """
                INSERT INTO [SetRewardConfigurations] ([VocabularySetId], [Version], [UpdatedAtUtc])
                SELECT vs.[Id],
                       CASE
                           WHEN COALESCE(pet.[Version], 0) >= COALESCE(sessionHistory.[Version], 0)
                               THEN COALESCE(pet.[Version], 0)
                           ELSE COALESCE(sessionHistory.[Version], 0)
                       END,
                       COALESCE(pet.[UpdatedAtUtc], vs.[CreatedAt])
                FROM [VocabularySets] vs
                OUTER APPLY (
                    SELECT MAX(srp.[ConfigVersion]) AS [Version],
                           MAX(srp.[UpdatedAtUtc]) AS [UpdatedAtUtc]
                    FROM [SetRewardPets] srp
                    WHERE srp.[VocabularySetId] = vs.[Id]
                ) pet
                OUTER APPLY (
                    SELECT MAX(ls.[PetRewardConfigVersion]) AS [Version]
                    FROM [LearningSessions] ls
                    WHERE ls.[VocabularySetId] = vs.[Id]
                ) sessionHistory;

                UPDATE srp
                SET srp.[ConfigVersion] = cfg.[Version],
                    srp.[UpdatedAtUtc] = cfg.[UpdatedAtUtc]
                FROM [SetRewardPets] srp
                INNER JOIN [SetRewardConfigurations] cfg
                    ON cfg.[VocabularySetId] = srp.[VocabularySetId];
                """);

            migrationBuilder.CreateIndex(
                name: "IX_SetRewardConfigurationMutations_VocabularySetId_ResultVersion",
                table: "SetRewardConfigurationMutations",
                columns: new[] { "VocabularySetId", "ResultVersion" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SetRewardConfigurationMutations");

            migrationBuilder.DropTable(
                name: "SetRewardConfigurations");
        }
    }
}

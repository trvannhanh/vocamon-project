using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace WordSoul.Infrastructure.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class Initial_PostgreSql : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.CreateTable(
                name: "AiContentGovernanceAuditLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AiVocabularyContentRecordId = table.Column<Guid>(type: "uuid", nullable: true),
                    Action = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ActorUserId = table.Column<int>(type: "integer", nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AffectedRecords = table.Column<int>(type: "integer", nullable: false),
                    StorageBytesReclaimed = table.Column<long>(type: "bigint", nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Details = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiContentGovernanceAuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AiContentRejectionBlocks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SourceRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    NormalizedHeadword = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    PartOfSpeech = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ReasonCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiContentRejectionBlocks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AiProviderUsageRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PeriodMonth = table.Column<string>(type: "character(7)", fixedLength: true, maxLength: 7, nullable: false),
                    ProviderCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ModelVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PromptVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    QualityPolicyVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PricingVersion = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    RequestedItemCount = table.Column<int>(type: "integer", nullable: false),
                    ReservedTokens = table.Column<int>(type: "integer", nullable: false),
                    ActualTokens = table.Column<int>(type: "integer", nullable: false),
                    ReservedMicroUsd = table.Column<long>(type: "bigint", nullable: false),
                    FinalMicroUsd = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ThresholdCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiProviderUsageRecords", x => x.Id);
                    table.CheckConstraint("CK_AiProviderUsageRecords_Cost", "\"ReservedMicroUsd\" >= 0 AND \"FinalMicroUsd\" >= 0");
                    table.CheckConstraint("CK_AiProviderUsageRecords_Tokens", "\"RequestedItemCount\" > 0 AND \"ReservedTokens\" >= 0 AND \"ActualTokens\" >= 0");
                });

            migrationBuilder.CreateTable(
                name: "CombatRulesetVersions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Version = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SnapshotJson = table.Column<string>(type: "text", nullable: false),
                    SnapshotDigest = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActivatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeactivatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CombatRulesetVersions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ContentDecisionAppealEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AppealId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: true),
                    Action = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    PreviousState = table.Column<int>(type: "integer", nullable: true),
                    ResultState = table.Column<int>(type: "integer", nullable: false),
                    ActorUserId = table.Column<int>(type: "integer", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Detail = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    PolicyVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContentDecisionAppealEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ContentDecisionAppeals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AiVocabularyContentRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    DecisionRevision = table.Column<int>(type: "integer", nullable: false),
                    OwnerUserId = table.Column<int>(type: "integer", nullable: false),
                    OriginalModeratorId = table.Column<int>(type: "integer", nullable: false),
                    Reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    RightsEvidenceId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    State = table.Column<int>(type: "integer", nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AssignedReviewerId = table.Column<int>(type: "integer", nullable: true),
                    EvidenceDueAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ResolvedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReviewerNotes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContentDecisionAppeals", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DailyQuests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    QuestType = table.Column<int>(type: "integer", nullable: false),
                    TargetValue = table.Column<int>(type: "integer", nullable: false),
                    RewardType = table.Column<int>(type: "integer", nullable: false),
                    RewardValue = table.Column<int>(type: "integer", nullable: false),
                    RewardReferenceId = table.Column<int>(type: "integer", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyQuests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    ImageUrl = table.Column<string>(type: "text", nullable: true),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Items", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LearningAssets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Uri = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    Sha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    MimeType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RightsCleared = table.Column<bool>(type: "boolean", nullable: false),
                    LicenseType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Attribution = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ActiveReferenceCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningAssets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LearningSessionCompletedOutboxMessages",
                columns: table => new
                {
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    SessionType = table.Column<int>(type: "integer", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ContractVersion = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    QuestDispatchedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    GymDispatchedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeliveryFailureCount = table.Column<int>(type: "integer", nullable: false),
                    RetryAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeliveryConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningSessionCompletedOutboxMessages", x => x.EventId);
                });

            migrationBuilder.CreateTable(
                name: "PetActiveSelectionOperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    UserOwnedPetId = table.Column<int>(type: "integer", nullable: false),
                    PetIdSnapshot = table.Column<int>(type: "integer", nullable: false),
                    PreviousUserOwnedPetId = table.Column<int>(type: "integer", nullable: true),
                    PreviousPetIdSnapshot = table.Column<int>(type: "integer", nullable: true),
                    Changed = table.Column<bool>(type: "boolean", nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetActiveSelectionOperations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PetEffectCatalogReleases",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Version = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EffectiveUntilUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    GovernanceContractVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    BalanceSimulationPolicyVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    BalanceSimulationFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    BalanceSimulationDecision = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ApprovedByUserId = table.Column<int>(type: "integer", nullable: true),
                    ApprovedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ApprovalNote = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    AssetMutationPolicy = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsEmergencyDisabled = table.Column<bool>(type: "boolean", nullable: false),
                    EmergencyDisabledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EmergencyDisabledByUserId = table.Column<int>(type: "integer", nullable: true),
                    EmergencyDisableReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetEffectCatalogReleases", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Pets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    ImageUrl = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Rarity = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    SecondaryType = table.Column<int>(type: "integer", nullable: true),
                    Order = table.Column<int>(type: "integer", nullable: true),
                    BaseFormId = table.Column<int>(type: "integer", nullable: true),
                    NextEvolutionId = table.Column<int>(type: "integer", nullable: true),
                    RequiredLevel = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    ImageAssetVersion = table.Column<int>(type: "integer", nullable: false),
                    ImagePublicId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ImageSource = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ImageLicense = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ImageAttribution = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    ImageRightsCleared = table.Column<bool>(type: "boolean", nullable: false),
                    ImageUpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PronunciationHistoryAccessAudits",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActorUserId = table.Column<int>(type: "integer", nullable: false),
                    SubjectUserId = table.Column<int>(type: "integer", nullable: false),
                    VocabularyId = table.Column<int>(type: "integer", nullable: false),
                    GrantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActionId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PermissionId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CaseReference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Purpose = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    DataProfile = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    HistoryKind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    PageNumber = table.Column<int>(type: "integer", nullable: false),
                    PageSize = table.Column<int>(type: "integer", nullable: false),
                    ReturnedCount = table.Column<int>(type: "integer", nullable: false),
                    Outcome = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PreviousEventHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EventHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronunciationHistoryAccessAudits", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PronunciationSkillInboxClaims",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ConsumerId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    Source = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AudioAttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    DeduplicationKey = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    PayloadDigest = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ClaimedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastSeenAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DeliveryCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronunciationSkillInboxClaims", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PronunciationSkillQuarantineRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ConsumerId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    Source = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AudioAttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    DeduplicationKey = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    PayloadDigest = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ReasonCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    FirstSeenAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastSeenAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DeliveryCount = table.Column<int>(type: "integer", nullable: false),
                    LastReconciledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReconcileOutcome = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronunciationSkillQuarantineRecords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PveRoomFirstClearedOutboxMessages",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    GymLeaderId = table.Column<int>(type: "integer", nullable: false),
                    BattleSessionId = table.Column<int>(type: "integer", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ScorePercent = table.Column<int>(type: "integer", nullable: false),
                    StarRating = table.Column<int>(type: "integer", nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    RewardDisposition = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PayloadJson = table.Column<string>(type: "text", nullable: false),
                    DispatchedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PveRoomFirstClearedOutboxMessages", x => x.Id);
                    table.CheckConstraint("CK_PveRoomFirstClear_Score", "\"ScorePercent\" >= 0 AND \"ScorePercent\" <= 100");
                    table.CheckConstraint("CK_PveRoomFirstClear_Star", "\"StarRating\" >= 1 AND \"StarRating\" <= 3");
                });

            migrationBuilder.CreateTable(
                name: "RoomUnlockedOutboxMessages",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    RoomId = table.Column<int>(type: "integer", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TriggerSource = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CriteriaVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PayloadJson = table.Column<string>(type: "text", nullable: false),
                    DispatchedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoomUnlockedOutboxMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SetMutationConsumerCursors",
                columns: table => new
                {
                    VocabularySetId = table.Column<int>(type: "integer", nullable: false),
                    Consumer = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    ContentVersion = table.Column<long>(type: "bigint", nullable: false),
                    LastEventId = table.Column<Guid>(type: "uuid", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SetMutationConsumerCursors", x => new { x.VocabularySetId, x.Consumer });
                });

            migrationBuilder.CreateTable(
                name: "SetMutationInboxClaims",
                columns: table => new
                {
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    Consumer = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    ProcessedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SetMutationInboxClaims", x => new { x.EventId, x.Consumer });
                });

            migrationBuilder.CreateTable(
                name: "SetMutationOutboxMessages",
                columns: table => new
                {
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    VocabularySetId = table.Column<int>(type: "integer", nullable: false),
                    ContentVersion = table.Column<long>(type: "bigint", nullable: false),
                    ContractVersion = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    MutationType = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CacheInvalidatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    M03DispatchedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    M04DispatchedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeliveryFailureCount = table.Column<int>(type: "integer", nullable: false),
                    RetryAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeliveryConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SetMutationOutboxMessages", x => x.EventId);
                });

            migrationBuilder.CreateTable(
                name: "SetRewardConfigurationMutations",
                columns: table => new
                {
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    VocabularySetId = table.Column<int>(type: "integer", nullable: false),
                    Action = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PetId = table.Column<int>(type: "integer", nullable: false),
                    PayloadFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PreviousVersion = table.Column<int>(type: "integer", nullable: false),
                    ResultVersion = table.Column<int>(type: "integer", nullable: false),
                    PreviousDropRate = table.Column<double>(type: "double precision", nullable: true),
                    ResultDropRate = table.Column<double>(type: "double precision", nullable: true),
                    ConfirmHighImpactChange = table.Column<bool>(type: "boolean", nullable: false),
                    ActorUserId = table.Column<int>(type: "integer", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SetRewardConfigurationMutations", x => x.OperationId);
                });

            migrationBuilder.CreateTable(
                name: "SystemConfigurations",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Value = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    DataType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MinValue = table.Column<double>(type: "double precision", nullable: true),
                    MaxValue = table.Column<double>(type: "double precision", nullable: true),
                    IsLiveEditable = table.Column<bool>(type: "boolean", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    LastUpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastUpdatedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemConfigurations", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "SystemLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Method = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Path = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    StatusCode = table.Column<int>(type: "integer", nullable: false),
                    DurationMs = table.Column<long>(type: "bigint", nullable: false),
                    RequestPayload = table.Column<string>(type: "text", nullable: true),
                    ResponsePayload = table.Column<string>(type: "text", nullable: true),
                    IpAddress = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    UserId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Username = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    Email = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    PasswordHash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ExternalLoginProvider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ExternalLoginProviderKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ExternalLoginEmail = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    XP = table.Column<int>(type: "integer", nullable: false),
                    AP = table.Column<int>(type: "integer", nullable: false),
                    HintBalance = table.Column<int>(type: "integer", nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastActiveAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastReminderEmailSentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PreferredStudyHour = table.Column<int>(type: "integer", nullable: true),
                    FcmToken = table.Column<string>(type: "text", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    RefreshToken = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    RefreshTokenExpiryTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PvpRating = table.Column<int>(type: "integer", nullable: false),
                    PvpWins = table.Column<int>(type: "integer", nullable: false),
                    PvpLosses = table.Column<int>(type: "integer", nullable: false),
                    AvatarUrl = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyAssetReplacementAudits",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    VocabularyId = table.Column<int>(type: "integer", nullable: false),
                    ActorUserId = table.Column<int>(type: "integer", nullable: false),
                    AssetKind = table.Column<int>(type: "integer", nullable: false),
                    OldAssetId = table.Column<Guid>(type: "uuid", nullable: true),
                    NewAssetId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ReasonCode = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    PayloadFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyAssetReplacementAudits", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyLifecycleOperations",
                columns: table => new
                {
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    SourceVocabularyId = table.Column<int>(type: "integer", nullable: false),
                    TargetVocabularyId = table.Column<int>(type: "integer", nullable: true),
                    VocabularySetId = table.Column<int>(type: "integer", nullable: true),
                    ActorUserId = table.Column<int>(type: "integer", nullable: false),
                    PayloadFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ImpactClassification = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    VocabularySetCount = table.Column<int>(type: "integer", nullable: false),
                    ActiveLearningSessionCount = table.Column<int>(type: "integer", nullable: false),
                    SrsProgressCount = table.Column<int>(type: "integer", nullable: false),
                    ActiveBattleCount = table.Column<int>(type: "integer", nullable: false),
                    ActiveLeaderboardCount = table.Column<int>(type: "integer", nullable: false),
                    ResultingSourceVersion = table.Column<int>(type: "integer", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyLifecycleOperations", x => x.OperationId);
                });

            migrationBuilder.CreateTable(
                name: "Achievements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    ConditionType = table.Column<int>(type: "integer", nullable: false),
                    ConditionValue = table.Column<int>(type: "integer", nullable: false),
                    TierGroupCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TierOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    LearningValue = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    SourceEventType = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    ProgressUnit = table.Column<int>(type: "integer", nullable: true),
                    EffectiveFromUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EffectiveUntilUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Visibility = table.Column<int>(type: "integer", nullable: false),
                    HiddenHint = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    SeasonCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RewardClaimUntilUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RetiredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RetirementReason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    RewardPackageCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DefinitionVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    RewardItemId = table.Column<int>(type: "integer", nullable: true),
                    ItemId = table.Column<int>(type: "integer", nullable: true),
                    RewardXp = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Achievements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Achievements_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Vocabularies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Word = table.Column<string>(type: "citext", nullable: true),
                    Meaning = table.Column<string>(type: "text", nullable: true),
                    Pronunciation = table.Column<string>(type: "text", nullable: true),
                    PartOfSpeech = table.Column<int>(type: "integer", nullable: true),
                    CEFRLevel = table.Column<int>(type: "integer", nullable: true),
                    Description = table.Column<string>(type: "text", nullable: true),
                    ExampleSentence = table.Column<string>(type: "text", nullable: true),
                    ImageUrl = table.Column<string>(type: "text", nullable: true),
                    PronunciationUrl = table.Column<string>(type: "text", nullable: true),
                    PublicationStatus = table.Column<int>(type: "integer", nullable: false),
                    RetirementStatus = table.Column<int>(type: "integer", nullable: false),
                    ReplacementVocabularyId = table.Column<int>(type: "integer", nullable: true),
                    QualityScore = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    RightsCleared = table.Column<bool>(type: "boolean", nullable: false),
                    LifecycleVersion = table.Column<int>(type: "integer", nullable: false),
                    AssetRevisionVersion = table.Column<int>(type: "integer", nullable: false),
                    AssetRevisionDigest = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    PronunciationAssetId = table.Column<Guid>(type: "uuid", nullable: true),
                    ImageAssetId = table.Column<Guid>(type: "uuid", nullable: true),
                    RetiredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false),
                    PronunciationAudioRightsCleared = table.Column<bool>(type: "boolean", nullable: false),
                    PronunciationAudioSourceUrl = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: true),
                    PronunciationAudioLicense = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    PronunciationAudioLicenseUrl = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    PronunciationAudioAttribution = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    PronunciationAudioSourceSha1 = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    ExampleSentenceAudioUrl = table.Column<string>(type: "text", nullable: true),
                    IsCustom = table.Column<bool>(type: "boolean", nullable: false),
                    CreatorId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vocabularies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Vocabularies_LearningAssets_ImageAssetId",
                        column: x => x.ImageAssetId,
                        principalTable: "LearningAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Vocabularies_LearningAssets_PronunciationAssetId",
                        column: x => x.PronunciationAssetId,
                        principalTable: "LearningAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Vocabularies_Vocabularies_ReplacementVocabularyId",
                        column: x => x.ReplacementVocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyAssetReplacementOperations",
                columns: table => new
                {
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    VocabularyId = table.Column<int>(type: "integer", nullable: false),
                    ActorUserId = table.Column<int>(type: "integer", nullable: false),
                    AssetKind = table.Column<int>(type: "integer", nullable: false),
                    OldAssetId = table.Column<Guid>(type: "uuid", nullable: true),
                    NewAssetId = table.Column<Guid>(type: "uuid", nullable: false),
                    PayloadFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ResultingRevisionVersion = table.Column<int>(type: "integer", nullable: false),
                    ResultingRevisionDigest = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    PreviousQualityScore = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    ResultingQualityScore = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyAssetReplacementOperations", x => x.OperationId);
                    table.ForeignKey(
                        name: "FK_VocabularyAssetReplacementOperations_LearningAssets_NewAsse~",
                        column: x => x.NewAssetId,
                        principalTable: "LearningAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VocabularyAssetReplacementOperations_LearningAssets_OldAsse~",
                        column: x => x.OldAssetId,
                        principalTable: "LearningAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PetEffectDefinitions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CatalogReleaseId = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ConsumerModule = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Unit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MinimumValue = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    MaximumValue = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    ApplicationOrder = table.Column<int>(type: "integer", nullable: false),
                    MissingBehavior = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MissingValue = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetEffectDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PetEffectDefinitions_PetEffectCatalogReleases_CatalogReleas~",
                        column: x => x.CatalogReleaseId,
                        principalTable: "PetEffectCatalogReleases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PetImageAssets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PetId = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    StoragePublicId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    License = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Attribution = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    RightsCleared = table.Column<bool>(type: "boolean", nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SupersededAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetImageAssets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PetImageAssets_Pets_PetId",
                        column: x => x.PetId,
                        principalTable: "Pets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ActivityLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Details = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActivityLogs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: true),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Message = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ActionUrl = table.Column<string>(type: "text", nullable: true),
                    IsRead = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PetCollectionStates",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetCollectionStates", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_PetCollectionStates_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PetGrowthMaterialBalances",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetGrowthMaterialBalances", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_PetGrowthMaterialBalances_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PronunciationSupportAccessGrants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubjectUserId = table.Column<int>(type: "integer", nullable: false),
                    VocabularyId = table.Column<int>(type: "integer", nullable: false),
                    CaseReference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Purpose = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevokedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronunciationSupportAccessGrants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PronunciationSupportAccessGrants_Users_SubjectUserId",
                        column: x => x.SubjectUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserDailyQuests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    DailyQuestId = table.Column<int>(type: "integer", nullable: false),
                    Progress = table.Column<int>(type: "integer", nullable: false),
                    IsCompleted = table.Column<bool>(type: "boolean", nullable: false),
                    IsClaimed = table.Column<bool>(type: "boolean", nullable: false),
                    QuestDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserDailyQuests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserDailyQuests_DailyQuests_DailyQuestId",
                        column: x => x.DailyQuestId,
                        principalTable: "DailyQuests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserDailyQuests_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserGroups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedByUserId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserGroups", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserGroups_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    ItemId = table.Column<int>(type: "integer", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserItems_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserItems_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserOwnedPets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    PetId = table.Column<int>(type: "integer", nullable: false),
                    Level = table.Column<int>(type: "integer", nullable: false),
                    Experience = table.Column<int>(type: "integer", nullable: false),
                    LifetimeExperience = table.Column<long>(type: "bigint", nullable: false),
                    LevelPolicyVersion = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false),
                    IsFavorite = table.Column<bool>(type: "boolean", nullable: false),
                    CollectionPosition = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    AcquiredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    InitialLevel = table.Column<int>(type: "integer", nullable: false),
                    InitialExperience = table.Column<int>(type: "integer", nullable: false),
                    AcquisitionSource = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    AcquisitionReferenceId = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    AcquisitionOperationId = table.Column<Guid>(type: "uuid", nullable: true),
                    StarLevel = table.Column<int>(type: "integer", nullable: false),
                    StarProgress = table.Column<int>(type: "integer", nullable: false),
                    AssetStatus = table.Column<int>(type: "integer", nullable: false),
                    AssetVersion = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    CombatEligibleUntilUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserOwnedPets", x => x.Id);
                    table.CheckConstraint("CK_UserOwnedPets_AssetVersion", "\"AssetVersion\" >= 1");
                    table.ForeignKey(
                        name: "FK_UserOwnedPets_Pets_PetId",
                        column: x => x.PetId,
                        principalTable: "Pets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserOwnedPets_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VocabularySets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Title = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    Theme = table.Column<int>(type: "integer", nullable: false),
                    Description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    ImageUrl = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    DifficultyLevel = table.Column<int>(type: "integer", nullable: false),
                    DifficultyScore = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    ContentVersion = table.Column<long>(type: "bigint", nullable: false),
                    CreatedById = table.Column<int>(type: "integer", nullable: true),
                    IsPublic = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularySets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VocabularySets_Users_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VoiceConsentRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Decision = table.Column<int>(type: "integer", nullable: false),
                    DecidedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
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

            migrationBuilder.CreateTable(
                name: "AchievementInitializationRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    AchievementId = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    VerifiedProgress = table.Column<int>(type: "integer", nullable: true),
                    ReasonCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SourceVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    WindowStartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    WindowEndedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    InitializedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AchievementInitializationRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AchievementInitializationRecords_Achievements_AchievementId",
                        column: x => x.AchievementId,
                        principalTable: "Achievements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AchievementInitializationRecords_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GymLeaders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    AvatarUrl = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    BadgeName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    BadgeImageUrl = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    BadgeAchievementId = table.Column<int>(type: "integer", nullable: true),
                    Theme = table.Column<int>(type: "integer", nullable: false),
                    RequiredCefrLevel = table.Column<int>(type: "integer", nullable: false),
                    GymOrder = table.Column<int>(type: "integer", nullable: false),
                    XpThreshold = table.Column<int>(type: "integer", nullable: false),
                    VocabThreshold = table.Column<int>(type: "integer", nullable: false),
                    RequiredLevel = table.Column<int>(type: "integer", nullable: false),
                    RequiredSrsMasteredWords = table.Column<int>(type: "integer", nullable: false),
                    PrerequisiteGymLeaderId = table.Column<int>(type: "integer", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    UnlockCriteriaVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    RequiredMemoryState = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    XpReward = table.Column<int>(type: "integer", nullable: false),
                    QuestionCount = table.Column<int>(type: "integer", nullable: false),
                    CooldownHours = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GymLeaders", x => x.Id);
                    table.CheckConstraint("CK_GymLeaders_NoSelfPrerequisite", "\"PrerequisiteGymLeaderId\" IS NULL OR \"PrerequisiteGymLeaderId\" <> \"Id\"");
                    table.CheckConstraint("CK_GymLeaders_RequiredLevel", "\"RequiredLevel\" >= 1");
                    table.CheckConstraint("CK_GymLeaders_RequiredSrsMasteredWords", "\"RequiredSrsMasteredWords\" >= 0");
                    table.ForeignKey(
                        name: "FK_GymLeaders_Achievements_BadgeAchievementId",
                        column: x => x.BadgeAchievementId,
                        principalTable: "Achievements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_GymLeaders_GymLeaders_PrerequisiteGymLeaderId",
                        column: x => x.PrerequisiteGymLeaderId,
                        principalTable: "GymLeaders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserAchievements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AchievementId = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    ProgressValue = table.Column<int>(type: "integer", nullable: false),
                    IsCompleted = table.Column<bool>(type: "boolean", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsClaimed = table.Column<bool>(type: "boolean", nullable: false),
                    ClaimedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserAchievements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserAchievements_Achievements_AchievementId",
                        column: x => x.AchievementId,
                        principalTable: "Achievements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserAchievements_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AiVocabularyContentRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedByUserId = table.Column<int>(type: "integer", nullable: false),
                    RequestItemId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Headword = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    PartOfSpeech = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    OriginalContentJson = table.Column<string>(type: "text", nullable: false),
                    CurrentContentJson = table.Column<string>(type: "text", nullable: false),
                    OriginalContentSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    CurrentContentSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ContractVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ModelName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ModelVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PromptTemplateId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    QualityPolicyVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    GeneratedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ArchivedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    GenerationCostTokens = table.Column<int>(type: "integer", nullable: false),
                    ModerationStatus = table.Column<int>(type: "integer", nullable: false),
                    CurrentRevision = table.Column<int>(type: "integer", nullable: false),
                    RightsCleared = table.Column<bool>(type: "boolean", nullable: false),
                    ApprovedByUserId = table.Column<int>(type: "integer", nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    VocabularyId = table.Column<int>(type: "integer", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiVocabularyContentRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AiVocabularyContentRecords_Vocabularies_VocabularyId",
                        column: x => x.VocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "PronunciationAttempts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AudioAttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    VocabularyId = table.Column<int>(type: "integer", nullable: false),
                    AttemptTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Fingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    TargetAccent = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ReferenceTextSnapshot = table.Column<string>(type: "text", nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    QuotaPolicyVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Provider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProviderVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    FailureCode = table.Column<string>(type: "text", nullable: true),
                    Classification = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    ScoreCapReason = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    StreakDisposition = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    QualityFlagsJson = table.Column<string>(type: "text", nullable: true),
                    PhonemeFeedbackJson = table.Column<string>(type: "text", nullable: true),
                    AccuracyScore = table.Column<double>(type: "double precision", nullable: true),
                    FluencyScore = table.Column<double>(type: "double precision", nullable: true),
                    CompletenessScore = table.Column<double>(type: "double precision", nullable: true),
                    PronunciationScore = table.Column<double>(type: "double precision", nullable: true),
                    Result = table.Column<int>(type: "integer", nullable: true),
                    ConsecutivePerfectCount = table.Column<int>(type: "integer", nullable: false),
                    XpAwarded = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronunciationAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PronunciationAttempts_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PronunciationAttempts_Vocabularies_VocabularyId",
                        column: x => x.VocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PronunciationSkillEvidences",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    AudioAttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    VocabularyId = table.Column<int>(type: "integer", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TargetAccent = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AccuracyScore = table.Column<double>(type: "double precision", nullable: false),
                    FluencyScore = table.Column<double>(type: "double precision", nullable: false),
                    CompletenessScore = table.Column<double>(type: "double precision", nullable: false),
                    PronunciationScore = table.Column<double>(type: "double precision", nullable: false),
                    Classification = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ResultCode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ScoreCapReason = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AssessmentPolicyVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PublicationPolicyVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Provider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProviderVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EligibilityReasonCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ImpactDisposition = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ImpactReasonCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ImpactPolicyVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PayloadDigest = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ProcessedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronunciationSkillEvidences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PronunciationSkillEvidences_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PronunciationSkillEvidences_Vocabularies_VocabularyId",
                        column: x => x.VocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PronunciationSkillProfiles",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    VocabularyId = table.Column<int>(type: "integer", nullable: false),
                    TargetAccent = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AssessmentPolicyVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Provider = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProviderVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ImpactPolicyVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TotalEvidenceCount = table.Column<int>(type: "integer", nullable: false),
                    MasteredCount = table.Column<int>(type: "integer", nullable: false),
                    GoodCount = table.Column<int>(type: "integer", nullable: false),
                    NeedsPracticeCount = table.Column<int>(type: "integer", nullable: false),
                    SubstandardCount = table.Column<int>(type: "integer", nullable: false),
                    CurrentMasteredStreak = table.Column<int>(type: "integer", nullable: false),
                    LastPronunciationScore = table.Column<double>(type: "double precision", nullable: true),
                    LastClassification = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    LastEvidenceAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastEventId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronunciationSkillProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PronunciationSkillProfiles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PronunciationSkillProfiles_Vocabularies_VocabularyId",
                        column: x => x.VocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserVocabularyProgresses",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    VocabularyId = table.Column<int>(type: "integer", nullable: false),
                    CorrectAttempt = table.Column<int>(type: "integer", nullable: false),
                    TotalAttempt = table.Column<int>(type: "integer", nullable: false),
                    LastUpdated = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    NextReviewTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EasinessFactor = table.Column<double>(type: "double precision", nullable: false),
                    Interval = table.Column<int>(type: "integer", nullable: false),
                    Repetition = table.Column<int>(type: "integer", nullable: false),
                    LastGrade = table.Column<int>(type: "integer", nullable: false),
                    CorrectCount = table.Column<int>(type: "integer", nullable: false),
                    WrongCount = table.Column<int>(type: "integer", nullable: false),
                    RetentionScore = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    MemoryState = table.Column<string>(type: "text", nullable: false),
                    FirstLearnedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    MasteredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    InitialRecallCount = table.Column<int>(type: "integer", nullable: false),
                    InitialRecallCorrectCount = table.Column<int>(type: "integer", nullable: false),
                    LearningPracticeAttemptCount = table.Column<int>(type: "integer", nullable: false),
                    LearningPracticeSuccessCount = table.Column<int>(type: "integer", nullable: false),
                    RemediationAttemptCount = table.Column<int>(type: "integer", nullable: false),
                    RemediationSuccessCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserVocabularyProgresses", x => new { x.UserId, x.VocabularyId });
                    table.ForeignKey(
                        name: "FK_UserVocabularyProgresses_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserVocabularyProgresses_Vocabularies_VocabularyId",
                        column: x => x.VocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyRevisions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    VocabularyId = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Digest = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    SnapshotJson = table.Column<string>(type: "text", nullable: false),
                    AudioAssetId = table.Column<Guid>(type: "uuid", nullable: true),
                    ImageAssetId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorUserId = table.Column<int>(type: "integer", nullable: false),
                    ChangeSummary = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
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

            migrationBuilder.CreateTable(
                name: "VocabularyVariants",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    VocabularyId = table.Column<int>(type: "integer", nullable: false),
                    SourceVocabularyId = table.Column<int>(type: "integer", nullable: true),
                    Value = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NormalizedValue = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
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

            migrationBuilder.CreateTable(
                name: "UserGroupMembers",
                columns: table => new
                {
                    UserGroupId = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserGroupMembers", x => new { x.UserGroupId, x.UserId });
                    table.ForeignKey(
                        name: "FK_UserGroupMembers_UserGroups_UserGroupId",
                        column: x => x.UserGroupId,
                        principalTable: "UserGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserGroupMembers_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PetAcquisitionOperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    PetId = table.Column<int>(type: "integer", nullable: false),
                    SourceModule = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ReferenceEventId = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    OutcomeCode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    UserOwnedPetId = table.Column<int>(type: "integer", nullable: true),
                    InitialLevel = table.Column<int>(type: "integer", nullable: false),
                    InitialExperience = table.Column<int>(type: "integer", nullable: false),
                    InitialActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetAcquisitionOperations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PetAcquisitionOperations_UserOwnedPets_UserOwnedPetId",
                        column: x => x.UserOwnedPetId,
                        principalTable: "UserOwnedPets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "PetEvolutionOperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    UserOwnedPetId = table.Column<int>(type: "integer", nullable: false),
                    FromPetId = table.Column<int>(type: "integer", nullable: false),
                    ToPetId = table.Column<int>(type: "integer", nullable: false),
                    EvolutionItemId = table.Column<int>(type: "integer", nullable: false),
                    MaterialQuantity = table.Column<int>(type: "integer", nullable: false),
                    MaterialBefore = table.Column<int>(type: "integer", nullable: false),
                    MaterialAfter = table.Column<int>(type: "integer", nullable: false),
                    LevelSnapshot = table.Column<int>(type: "integer", nullable: false),
                    ExperienceSnapshot = table.Column<int>(type: "integer", nullable: false),
                    LifetimeExperienceSnapshot = table.Column<long>(type: "bigint", nullable: false),
                    PreviewDigest = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetEvolutionOperations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PetEvolutionOperations_UserOwnedPets_UserOwnedPetId",
                        column: x => x.UserOwnedPetId,
                        principalTable: "UserOwnedPets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PetExperienceLedgerEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    UserOwnedPetId = table.Column<int>(type: "integer", nullable: false),
                    PetIdSnapshot = table.Column<int>(type: "integer", nullable: false),
                    SourceModule = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ReferenceEventId = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ExperienceAwarded = table.Column<int>(type: "integer", nullable: false),
                    LevelBefore = table.Column<int>(type: "integer", nullable: false),
                    LevelAfter = table.Column<int>(type: "integer", nullable: false),
                    ExperienceBefore = table.Column<int>(type: "integer", nullable: false),
                    ExperienceAfter = table.Column<int>(type: "integer", nullable: false),
                    LifetimeExperienceBefore = table.Column<long>(type: "bigint", nullable: false),
                    LifetimeExperienceAfter = table.Column<long>(type: "bigint", nullable: false),
                    NextLevelExperienceRequired = table.Column<int>(type: "integer", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetExperienceLedgerEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PetExperienceLedgerEntries_UserOwnedPets_UserOwnedPetId",
                        column: x => x.UserOwnedPetId,
                        principalTable: "UserOwnedPets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LearningSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    FlowVersion = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    StartTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsCompleted = table.Column<bool>(type: "boolean", nullable: false),
                    CompletionSummaryJson = table.Column<string>(type: "text", nullable: true),
                    FinalizationConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    VocabularySetId = table.Column<int>(type: "integer", nullable: true),
                    PetId = table.Column<int>(type: "integer", nullable: true),
                    BuffPetId = table.Column<int>(type: "integer", nullable: true),
                    CatchRate = table.Column<double>(type: "double precision", nullable: true),
                    PetRewardPolicyVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PetRewardConfigVersion = table.Column<int>(type: "integer", nullable: true),
                    PetRewardConfigDigest = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    PetRewardConfigSnapshotJson = table.Column<string>(type: "text", nullable: true),
                    PetRewardRoll = table.Column<double>(type: "double precision", nullable: true),
                    PetRewardTotalWeight = table.Column<double>(type: "double precision", nullable: true),
                    PetRewardSelectedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    BuffName = table.Column<string>(type: "text", nullable: true),
                    BuffDescription = table.Column<string>(type: "text", nullable: true),
                    BuffIcon = table.Column<string>(type: "text", nullable: true),
                    PetXpMultiplier = table.Column<double>(type: "double precision", nullable: false),
                    PetCatchBonus = table.Column<double>(type: "double precision", nullable: false),
                    PetHintShield = table.Column<bool>(type: "boolean", nullable: false),
                    PetReducePenalty = table.Column<bool>(type: "boolean", nullable: false),
                    PetSnapshotContractVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    PetEffectPolicyVersion = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    PetEffectCompositionVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    PetEffectsEmergencyDisabled = table.Column<bool>(type: "boolean", nullable: false),
                    PetEffectSnapshottedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PetEffectValidUntilUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AppliedPetEffectsJson = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LearningSessions_Pets_PetId",
                        column: x => x.PetId,
                        principalTable: "Pets",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LearningSessions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LearningSessions_VocabularySets_VocabularySetId",
                        column: x => x.VocabularySetId,
                        principalTable: "VocabularySets",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SetRewardConfigurations",
                columns: table => new
                {
                    VocabularySetId = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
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

            migrationBuilder.CreateTable(
                name: "SetRewardPets",
                columns: table => new
                {
                    VocabularySetId = table.Column<int>(type: "integer", nullable: false),
                    PetId = table.Column<int>(type: "integer", nullable: false),
                    DropRate = table.Column<double>(type: "double precision", nullable: false),
                    ConfigVersion = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SetRewardPets", x => new { x.PetId, x.VocabularySetId });
                    table.ForeignKey(
                        name: "FK_SetRewardPets_Pets_PetId",
                        column: x => x.PetId,
                        principalTable: "Pets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SetRewardPets_VocabularySets_VocabularySetId",
                        column: x => x.VocabularySetId,
                        principalTable: "VocabularySets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SetVocabularies",
                columns: table => new
                {
                    VocabularySetId = table.Column<int>(type: "integer", nullable: false),
                    VocabularyId = table.Column<int>(type: "integer", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    OverrideMeaning = table.Column<string>(type: "text", nullable: true),
                    OverrideExampleSentence = table.Column<string>(type: "text", nullable: true),
                    OverridePronunciation = table.Column<string>(type: "text", nullable: true),
                    OverrideDescription = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SetVocabularies", x => new { x.VocabularySetId, x.VocabularyId });
                    table.ForeignKey(
                        name: "FK_SetVocabularies_Vocabularies_VocabularyId",
                        column: x => x.VocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SetVocabularies_VocabularySets_VocabularySetId",
                        column: x => x.VocabularySetId,
                        principalTable: "VocabularySets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserVocabularySets",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    VocabularySetId = table.Column<int>(type: "integer", nullable: false),
                    TotalCompletedSession = table.Column<int>(type: "integer", nullable: false),
                    IsCompleted = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserVocabularySets", x => new { x.UserId, x.VocabularySetId });
                    table.ForeignKey(
                        name: "FK_UserVocabularySets_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserVocabularySets_VocabularySets_VocabularySetId",
                        column: x => x.VocabularySetId,
                        principalTable: "VocabularySets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BattleSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ChallengerUserId = table.Column<int>(type: "integer", nullable: false),
                    OpponentUserId = table.Column<int>(type: "integer", nullable: true),
                    GymLeaderId = table.Column<int>(type: "integer", nullable: true),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StateChangedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RetryOutcomeCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    RetryAvailableAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RetryPolicyVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    StaminaRefundRequired = table.Column<bool>(type: "boolean", nullable: false),
                    ResourceDisposition = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    RulesetVersion = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    RulesetSnapshotJson = table.Column<string>(type: "text", nullable: false),
                    RulesetDigest = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    QuestionSetContractVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    QuestionSetContentVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    QuestionGradingPolicyVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    TotalQuestions = table.Column<int>(type: "integer", nullable: false),
                    CurrentRound = table.Column<int>(type: "integer", nullable: false),
                    ChallengerCorrect = table.Column<int>(type: "integer", nullable: false),
                    OpponentCorrect = table.Column<int>(type: "integer", nullable: false),
                    ChallengerTotalScore = table.Column<int>(type: "integer", nullable: false),
                    OpponentTotalScore = table.Column<int>(type: "integer", nullable: false),
                    ChallengerWon = table.Column<bool>(type: "boolean", nullable: true),
                    ChallengerPetIds = table.Column<string>(type: "text", nullable: true),
                    OpponentPetIds = table.Column<string>(type: "text", nullable: true),
                    ChallengerFormationDigest = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    OpponentFormationDigest = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    FormationPolicyVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    FormationSnapshotVersion = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    FormationSnapshotJson = table.Column<string>(type: "text", nullable: false),
                    FormationSnapshotDigest = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    FormationSnapshottedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RoomCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    P1Ready = table.Column<bool>(type: "boolean", nullable: false),
                    P2Ready = table.Column<bool>(type: "boolean", nullable: false),
                    P1ConnectionId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    P2ConnectionId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BattleSessions", x => x.Id);
                    table.CheckConstraint("CK_BattleSessions_FormationSnapshotBoundary", "\"Status\" = 0 OR (\"FormationSnapshotJson\" <> '' AND \"FormationSnapshotDigest\" <> '' AND \"FormationSnapshotVersion\" <> '')");
                    table.CheckConstraint("CK_BattleSessions_QuestionSetContractBoundary", "\"Status\" = 0 OR (\"QuestionSetContractVersion\" <> '' AND \"QuestionSetContentVersion\" <> '' AND \"QuestionGradingPolicyVersion\" <> '')");
                    table.ForeignKey(
                        name: "FK_BattleSessions_GymLeaders_GymLeaderId",
                        column: x => x.GymLeaderId,
                        principalTable: "GymLeaders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BattleSessions_Users_ChallengerUserId",
                        column: x => x.ChallengerUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BattleSessions_Users_OpponentUserId",
                        column: x => x.OpponentUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GymLeaderPets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    GymLeaderId = table.Column<int>(type: "integer", nullable: false),
                    PetId = table.Column<int>(type: "integer", nullable: false),
                    SlotIndex = table.Column<int>(type: "integer", nullable: false),
                    Nickname = table.Column<string>(type: "text", nullable: true),
                    BotAccuracy = table.Column<double>(type: "double precision", nullable: false),
                    BotAvgResponseMs = table.Column<int>(type: "integer", nullable: false),
                    Level = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GymLeaderPets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GymLeaderPets_GymLeaders_GymLeaderId",
                        column: x => x.GymLeaderId,
                        principalTable: "GymLeaders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GymLeaderPets_Pets_PetId",
                        column: x => x.PetId,
                        principalTable: "Pets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserGymProgresses",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    GymLeaderId = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    TotalAttempts = table.Column<int>(type: "integer", nullable: false),
                    LastAttemptAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DefeatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    BestScore = table.Column<int>(type: "integer", nullable: false),
                    FirstClearedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FirstClearEventId = table.Column<Guid>(type: "uuid", nullable: true),
                    BestStarRating = table.Column<int>(type: "integer", nullable: false),
                    TotalClearsCount = table.Column<int>(type: "integer", nullable: false),
                    ClearPolicyVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    FirstClearRewardDisposition = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    RetryAvailableAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastBattleOutcomeAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastBattleOutcomeCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    RetryPolicyVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    UnlockEventId = table.Column<Guid>(type: "uuid", nullable: true),
                    UnlockedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UnlockTriggerSource = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    UnlockCriteriaVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    UnlockEvidenceJson = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserGymProgresses", x => new { x.UserId, x.GymLeaderId });
                    table.CheckConstraint("CK_UserGymProgresses_BestScore", "\"BestScore\" >= 0 AND \"BestScore\" <= 100");
                    table.CheckConstraint("CK_UserGymProgresses_BestStarRating", "\"BestStarRating\" >= 0 AND \"BestStarRating\" <= 3");
                    table.CheckConstraint("CK_UserGymProgresses_FirstClearEvent", "\"FirstClearEventId\" IS NULL OR \"FirstClearedAtUtc\" IS NOT NULL");
                    table.CheckConstraint("CK_UserGymProgresses_TotalClearsCount", "\"TotalClearsCount\" >= 0");
                    table.ForeignKey(
                        name: "FK_UserGymProgresses_GymLeaders_GymLeaderId",
                        column: x => x.GymLeaderId,
                        principalTable: "GymLeaders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserGymProgresses_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AchievementUnlockRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserAchievementId = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    AchievementId = table.Column<int>(type: "integer", nullable: false),
                    ProgressValueAtUnlock = table.Column<int>(type: "integer", nullable: false),
                    UnlockedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AchievementUnlockRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AchievementUnlockRecords_UserAchievements_UserAchievementId",
                        column: x => x.UserAchievementId,
                        principalTable: "UserAchievements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AiContentRebaseCommitRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AiVocabularyContentRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConflictId = table.Column<Guid>(type: "uuid", nullable: false),
                    BaseVersionDigest = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    TargetVersionDigest = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RebasedByUserId = table.Column<int>(type: "integer", nullable: false),
                    ResolvedFieldsJson = table.Column<string>(type: "text", nullable: false),
                    CommittedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiContentRebaseCommitRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AiContentRebaseCommitRecords_AiVocabularyContentRecords_AiV~",
                        column: x => x.AiVocabularyContentRecordId,
                        principalTable: "AiVocabularyContentRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AiContentRebaseCommitRecords_Users_RebasedByUserId",
                        column: x => x.RebasedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AiVocabularyContentRevisions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AiVocabularyContentRecordId = table.Column<Guid>(type: "uuid", nullable: false),
                    RevisionNumber = table.Column<int>(type: "integer", nullable: false),
                    Action = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ActorUserId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ContentSnapshotJson = table.Column<string>(type: "text", nullable: false),
                    ContentSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RightsCleared = table.Column<bool>(type: "boolean", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DecisionCategory = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "OTHER")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiVocabularyContentRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AiVocabularyContentRevisions_AiVocabularyContentRecords_AiV~",
                        column: x => x.AiVocabularyContentRecordId,
                        principalTable: "AiVocabularyContentRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PetDuplicateClaims",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AcquisitionOperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    PetId = table.Column<int>(type: "integer", nullable: false),
                    UserOwnedPetId = table.Column<int>(type: "integer", nullable: false),
                    PolicyVersion = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RaritySnapshot = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    StarLevelSnapshot = table.Column<int>(type: "integer", nullable: false),
                    StarUnits = table.Column<int>(type: "integer", nullable: false),
                    GrowthMaterialAmount = table.Column<int>(type: "integer", nullable: false),
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ResolutionOperationId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResolutionAction = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ResolvedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetDuplicateClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PetDuplicateClaims_PetAcquisitionOperations_AcquisitionOper~",
                        column: x => x.AcquisitionOperationId,
                        principalTable: "PetAcquisitionOperations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PetDuplicateClaims_UserOwnedPets_UserOwnedPetId",
                        column: x => x.UserOwnedPetId,
                        principalTable: "UserOwnedPets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AnswerRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SubmissionId = table.Column<Guid>(type: "uuid", nullable: false),
                    VocabularyId = table.Column<int>(type: "integer", nullable: false),
                    LearningSessionId = table.Column<int>(type: "integer", nullable: false),
                    QuestionType = table.Column<int>(type: "integer", nullable: false),
                    QuestionPhase = table.Column<int>(type: "integer", nullable: true),
                    FlowVersion = table.Column<int>(type: "integer", nullable: true),
                    StageIndexBefore = table.Column<int>(type: "integer", nullable: true),
                    Answer = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsCorrect = table.Column<bool>(type: "boolean", nullable: false),
                    CorrectAnswerSnapshot = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    ResultingLevel = table.Column<int>(type: "integer", nullable: false),
                    IsVocabularyCompleted = table.Column<bool>(type: "boolean", nullable: false),
                    HintCount = table.Column<int>(type: "integer", nullable: false),
                    ResponseTimeSeconds = table.Column<double>(type: "double precision", nullable: false),
                    CatchRateAfter = table.Column<double>(type: "double precision", nullable: true),
                    PetEffectBoundaryPolicyVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    PetEffectPolicyVersion = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    PetEffectCompositionVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AppliedPetEffectsJson = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnswerRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AnswerRecords_LearningSessions_LearningSessionId",
                        column: x => x.LearningSessionId,
                        principalTable: "LearningSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AnswerRecords_Vocabularies_VocabularyId",
                        column: x => x.VocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BattleRounds",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BattleSessionId = table.Column<int>(type: "integer", nullable: false),
                    RoundIndex = table.Column<int>(type: "integer", nullable: false),
                    VocabularyId = table.Column<int>(type: "integer", nullable: false),
                    P1Score = table.Column<int>(type: "integer", nullable: true),
                    P1AnswerMs = table.Column<int>(type: "integer", nullable: true),
                    P1Correct = table.Column<bool>(type: "boolean", nullable: false),
                    P1Answer = table.Column<string>(type: "text", nullable: true),
                    P2Score = table.Column<int>(type: "integer", nullable: true),
                    P2AnswerMs = table.Column<int>(type: "integer", nullable: true),
                    P2Correct = table.Column<bool>(type: "boolean", nullable: false),
                    P2Answer = table.Column<string>(type: "text", nullable: true),
                    DamageDealt = table.Column<int>(type: "integer", nullable: false),
                    DamagedPlayer = table.Column<int>(type: "integer", nullable: false),
                    TypeMultiplier = table.Column<double>(type: "double precision", nullable: false),
                    ActivatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    P1ComboCount = table.Column<int>(type: "integer", nullable: false),
                    P2ComboCount = table.Column<int>(type: "integer", nullable: false),
                    P1Critical = table.Column<bool>(type: "boolean", nullable: false),
                    P2Critical = table.Column<bool>(type: "boolean", nullable: false),
                    P1SpeedMultiplier = table.Column<double>(type: "double precision", nullable: false),
                    P2SpeedMultiplier = table.Column<double>(type: "double precision", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ResolvedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BattleRounds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BattleRounds_BattleSessions_BattleSessionId",
                        column: x => x.BattleSessionId,
                        principalTable: "BattleSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BattleRounds_Vocabularies_VocabularyId",
                        column: x => x.VocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BattlePetStates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BattleSessionId = table.Column<int>(type: "integer", nullable: false),
                    PlayerIndex = table.Column<int>(type: "integer", nullable: false),
                    SlotIndex = table.Column<int>(type: "integer", nullable: false),
                    UserOwnedPetId = table.Column<int>(type: "integer", nullable: true),
                    GymLeaderPetId = table.Column<int>(type: "integer", nullable: true),
                    PetIdSnapshot = table.Column<int>(type: "integer", nullable: true),
                    LevelSnapshot = table.Column<int>(type: "integer", nullable: true),
                    StarLevelSnapshot = table.Column<int>(type: "integer", nullable: false),
                    AssetVersionSnapshot = table.Column<long>(type: "bigint", nullable: true),
                    AssetStatusSnapshot = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    CombatEligibleUntilUtcSnapshot = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    BaseMaxHpSnapshot = table.Column<int>(type: "integer", nullable: false),
                    AttackPowerSnapshot = table.Column<int>(type: "integer", nullable: false),
                    RaritySnapshot = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    SnapshotPolicyVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    StatPolicyVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AssetVerificationContractVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    AssetVerifiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AssetVerificationValidUntilUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PetEffectPolicyVersion = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    PetEffectCompositionVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    PetEffectBoundaryPolicyVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    PetEffectSnapshotJson = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    PetEffectsEmergencyDisabled = table.Column<bool>(type: "boolean", nullable: false),
                    SnapshottedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DisplayName = table.Column<string>(type: "text", nullable: false),
                    ImageUrl = table.Column<string>(type: "text", nullable: true),
                    ImageAssetVersionSnapshot = table.Column<int>(type: "integer", nullable: true),
                    PetType = table.Column<int>(type: "integer", nullable: false),
                    SecondaryPetType = table.Column<int>(type: "integer", nullable: true),
                    MaxHp = table.Column<int>(type: "integer", nullable: false),
                    CurrentHp = table.Column<int>(type: "integer", nullable: false),
                    IsFainted = table.Column<bool>(type: "boolean", nullable: false),
                    FaintedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BattlePetStates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BattlePetStates_BattleSessions_BattleSessionId",
                        column: x => x.BattleSessionId,
                        principalTable: "BattleSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BattlePetStates_GymLeaderPets_GymLeaderPetId",
                        column: x => x.GymLeaderPetId,
                        principalTable: "GymLeaderPets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BattlePetStates_UserOwnedPets_UserOwnedPetId",
                        column: x => x.UserOwnedPetId,
                        principalTable: "UserOwnedPets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OwnedPetVariants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserOwnedPetId = table.Column<int>(type: "integer", nullable: false),
                    ClaimId = table.Column<Guid>(type: "uuid", nullable: false),
                    VariantNumber = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OwnedPetVariants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OwnedPetVariants_PetDuplicateClaims_ClaimId",
                        column: x => x.ClaimId,
                        principalTable: "PetDuplicateClaims",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OwnedPetVariants_UserOwnedPets_UserOwnedPetId",
                        column: x => x.UserOwnedPetId,
                        principalTable: "UserOwnedPets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PetDuplicateLedgerEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimId = table.Column<Guid>(type: "uuid", nullable: false),
                    ResolutionOperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    PetId = table.Column<int>(type: "integer", nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Action = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    UnitCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Amount = table.Column<int>(type: "integer", nullable: false),
                    BeforeValue = table.Column<int>(type: "integer", nullable: false),
                    AfterValue = table.Column<int>(type: "integer", nullable: false),
                    StarLevelBefore = table.Column<int>(type: "integer", nullable: true),
                    StarLevelAfter = table.Column<int>(type: "integer", nullable: true),
                    PolicyVersion = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetDuplicateLedgerEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PetDuplicateLedgerEntries_PetDuplicateClaims_ClaimId",
                        column: x => x.ClaimId,
                        principalTable: "PetDuplicateClaims",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SessionVocabularies",
                columns: table => new
                {
                    LearningSessionId = table.Column<int>(type: "integer", nullable: false),
                    VocabularyId = table.Column<int>(type: "integer", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    CurrentStageIndex = table.Column<int>(type: "integer", nullable: false),
                    InitialRecallAnswerRecordId = table.Column<int>(type: "integer", nullable: true),
                    InitialRecallAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    InitialRecallCorrect = table.Column<bool>(type: "boolean", nullable: true),
                    InitialRecallGrade = table.Column<int>(type: "integer", nullable: true),
                    InitialRecallGradingPolicyVersion = table.Column<int>(type: "integer", nullable: true),
                    InitialRecallGradeReason = table.Column<int>(type: "integer", nullable: true),
                    IsCompleted = table.Column<bool>(type: "boolean", nullable: false),
                    ContentRevisionDigest = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    ContentSnapshotJson = table.Column<string>(type: "text", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionVocabularies", x => new { x.LearningSessionId, x.VocabularyId });
                    table.ForeignKey(
                        name: "FK_SessionVocabularies_AnswerRecords_InitialRecallAnswerRecord~",
                        column: x => x.InitialRecallAnswerRecordId,
                        principalTable: "AnswerRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SessionVocabularies_LearningSessions_LearningSessionId",
                        column: x => x.LearningSessionId,
                        principalTable: "LearningSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SessionVocabularies_Vocabularies_VocabularyId",
                        column: x => x.VocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyReviewHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    VocabularyId = table.Column<int>(type: "integer", nullable: false),
                    InitialRecallAnswerRecordId = table.Column<int>(type: "integer", nullable: true),
                    ReviewTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsCorrect = table.Column<bool>(type: "boolean", nullable: false),
                    ResponseTimeSeconds = table.Column<double>(type: "double precision", nullable: false),
                    HintCount = table.Column<int>(type: "integer", nullable: false),
                    Grade = table.Column<int>(type: "integer", nullable: false),
                    GradingPolicyVersion = table.Column<int>(type: "integer", nullable: true),
                    GradeReason = table.Column<int>(type: "integer", nullable: true),
                    SrsPolicyVersion = table.Column<int>(type: "integer", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    EaseFactorBefore = table.Column<double>(type: "double precision", nullable: false),
                    EaseFactorAfter = table.Column<double>(type: "double precision", nullable: false),
                    IntervalBefore = table.Column<int>(type: "integer", nullable: false),
                    IntervalAfter = table.Column<int>(type: "integer", nullable: false),
                    NextReviewBefore = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NextReviewAfter = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyReviewHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VocabularyReviewHistories_AnswerRecords_InitialRecallAnswer~",
                        column: x => x.InitialRecallAnswerRecordId,
                        principalTable: "AnswerRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VocabularyReviewHistories_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VocabularyReviewHistories_Vocabularies_VocabularyId",
                        column: x => x.VocabularyId,
                        principalTable: "Vocabularies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "PetEffectCatalogReleases",
                columns: new[] { "Id", "ApprovalNote", "ApprovedAtUtc", "ApprovedByUserId", "AssetMutationPolicy", "BalanceSimulationDecision", "BalanceSimulationFingerprint", "BalanceSimulationPolicyVersion", "CreatedAtUtc", "EffectiveFromUtc", "EffectiveUntilUtc", "EmergencyDisableReason", "EmergencyDisabledAtUtc", "EmergencyDisabledByUserId", "GovernanceContractVersion", "IsEmergencyDisabled", "RowVersion", "Version" },
                values: new object[] { 1, null, null, null, null, null, null, null, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, null, null, false, null, "PET-EFFECTS-1.0.0" });

            migrationBuilder.InsertData(
                table: "SystemConfigurations",
                columns: new[] { "Key", "Category", "DataType", "Description", "IsLiveEditable", "LastUpdatedAt", "LastUpdatedBy", "MaxValue", "MinValue", "Value" },
                values: new object[,]
                {
                    { "AdminAppLogo", "GENERAL", "String", "Logo URL for the Admin portal", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759222012/egg-logo_pflvdz.png" },
                    { "AdminAppName", "GENERAL", "String", "Application name for the Admin portal", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "VocaMon Admin" },
                    { "AllowGoogleLogin", "GENERAL", "Boolean", "Enable or disable Google OAuth registration and login", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "true" },
                    { "AllowRegistration", "GENERAL", "Boolean", "Allow new users to register on the platform", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "true" },
                    { "AppDisplayName", "GENERAL", "String", "Application display name shown to users in the UI", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "VocaMon" },
                    { "CatchRateWrongPenalty", "GAME_BALANCE", "Float", "Penalty applied to catch rate for each wrong answer (e.g. 0.05 = 5%)", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 1.0, 0.0, "0.05" },
                    { "ContactEmail", "GENERAL", "String", "Support/contact email address shown to users", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "support@vocamon.online" },
                    { "FacebookUrl", "GENERAL", "String", "Official Facebook Fanpage link", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "https://www.facebook.com/giidavibe/" },
                    { "FooterCopyright", "GENERAL", "String", "Copyright text shown in the Web App footer", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "© 2026 VocaMon. All rights reserved." },
                    { "LogRetentionDays", "SYSTEM", "Integer", "Number of days to keep system logs before auto-deleting", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "7" },
                    { "MaintenanceMode", "GENERAL", "Boolean", "Show maintenance notice to regular users (does not affect admins)", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "false" },
                    { "MaxGroupSize", "GENERAL", "Integer", "Maximum number of members allowed in a single user group", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "50" },
                    { "ReviewBaseAP", "GAME_BALANCE", "Integer", "Base AP rewarded for completing a review session", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 1000.0, 0.0, "3" },
                    { "SrsDefaultEf", "SRS", "Float", "Initial Ease Factor assigned to new vocabulary progress", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 4.0, 1.3, "2.5" },
                    { "SrsInitialInterval1", "SRS", "Integer", "First interval in days for SM-2", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 30.0, 0.0, "1" },
                    { "SrsInitialInterval2", "SRS", "Integer", "Second interval in days for SM-2", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 90.0, 1.0, "6" },
                    { "SrsMasteredIntervalDays", "SRS", "Integer", "Minimum interval in days for a vocabulary to be considered mastered", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 365.0, 7.0, "21" },
                    { "SrsMaxEf", "SRS", "Float", "Maximum Ease Factor for SM-2 Algorithm", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 5.0, 1.3, "4.0" },
                    { "SrsMinEf", "SRS", "Float", "Minimum Ease Factor for SM-2 Algorithm", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 3.0, 1.0, "1.3" },
                    { "SrsPolicyVersion", "SRS", "Integer", "Automatically incremented whenever SRS algorithm settings change", false, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, 1.0, "1" },
                    { "SrsRetentionBonusMax", "SRS", "Float", "Maximum retention score bonus from repetitions", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 100.0, 0.0, "20" },
                    { "SrsRetentionBonusPerRepetition", "SRS", "Float", "Retention score bonus per successful repetition", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 10.0, 0.0, "2" },
                    { "WebAppFavicon", "GENERAL", "String", "Favicon URL for the client Web App", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759222012/egg-logo_pflvdz.png" },
                    { "WebAppLogo", "GENERAL", "String", "Logo URL for the client Web App", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759222012/egg-logo_pflvdz.png" },
                    { "WebAppName", "GENERAL", "String", "Application name for the client Web App", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "VocaMon" },
                    { "WebAppSubtitle", "GENERAL", "String", "Subtitle/Slogan for the client Web App", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", null, null, "Học từ vựng cùng thú cưng" },
                    { "WordsPerSession", "LEARNING", "Integer", "Number of vocabulary items included in each learning or review session", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 30.0, 1.0, "5" },
                    { "XpRewardNewSession", "GAME_BALANCE", "Integer", "XP rewarded for completing a learning session with new words", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 10000.0, 0.0, "20" },
                    { "XpRewardReviewSession", "GAME_BALANCE", "Integer", "XP rewarded for completing a review session", true, new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "System", 10000.0, 0.0, "100" }
                });

            migrationBuilder.InsertData(
                table: "PetEffectDefinitions",
                columns: new[] { "Id", "ApplicationOrder", "CatalogReleaseId", "Code", "ConsumerModule", "CreatedAtUtc", "Description", "DisplayName", "MaximumValue", "MinimumValue", "MissingBehavior", "MissingValue", "Unit", "UpdatedAtUtc" },
                values: new object[,]
                {
                    { 1, 100, 1, "LEARNING_XP_MULTIPLIER", "M03", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Canonical definition for learning xp multiplier.", "Learning XP multiplier", 1.4m, 1m, "USE_BASELINE", 1m, "MULTIPLIER", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 2, 200, 1, "CATCH_RATE_BONUS", "M03", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Canonical definition for catch-rate bonus.", "Catch-rate bonus", 0.2m, 0m, "NO_EFFECT", null, "RATIO_DELTA", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 3, 300, 1, "SESSION_HINT_SHIELD", "M03", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Canonical definition for session hint shield.", "Session hint shield", 1m, 0m, "NO_EFFECT", null, "COUNT", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 4, 400, 1, "WRONG_ANSWER_PENALTY_SHIELD", "M03", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Canonical definition for wrong-answer penalty shield.", "Wrong-answer penalty shield", 1m, 0m, "NO_EFFECT", null, "COUNT", new DateTime(2024, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AchievementInitializationRecords_AchievementId",
                table: "AchievementInitializationRecords",
                column: "AchievementId");

            migrationBuilder.CreateIndex(
                name: "IX_AchievementInitializationRecords_UserId_AchievementId",
                table: "AchievementInitializationRecords",
                columns: new[] { "UserId", "AchievementId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Achievements_ConditionType_TierGroupCode_TierOrder",
                table: "Achievements",
                columns: new[] { "ConditionType", "TierGroupCode", "TierOrder" },
                unique: true,
                filter: "\"TierGroupCode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Achievements_ItemId",
                table: "Achievements",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Achievements_SeasonCode",
                table: "Achievements",
                column: "SeasonCode");

            migrationBuilder.CreateIndex(
                name: "IX_AchievementUnlockRecords_UserAchievementId",
                table: "AchievementUnlockRecords",
                column: "UserAchievementId");

            migrationBuilder.CreateIndex(
                name: "IX_AchievementUnlockRecords_UserId_AchievementId",
                table: "AchievementUnlockRecords",
                columns: new[] { "UserId", "AchievementId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActivityLogs_Action",
                table: "ActivityLogs",
                column: "Action");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityLogs_Timestamp",
                table: "ActivityLogs",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityLogs_UserId",
                table: "ActivityLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AiContentGovernanceAuditLogs_Action_OccurredAtUtc",
                table: "AiContentGovernanceAuditLogs",
                columns: new[] { "Action", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AiContentRebaseCommitRecords_AiVocabularyContentRecordId_Co~",
                table: "AiContentRebaseCommitRecords",
                columns: new[] { "AiVocabularyContentRecordId", "CommittedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AiContentRebaseCommitRecords_ConflictId",
                table: "AiContentRebaseCommitRecords",
                column: "ConflictId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AiContentRebaseCommitRecords_RebasedByUserId",
                table: "AiContentRebaseCommitRecords",
                column: "RebasedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AiContentRejectionBlocks_NormalizedHeadword_PartOfSpeech",
                table: "AiContentRejectionBlocks",
                columns: new[] { "NormalizedHeadword", "PartOfSpeech" });

            migrationBuilder.CreateIndex(
                name: "IX_AiProviderUsageRecords_PeriodMonth_ProviderCode_Status",
                table: "AiProviderUsageRecords",
                columns: new[] { "PeriodMonth", "ProviderCode", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_AiProviderUsageRecords_StartedAtUtc",
                table: "AiProviderUsageRecords",
                column: "StartedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_AiVocabularyContentRecords_ModerationStatus_ExpiresAtUtc",
                table: "AiVocabularyContentRecords",
                columns: new[] { "ModerationStatus", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AiVocabularyContentRecords_ModerationStatus_GeneratedAtUtc",
                table: "AiVocabularyContentRecords",
                columns: new[] { "ModerationStatus", "GeneratedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AiVocabularyContentRecords_VocabularyId",
                table: "AiVocabularyContentRecords",
                column: "VocabularyId",
                unique: true,
                filter: "\"VocabularyId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AiVocabularyContentRevisions_AiVocabularyContentRecordId_Re~",
                table: "AiVocabularyContentRevisions",
                columns: new[] { "AiVocabularyContentRecordId", "RevisionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AnswerRecords_LearningSessionId_SubmissionId",
                table: "AnswerRecords",
                columns: new[] { "LearningSessionId", "SubmissionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AnswerRecords_LearningSessionId_VocabularyId_QuestionType",
                table: "AnswerRecords",
                columns: new[] { "LearningSessionId", "VocabularyId", "QuestionType" });

            migrationBuilder.CreateIndex(
                name: "IX_AnswerRecords_VocabularyId",
                table: "AnswerRecords",
                column: "VocabularyId");

            migrationBuilder.CreateIndex(
                name: "IX_BattlePetStates_BattleSessionId_PlayerIndex_SlotIndex",
                table: "BattlePetStates",
                columns: new[] { "BattleSessionId", "PlayerIndex", "SlotIndex" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BattlePetStates_GymLeaderPetId",
                table: "BattlePetStates",
                column: "GymLeaderPetId");

            migrationBuilder.CreateIndex(
                name: "IX_BattlePetStates_UserOwnedPetId",
                table: "BattlePetStates",
                column: "UserOwnedPetId");

            migrationBuilder.CreateIndex(
                name: "IX_BattleRounds_BattleSessionId_RoundIndex",
                table: "BattleRounds",
                columns: new[] { "BattleSessionId", "RoundIndex" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BattleRounds_VocabularyId",
                table: "BattleRounds",
                column: "VocabularyId");

            migrationBuilder.CreateIndex(
                name: "IX_BattleSessions_ChallengerUserId_Status",
                table: "BattleSessions",
                columns: new[] { "ChallengerUserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_BattleSessions_GymLeaderId",
                table: "BattleSessions",
                column: "GymLeaderId");

            migrationBuilder.CreateIndex(
                name: "IX_BattleSessions_OpponentUserId",
                table: "BattleSessions",
                column: "OpponentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_BattleSessions_Status_ExpiresAtUtc",
                table: "BattleSessions",
                columns: new[] { "Status", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_BattleSessions_OneActivePvePerUser",
                table: "BattleSessions",
                column: "ChallengerUserId",
                unique: true,
                filter: "\"Type\" = 0 AND \"Status\" IN (0, 1, 4)");

            migrationBuilder.CreateIndex(
                name: "IX_CombatRulesetVersions_IsActive",
                table: "CombatRulesetVersions",
                column: "IsActive",
                unique: true,
                filter: "\"IsActive\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_CombatRulesetVersions_Version",
                table: "CombatRulesetVersions",
                column: "Version",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContentDecisionAppealEvents_AppealId_OccurredAtUtc",
                table: "ContentDecisionAppealEvents",
                columns: new[] { "AppealId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ContentDecisionAppealEvents_AppealId_OperationId",
                table: "ContentDecisionAppealEvents",
                columns: new[] { "AppealId", "OperationId" },
                unique: true,
                filter: "\"OperationId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ContentDecisionAppeals_AiVocabularyContentRecordId_Decision~",
                table: "ContentDecisionAppeals",
                columns: new[] { "AiVocabularyContentRecordId", "DecisionRevision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContentDecisionAppeals_State_SubmittedAtUtc",
                table: "ContentDecisionAppeals",
                columns: new[] { "State", "SubmittedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_GymLeaderPets_GymLeaderId_SlotIndex",
                table: "GymLeaderPets",
                columns: new[] { "GymLeaderId", "SlotIndex" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GymLeaderPets_PetId",
                table: "GymLeaderPets",
                column: "PetId");

            migrationBuilder.CreateIndex(
                name: "IX_GymLeaders_BadgeAchievementId",
                table: "GymLeaders",
                column: "BadgeAchievementId");

            migrationBuilder.CreateIndex(
                name: "IX_GymLeaders_IsActive_GymOrder",
                table: "GymLeaders",
                columns: new[] { "IsActive", "GymOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_GymLeaders_PrerequisiteGymLeaderId",
                table: "GymLeaders",
                column: "PrerequisiteGymLeaderId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningAssets_Sha256",
                table: "LearningAssets",
                column: "Sha256");

            migrationBuilder.CreateIndex(
                name: "IX_LearningSessionCompletedOutboxMessages_SessionId",
                table: "LearningSessionCompletedOutboxMessages",
                column: "SessionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LearningSessions_PetId",
                table: "LearningSessions",
                column: "PetId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningSessions_UserId",
                table: "LearningSessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningSessions_VocabularySetId",
                table: "LearningSessions",
                column: "VocabularySetId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId",
                table: "Notifications",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_OwnedPetVariants_ClaimId",
                table: "OwnedPetVariants",
                column: "ClaimId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OwnedPetVariants_UserOwnedPetId_VariantNumber",
                table: "OwnedPetVariants",
                columns: new[] { "UserOwnedPetId", "VariantNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetAcquisitionOperations_SourceModule_ReferenceEventId",
                table: "PetAcquisitionOperations",
                columns: new[] { "SourceModule", "ReferenceEventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetAcquisitionOperations_UserOwnedPetId",
                table: "PetAcquisitionOperations",
                column: "UserOwnedPetId");

            migrationBuilder.CreateIndex(
                name: "IX_PetActiveSelectionOperations_UserId_CompletedAtUtc",
                table: "PetActiveSelectionOperations",
                columns: new[] { "UserId", "CompletedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PetDuplicateClaims_AcquisitionOperationId",
                table: "PetDuplicateClaims",
                column: "AcquisitionOperationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetDuplicateClaims_UserId_State_CreatedAtUtc",
                table: "PetDuplicateClaims",
                columns: new[] { "UserId", "State", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PetDuplicateClaims_UserOwnedPetId",
                table: "PetDuplicateClaims",
                column: "UserOwnedPetId");

            migrationBuilder.CreateIndex(
                name: "IX_PetDuplicateLedgerEntries_ClaimId",
                table: "PetDuplicateLedgerEntries",
                column: "ClaimId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetDuplicateLedgerEntries_ResolutionOperationId",
                table: "PetDuplicateLedgerEntries",
                column: "ResolutionOperationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetEffectCatalogReleases_EffectiveFromUtc",
                table: "PetEffectCatalogReleases",
                column: "EffectiveFromUtc",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetEffectCatalogReleases_Version",
                table: "PetEffectCatalogReleases",
                column: "Version",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetEffectDefinitions_CatalogReleaseId_Code",
                table: "PetEffectDefinitions",
                columns: new[] { "CatalogReleaseId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetEffectDefinitions_CatalogReleaseId_ConsumerModule_Applic~",
                table: "PetEffectDefinitions",
                columns: new[] { "CatalogReleaseId", "ConsumerModule", "ApplicationOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetEvolutionOperations_UserOwnedPetId_CompletedAtUtc",
                table: "PetEvolutionOperations",
                columns: new[] { "UserOwnedPetId", "CompletedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PetExperienceLedgerEntries_SourceModule_ReferenceEventId",
                table: "PetExperienceLedgerEntries",
                columns: new[] { "SourceModule", "ReferenceEventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PetExperienceLedgerEntries_UserOwnedPetId_CreatedAtUtc",
                table: "PetExperienceLedgerEntries",
                columns: new[] { "UserOwnedPetId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PetImageAssets_PetId",
                table: "PetImageAssets",
                column: "PetId",
                unique: true,
                filter: "\"Status\" = 'ACTIVE'");

            migrationBuilder.CreateIndex(
                name: "IX_PetImageAssets_PetId_Version",
                table: "PetImageAssets",
                columns: new[] { "PetId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationAttempts_UserId_AttemptTime_Status",
                table: "PronunciationAttempts",
                columns: new[] { "UserId", "AttemptTime", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationAttempts_UserId_AudioAttemptId",
                table: "PronunciationAttempts",
                columns: new[] { "UserId", "AudioAttemptId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationAttempts_UserId_Result",
                table: "PronunciationAttempts",
                columns: new[] { "UserId", "Result" });

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationAttempts_UserId_VocabularyId_AttemptTime",
                table: "PronunciationAttempts",
                columns: new[] { "UserId", "VocabularyId", "AttemptTime" });

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationAttempts_VocabularyId",
                table: "PronunciationAttempts",
                column: "VocabularyId");

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationHistoryAccessAudits_ActorUserId_OccurredAtUtc",
                table: "PronunciationHistoryAccessAudits",
                columns: new[] { "ActorUserId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationHistoryAccessAudits_EventHash",
                table: "PronunciationHistoryAccessAudits",
                column: "EventHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationHistoryAccessAudits_EventId",
                table: "PronunciationHistoryAccessAudits",
                column: "EventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationHistoryAccessAudits_PreviousEventHash",
                table: "PronunciationHistoryAccessAudits",
                column: "PreviousEventHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationHistoryAccessAudits_SubjectUserId_OccurredAtUtc",
                table: "PronunciationHistoryAccessAudits",
                columns: new[] { "SubjectUserId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillEvidences_AudioAttemptId",
                table: "PronunciationSkillEvidences",
                column: "AudioAttemptId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillEvidences_EventId",
                table: "PronunciationSkillEvidences",
                column: "EventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillEvidences_UserId_VocabularyId_OccurredAtU~",
                table: "PronunciationSkillEvidences",
                columns: new[] { "UserId", "VocabularyId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillEvidences_VocabularyId",
                table: "PronunciationSkillEvidences",
                column: "VocabularyId");

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillInboxClaims_ConsumerId_EventId",
                table: "PronunciationSkillInboxClaims",
                columns: new[] { "ConsumerId", "EventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillInboxClaims_ConsumerId_Source_AudioAttemp~",
                table: "PronunciationSkillInboxClaims",
                columns: new[] { "ConsumerId", "Source", "AudioAttemptId", "EventType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillProfiles_UserId_VocabularyId_TargetAccent~",
                table: "PronunciationSkillProfiles",
                columns: new[] { "UserId", "VocabularyId", "TargetAccent", "AssessmentPolicyVersion", "Provider", "ProviderVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillProfiles_VocabularyId",
                table: "PronunciationSkillProfiles",
                column: "VocabularyId");

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillQuarantineRecords_ConsumerId_EventId_Payl~",
                table: "PronunciationSkillQuarantineRecords",
                columns: new[] { "ConsumerId", "EventId", "PayloadDigest", "ReasonCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSkillQuarantineRecords_Status_LastSeenAtUtc",
                table: "PronunciationSkillQuarantineRecords",
                columns: new[] { "Status", "LastSeenAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PronunciationSupportAccessGrants_SubjectUserId_VocabularyId~",
                table: "PronunciationSupportAccessGrants",
                columns: new[] { "SubjectUserId", "VocabularyId", "CaseReference", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PveRoomFirstClearedOutboxMessages_BattleSessionId",
                table: "PveRoomFirstClearedOutboxMessages",
                column: "BattleSessionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PveRoomFirstClearedOutboxMessages_EventId",
                table: "PveRoomFirstClearedOutboxMessages",
                column: "EventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PveRoomFirstClearedOutboxMessages_UserId_GymLeaderId",
                table: "PveRoomFirstClearedOutboxMessages",
                columns: new[] { "UserId", "GymLeaderId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RoomUnlockedOutboxMessages_EventId",
                table: "RoomUnlockedOutboxMessages",
                column: "EventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RoomUnlockedOutboxMessages_UserId_RoomId",
                table: "RoomUnlockedOutboxMessages",
                columns: new[] { "UserId", "RoomId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SessionVocabularies_InitialRecallAnswerRecordId",
                table: "SessionVocabularies",
                column: "InitialRecallAnswerRecordId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SessionVocabularies_VocabularyId",
                table: "SessionVocabularies",
                column: "VocabularyId");

            migrationBuilder.CreateIndex(
                name: "IX_SetMutationOutboxMessages_RetryAtUtc_OccurredAtUtc",
                table: "SetMutationOutboxMessages",
                columns: new[] { "RetryAtUtc", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SetMutationOutboxMessages_VocabularySetId_ContentVersion",
                table: "SetMutationOutboxMessages",
                columns: new[] { "VocabularySetId", "ContentVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SetRewardConfigurationMutations_VocabularySetId_ResultVersi~",
                table: "SetRewardConfigurationMutations",
                columns: new[] { "VocabularySetId", "ResultVersion" });

            migrationBuilder.CreateIndex(
                name: "IX_SetRewardPets_VocabularySetId",
                table: "SetRewardPets",
                column: "VocabularySetId");

            migrationBuilder.CreateIndex(
                name: "IX_SetVocabularies_Order",
                table: "SetVocabularies",
                column: "Order");

            migrationBuilder.CreateIndex(
                name: "IX_SetVocabularies_VocabularyId",
                table: "SetVocabularies",
                column: "VocabularyId");

            migrationBuilder.CreateIndex(
                name: "IX_SetVocabularies_VocabularySetId",
                table: "SetVocabularies",
                column: "VocabularySetId");

            migrationBuilder.CreateIndex(
                name: "IX_UserAchievements_AchievementId",
                table: "UserAchievements",
                column: "AchievementId");

            migrationBuilder.CreateIndex(
                name: "IX_UserAchievements_UserId_AchievementId",
                table: "UserAchievements",
                columns: new[] { "UserId", "AchievementId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserDailyQuests_DailyQuestId",
                table: "UserDailyQuests",
                column: "DailyQuestId");

            migrationBuilder.CreateIndex(
                name: "IX_UserDailyQuests_UserId_DailyQuestId_QuestDate",
                table: "UserDailyQuests",
                columns: new[] { "UserId", "DailyQuestId", "QuestDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserGroupMembers_UserId",
                table: "UserGroupMembers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserGroups_CreatedByUserId",
                table: "UserGroups",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserGroups_Name",
                table: "UserGroups",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_UserGymProgresses_FirstClearEventId",
                table: "UserGymProgresses",
                column: "FirstClearEventId",
                unique: true,
                filter: "\"FirstClearEventId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserGymProgresses_GymLeaderId",
                table: "UserGymProgresses",
                column: "GymLeaderId");

            migrationBuilder.CreateIndex(
                name: "IX_UserGymProgresses_UnlockEventId",
                table: "UserGymProgresses",
                column: "UnlockEventId",
                unique: true,
                filter: "\"UnlockEventId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserGymProgresses_UserId_Status",
                table: "UserGymProgresses",
                columns: new[] { "UserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_UserItems_ItemId",
                table: "UserItems",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_UserItems_UserId_ItemId",
                table: "UserItems",
                columns: new[] { "UserId", "ItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserOwnedPets_PetId",
                table: "UserOwnedPets",
                column: "PetId");

            migrationBuilder.CreateIndex(
                name: "IX_UserOwnedPets_UserId",
                table: "UserOwnedPets",
                column: "UserId",
                unique: true,
                filter: "\"IsActive\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_UserOwnedPets_UserId_PetId",
                table: "UserOwnedPets",
                columns: new[] { "UserId", "PetId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_ExternalLoginProvider_ExternalLoginProviderKey",
                table: "Users",
                columns: new[] { "ExternalLoginProvider", "ExternalLoginProviderKey" },
                unique: true,
                filter: "\"ExternalLoginProvider\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserVocabularyProgresses_VocabularyId",
                table: "UserVocabularyProgresses",
                column: "VocabularyId");

            migrationBuilder.CreateIndex(
                name: "IX_UserVocabularySets_VocabularySetId",
                table: "UserVocabularySets",
                column: "VocabularySetId");

            migrationBuilder.CreateIndex(
                name: "IX_Vocabularies_ImageAssetId",
                table: "Vocabularies",
                column: "ImageAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_Vocabularies_PartOfSpeech_CEFRLevel",
                table: "Vocabularies",
                columns: new[] { "PartOfSpeech", "CEFRLevel" });

            migrationBuilder.CreateIndex(
                name: "IX_Vocabularies_PronunciationAssetId",
                table: "Vocabularies",
                column: "PronunciationAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_Vocabularies_ReplacementVocabularyId",
                table: "Vocabularies",
                column: "ReplacementVocabularyId");

            migrationBuilder.CreateIndex(
                name: "IX_Vocabularies_RetirementStatus_PublicationStatus",
                table: "Vocabularies",
                columns: new[] { "RetirementStatus", "PublicationStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_Vocabularies_Word",
                table: "Vocabularies",
                column: "Word");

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
                name: "IX_VocabularyAssetReplacementOperations_VocabularyId_OccurredA~",
                table: "VocabularyAssetReplacementOperations",
                columns: new[] { "VocabularyId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyLifecycleOperations_SourceVocabularyId_OccurredAt~",
                table: "VocabularyLifecycleOperations",
                columns: new[] { "SourceVocabularyId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyReviewHistories_InitialRecallAnswerRecordId",
                table: "VocabularyReviewHistories",
                column: "InitialRecallAnswerRecordId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyReviewHistories_UserId",
                table: "VocabularyReviewHistories",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyReviewHistories_VocabularyId",
                table: "VocabularyReviewHistories",
                column: "VocabularyId");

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

            migrationBuilder.CreateIndex(
                name: "IX_VocabularySets_CreatedById",
                table: "VocabularySets",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_VocabularySets_IsPublic",
                table: "VocabularySets",
                column: "IsPublic");

            migrationBuilder.CreateIndex(
                name: "IX_VocabularySets_Theme_DifficultyLevel_CreatedAt",
                table: "VocabularySets",
                columns: new[] { "Theme", "DifficultyLevel", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_VocabularySets_Title",
                table: "VocabularySets",
                column: "Title");

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyVariants_NormalizedValue",
                table: "VocabularyVariants",
                column: "NormalizedValue",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyVariants_VocabularyId",
                table: "VocabularyVariants",
                column: "VocabularyId");

            migrationBuilder.CreateIndex(
                name: "IX_VoiceConsentRecords_UserId_PolicyVersion_Id",
                table: "VoiceConsentRecords",
                columns: new[] { "UserId", "PolicyVersion", "Id" });

            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION tr_battlesessions_immutableformationsnapshot()
                RETURNS TRIGGER AS $$
                BEGIN
                    IF OLD."Status" <> 0 THEN
                        IF (NEW."FormationSnapshotJson" IS DISTINCT FROM OLD."FormationSnapshotJson")
                           OR (NEW."FormationSnapshotDigest" IS DISTINCT FROM OLD."FormationSnapshotDigest")
                           OR (NEW."FormationSnapshotVersion" IS DISTINCT FROM OLD."FormationSnapshotVersion")
                           OR (NEW."FormationSnapshottedAtUtc" IS DISTINCT FROM OLD."FormationSnapshottedAtUtc")
                        THEN
                            RAISE EXCEPTION 'Formation snapshot is immutable after MATCH_INIT.'
                                USING ERRCODE = 'check_violation';
                        END IF;
                    END IF;

                    RETURN NEW;
                END;
                $$ LANGUAGE plpgsql;

                DROP TRIGGER IF EXISTS "TR_BattleSessions_ImmutableFormationSnapshot" ON "BattleSessions";

                CREATE TRIGGER "TR_BattleSessions_ImmutableFormationSnapshot"
                BEFORE UPDATE ON "BattleSessions"
                FOR EACH ROW
                EXECUTE FUNCTION tr_battlesessions_immutableformationsnapshot();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "TR_BattleSessions_ImmutableFormationSnapshot" ON "BattleSessions";
                DROP FUNCTION IF EXISTS tr_battlesessions_immutableformationsnapshot();
                """);

            migrationBuilder.DropTable(
                name: "AchievementInitializationRecords");

            migrationBuilder.DropTable(
                name: "AchievementUnlockRecords");

            migrationBuilder.DropTable(
                name: "ActivityLogs");

            migrationBuilder.DropTable(
                name: "AiContentGovernanceAuditLogs");

            migrationBuilder.DropTable(
                name: "AiContentRebaseCommitRecords");

            migrationBuilder.DropTable(
                name: "AiContentRejectionBlocks");

            migrationBuilder.DropTable(
                name: "AiProviderUsageRecords");

            migrationBuilder.DropTable(
                name: "AiVocabularyContentRevisions");

            migrationBuilder.DropTable(
                name: "BattlePetStates");

            migrationBuilder.DropTable(
                name: "BattleRounds");

            migrationBuilder.DropTable(
                name: "CombatRulesetVersions");

            migrationBuilder.DropTable(
                name: "ContentDecisionAppealEvents");

            migrationBuilder.DropTable(
                name: "ContentDecisionAppeals");

            migrationBuilder.DropTable(
                name: "LearningSessionCompletedOutboxMessages");

            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "OwnedPetVariants");

            migrationBuilder.DropTable(
                name: "PetActiveSelectionOperations");

            migrationBuilder.DropTable(
                name: "PetCollectionStates");

            migrationBuilder.DropTable(
                name: "PetDuplicateLedgerEntries");

            migrationBuilder.DropTable(
                name: "PetEffectDefinitions");

            migrationBuilder.DropTable(
                name: "PetEvolutionOperations");

            migrationBuilder.DropTable(
                name: "PetExperienceLedgerEntries");

            migrationBuilder.DropTable(
                name: "PetGrowthMaterialBalances");

            migrationBuilder.DropTable(
                name: "PetImageAssets");

            migrationBuilder.DropTable(
                name: "PronunciationAttempts");

            migrationBuilder.DropTable(
                name: "PronunciationHistoryAccessAudits");

            migrationBuilder.DropTable(
                name: "PronunciationSkillEvidences");

            migrationBuilder.DropTable(
                name: "PronunciationSkillInboxClaims");

            migrationBuilder.DropTable(
                name: "PronunciationSkillProfiles");

            migrationBuilder.DropTable(
                name: "PronunciationSkillQuarantineRecords");

            migrationBuilder.DropTable(
                name: "PronunciationSupportAccessGrants");

            migrationBuilder.DropTable(
                name: "PveRoomFirstClearedOutboxMessages");

            migrationBuilder.DropTable(
                name: "RoomUnlockedOutboxMessages");

            migrationBuilder.DropTable(
                name: "SessionVocabularies");

            migrationBuilder.DropTable(
                name: "SetMutationConsumerCursors");

            migrationBuilder.DropTable(
                name: "SetMutationInboxClaims");

            migrationBuilder.DropTable(
                name: "SetMutationOutboxMessages");

            migrationBuilder.DropTable(
                name: "SetRewardConfigurationMutations");

            migrationBuilder.DropTable(
                name: "SetRewardConfigurations");

            migrationBuilder.DropTable(
                name: "SetRewardPets");

            migrationBuilder.DropTable(
                name: "SetVocabularies");

            migrationBuilder.DropTable(
                name: "SystemConfigurations");

            migrationBuilder.DropTable(
                name: "SystemLogs");

            migrationBuilder.DropTable(
                name: "UserDailyQuests");

            migrationBuilder.DropTable(
                name: "UserGroupMembers");

            migrationBuilder.DropTable(
                name: "UserGymProgresses");

            migrationBuilder.DropTable(
                name: "UserItems");

            migrationBuilder.DropTable(
                name: "UserVocabularyProgresses");

            migrationBuilder.DropTable(
                name: "UserVocabularySets");

            migrationBuilder.DropTable(
                name: "VocabularyAssetReplacementAudits");

            migrationBuilder.DropTable(
                name: "VocabularyAssetReplacementOperations");

            migrationBuilder.DropTable(
                name: "VocabularyLifecycleOperations");

            migrationBuilder.DropTable(
                name: "VocabularyReviewHistories");

            migrationBuilder.DropTable(
                name: "VocabularyRevisions");

            migrationBuilder.DropTable(
                name: "VocabularyVariants");

            migrationBuilder.DropTable(
                name: "VoiceConsentRecords");

            migrationBuilder.DropTable(
                name: "UserAchievements");

            migrationBuilder.DropTable(
                name: "AiVocabularyContentRecords");

            migrationBuilder.DropTable(
                name: "GymLeaderPets");

            migrationBuilder.DropTable(
                name: "BattleSessions");

            migrationBuilder.DropTable(
                name: "PetDuplicateClaims");

            migrationBuilder.DropTable(
                name: "PetEffectCatalogReleases");

            migrationBuilder.DropTable(
                name: "DailyQuests");

            migrationBuilder.DropTable(
                name: "UserGroups");

            migrationBuilder.DropTable(
                name: "AnswerRecords");

            migrationBuilder.DropTable(
                name: "GymLeaders");

            migrationBuilder.DropTable(
                name: "PetAcquisitionOperations");

            migrationBuilder.DropTable(
                name: "LearningSessions");

            migrationBuilder.DropTable(
                name: "Vocabularies");

            migrationBuilder.DropTable(
                name: "Achievements");

            migrationBuilder.DropTable(
                name: "UserOwnedPets");

            migrationBuilder.DropTable(
                name: "VocabularySets");

            migrationBuilder.DropTable(
                name: "LearningAssets");

            migrationBuilder.DropTable(
                name: "Items");

            migrationBuilder.DropTable(
                name: "Pets");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}

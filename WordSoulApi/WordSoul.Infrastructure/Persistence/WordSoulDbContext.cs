using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Infrastructure.Persistence
{
    public partial class WordSoulDbContext(DbContextOptions<WordSoulDbContext> options,
        IDistributedCache? setMutationCache = null) : DbContext(options)
    {
        private readonly IDistributedCache? _setMutationCache = setMutationCache;
        public DbSet<SetMutationOutboxMessage> SetMutationOutboxMessages { get; set; }
        public DbSet<SetMutationInboxClaim> SetMutationInboxClaims { get; set; }
        public DbSet<SetMutationConsumerCursor> SetMutationConsumerCursors { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<VocabularySet> VocabularySets { get; set; }
        public DbSet<Vocabulary> Vocabularies { get; set; }
        public DbSet<VocabularyVariant> VocabularyVariants { get; set; }
        public DbSet<VocabularyLifecycleOperation> VocabularyLifecycleOperations { get; set; }
        public DbSet<LearningAsset> LearningAssets { get; set; }
        public DbSet<LearningSessionCompletedOutboxMessage> LearningSessionCompletedOutboxMessages { get; set; }
        public DbSet<VocabularyRevision> VocabularyRevisions { get; set; }
        public DbSet<VocabularyAssetReplacementOperation> VocabularyAssetReplacementOperations { get; set; }
        public DbSet<VocabularyAssetReplacementAudit> VocabularyAssetReplacementAudits { get; set; }
        public DbSet<AnswerRecord> AnswerRecords { get; set; }
        public DbSet<Pet> Pets { get; set; }
        public DbSet<PetImageAsset> PetImageAssets { get; set; }
        public DbSet<LearningSession> LearningSessions { get; set; }
        public DbSet<UserVocabularySet> UserVocabularySets { get; set; }
        public DbSet<SetVocabulary> SetVocabularies { get; set; }
        public DbSet<SessionVocabulary> SessionVocabularies { get; set; }
        public DbSet<UserVocabularyProgress> UserVocabularyProgresses { get; set; }
        public DbSet<UserOwnedPet> UserOwnedPets { get; set; }
        public DbSet<PetAcquisitionOperation> PetAcquisitionOperations { get; set; }
        public DbSet<PetDuplicateClaim> PetDuplicateClaims { get; set; }
        public DbSet<PetDuplicateLedgerEntry> PetDuplicateLedgerEntries { get; set; }
        public DbSet<OwnedPetVariant> OwnedPetVariants { get; set; }
        public DbSet<PetGrowthMaterialBalance> PetGrowthMaterialBalances { get; set; }
        public DbSet<PetGrowthMaterialLedgerEntry> PetGrowthMaterialLedgerEntries { get; set; }
        public DbSet<UserStreakFreezeHistory> UserStreakFreezeHistories { get; set; }
        public DbSet<PetExperienceLedgerEntry> PetExperienceLedgerEntries { get; set; }
        public DbSet<PetEvolutionOperation> PetEvolutionOperations { get; set; }
        public DbSet<PetActiveSelectionOperation> PetActiveSelectionOperations { get; set; }
        public DbSet<PetCollectionState> PetCollectionStates { get; set; }
        public DbSet<PetEffectDefinition> PetEffectDefinitions { get; set; }
        public DbSet<PetEffectCatalogRelease> PetEffectCatalogReleases { get; set; }
        public DbSet<SetRewardPet> SetRewardPets { get; set; }
        public DbSet<SetRewardConfiguration> SetRewardConfigurations { get; set; }
        public DbSet<SetRewardConfigurationMutation> SetRewardConfigurationMutations { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<ActivityLog> ActivityLogs { get; set; }
        public DbSet<Item> Items { get; set; }
        public DbSet<UserItem> UserItems { get; set; }
        public DbSet<Achievement> Achievements { get; set; }
        public DbSet<UserAchievement> UserAchievements { get; set; }
        public DbSet<AchievementUnlockRecord> AchievementUnlockRecords { get; set; }
        public DbSet<AchievementInitializationRecord> AchievementInitializationRecords { get; set; }
        public DbSet<VocabularyReviewHistory> VocabularyReviewHistories { get; set; }
        public DbSet<DailyQuest> DailyQuests { get; set; }
        public DbSet<UserDailyQuest> UserDailyQuests { get; set; }

        // ── Gym Leader Progression System ────────────────
        public DbSet<GymLeader> GymLeaders { get; set; }
        public DbSet<GymLeaderPet> GymLeaderPets { get; set; }
        public DbSet<UserGymProgress> UserGymProgresses { get; set; }
        public DbSet<RoomUnlockedOutboxMessage> RoomUnlockedOutboxMessages { get; set; }
        public DbSet<PveRoomFirstClearedOutboxMessage> PveRoomFirstClearedOutboxMessages { get; set; }
        public DbSet<BattleSession> BattleSessions { get; set; }
        public DbSet<BattleRound> BattleRounds { get; set; }
        public DbSet<BattlePetState> BattlePetStates { get; set; }
        public DbSet<CombatRulesetVersion> CombatRulesetVersions { get; set; }

        // ── System Configuration ──────────────────────────────
        public DbSet<SystemConfiguration> SystemConfigurations { get; set; }
        // ── User Groups ──────────────────────────────────
        public DbSet<UserGroup> UserGroups { get; set; }
        public DbSet<UserGroupMember> UserGroupMembers { get; set; }
        public DbSet<SystemLog> SystemLogs { get; set; }

        // ── Pronunciation Practice ─────────────────────────────────
        public DbSet<PronunciationAttempt> PronunciationAttempts { get; set; }
        public DbSet<VoiceConsentRecord> VoiceConsentRecords { get; set; }
        public DbSet<PronunciationSupportAccessGrant> PronunciationSupportAccessGrants { get; set; }
        public DbSet<PronunciationHistoryAccessAudit> PronunciationHistoryAccessAudits { get; set; }
        public DbSet<PronunciationSkillProfile> PronunciationSkillProfiles { get; set; }
        public DbSet<PronunciationSkillEvidence> PronunciationSkillEvidences { get; set; }
        public DbSet<PronunciationSkillInboxClaim> PronunciationSkillInboxClaims { get; set; }
        public DbSet<PronunciationSkillQuarantineRecord> PronunciationSkillQuarantineRecords { get; set; }
        public DbSet<AiVocabularyContentRecord> AiVocabularyContentRecords { get; set; }
        public DbSet<AiVocabularyContentRevision> AiVocabularyContentRevisions { get; set; }
        public DbSet<AiContentGovernanceAuditLog> AiContentGovernanceAuditLogs { get; set; }
        public DbSet<AiContentRejectionBlock> AiContentRejectionBlocks { get; set; }
        public DbSet<AiProviderUsageRecord> AiProviderUsageRecords { get; set; }
        public DbSet<UserBudgetProfile> UserBudgetProfiles { get; set; }
        public DbSet<UserMonthlyUsageSummary> UserMonthlyUsageSummaries { get; set; }
        public DbSet<UserUsageLedgerEntry> UserUsageLedgerEntries { get; set; }
        public DbSet<AiContentRebaseCommitRecord> AiContentRebaseCommitRecords { get; set; }
        public DbSet<ContentDecisionAppeal> ContentDecisionAppeals { get; set; }
        public DbSet<ContentDecisionAppealEvent> ContentDecisionAppealEvents { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            var isNpgsql = Database.IsNpgsql();
            modelBuilder.Entity<SetMutationOutboxMessage>(entity =>
            {
                entity.HasKey(m => m.EventId);
                entity.Property(m => m.ContractVersion).HasMaxLength(60);
                entity.Property(m => m.MutationType).HasMaxLength(200);
                entity.HasIndex(m => new { m.VocabularySetId, m.ContentVersion }).IsUnique();
                entity.HasIndex(m => new { m.RetryAtUtc, m.OccurredAtUtc });
            });
            modelBuilder.Entity<SetMutationInboxClaim>(entity =>
            {
                entity.HasKey(m => new { m.EventId, m.Consumer });
                entity.Property(m => m.Consumer).HasMaxLength(10);
            });
            modelBuilder.Entity<SetMutationConsumerCursor>(entity =>
            {
                entity.HasKey(m => new { m.VocabularySetId, m.Consumer });
                entity.Property(m => m.Consumer).HasMaxLength(10);
            });
            // Additional model configurations can go here

            modelBuilder.Entity<ActivityLog>()
            .HasOne(al => al.User)
            .WithMany()
            .HasForeignKey(al => al.UserId)
            .OnDelete(DeleteBehavior.Cascade);  // Cascade: deleting user removes their activity logs

            // Đảm bảo unique constraint trên ( LearningSessionId, QuizQuestionId, QuestionType)
            modelBuilder.Entity<AnswerRecord>()
                .HasIndex(ar => new { ar.LearningSessionId, ar.VocabularyId, ar.QuestionType });


            //Vocabulary 1 - N AnserRecord relationship
            modelBuilder.Entity<Vocabulary>()
                .HasMany(v => v.AnswerRecords)
                .WithOne(q => q.Vocabulary)
                .HasForeignKey(q => q.VocabularyId)
                .OnDelete(DeleteBehavior.Cascade); // Cascade delete if vocabulary is deleted

            modelBuilder.Entity<Vocabulary>().Property(v => v.PronunciationAudioSourceUrl).HasMaxLength(600);
            modelBuilder.Entity<Vocabulary>().Property(v => v.PronunciationAudioLicense).HasMaxLength(50);
            modelBuilder.Entity<Vocabulary>().Property(v => v.PronunciationAudioLicenseUrl).HasMaxLength(300);
            modelBuilder.Entity<Vocabulary>().Property(v => v.PronunciationAudioAttribution).HasMaxLength(300);
            modelBuilder.Entity<Vocabulary>().Property(v => v.PronunciationAudioSourceSha1).HasMaxLength(40);
            modelBuilder.Entity<Vocabulary>().Property(v => v.QualityScore).HasPrecision(5, 2);
            modelBuilder.Entity<Vocabulary>().Property(v => v.AssetRevisionDigest)
                .HasMaxLength(64).IsFixedLength();
            modelBuilder.Entity<Vocabulary>()
                .HasOne(v => v.ReplacementVocabulary)
                .WithMany()
                .HasForeignKey(v => v.ReplacementVocabularyId)
                .OnDelete(DeleteBehavior.Restrict);
            ConfigureConcurrencyToken<Vocabulary>(modelBuilder, v => v.RowVersion);
            modelBuilder.Entity<Vocabulary>().HasIndex(v => new { v.RetirementStatus, v.PublicationStatus });
            modelBuilder.Entity<Vocabulary>()
                .HasOne<LearningAsset>()
                .WithMany()
                .HasForeignKey(v => v.PronunciationAssetId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Vocabulary>()
                .HasOne<LearningAsset>()
                .WithMany()
                .HasForeignKey(v => v.ImageAssetId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<VocabularyVariant>(entity =>
            {
                entity.HasKey(variant => variant.Id);
                entity.Property(variant => variant.Value).HasMaxLength(100).IsRequired();
                entity.Property(variant => variant.NormalizedValue).HasMaxLength(100).IsRequired();
                entity.Property(variant => variant.PolicyVersion).HasMaxLength(80).IsRequired();
                entity.HasIndex(variant => variant.NormalizedValue).IsUnique();
                entity.HasOne(variant => variant.Vocabulary)
                    .WithMany(vocabulary => vocabulary.Variants)
                    .HasForeignKey(variant => variant.VocabularyId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<VocabularyLifecycleOperation>(entity =>
            {
                entity.HasKey(operation => operation.OperationId);
                entity.Property(operation => operation.Action).HasMaxLength(30).IsRequired();
                entity.Property(operation => operation.PayloadFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
                entity.Property(operation => operation.ImpactClassification).HasMaxLength(40).IsRequired();
                entity.Property(operation => operation.PolicyVersion).HasMaxLength(80).IsRequired();
                entity.HasIndex(operation => new { operation.SourceVocabularyId, operation.OccurredAtUtc });
            });

            modelBuilder.Entity<LearningAsset>(entity =>
            {
                entity.HasKey(asset => asset.Id);
                entity.Property(asset => asset.Uri).HasMaxLength(2048).IsRequired();
                entity.Property(asset => asset.Sha256).HasMaxLength(64).IsFixedLength().IsRequired();
                entity.Property(asset => asset.MimeType).HasMaxLength(100).IsRequired();
                entity.Property(asset => asset.LicenseType).HasMaxLength(100).IsRequired();
                entity.Property(asset => asset.Attribution).HasMaxLength(500);
                entity.HasIndex(asset => asset.Sha256);
            });

            modelBuilder.Entity<VocabularyRevision>(entity =>
            {
                entity.HasKey(revision => revision.Id);
                entity.Property(revision => revision.Digest).HasMaxLength(64).IsFixedLength().IsRequired();
                entity.Property(revision => revision.SnapshotJson).IsRequired();
                entity.Property(revision => revision.ChangeSummary).HasMaxLength(300).IsRequired();
                entity.Property(revision => revision.PolicyVersion).HasMaxLength(80).IsRequired();
                entity.HasIndex(revision => new { revision.VocabularyId, revision.Version }).IsUnique();
                entity.HasOne(revision => revision.Vocabulary)
                    .WithMany(vocabulary => vocabulary.Revisions)
                    .HasForeignKey(revision => revision.VocabularyId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<LearningAsset>().WithMany()
                    .HasForeignKey(revision => revision.AudioAssetId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<LearningAsset>().WithMany()
                    .HasForeignKey(revision => revision.ImageAssetId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<VocabularyAssetReplacementOperation>(entity =>
            {
                entity.HasKey(operation => operation.OperationId);
                entity.Property(operation => operation.PayloadFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
                entity.Property(operation => operation.ResultingRevisionDigest).HasMaxLength(64).IsFixedLength().IsRequired();
                entity.Property(operation => operation.PolicyVersion).HasMaxLength(80).IsRequired();
                entity.Property(operation => operation.PreviousQualityScore).HasPrecision(5, 2);
                entity.Property(operation => operation.ResultingQualityScore).HasPrecision(5, 2);
                entity.HasIndex(operation => new { operation.VocabularyId, operation.OccurredAtUtc });
                entity.HasOne<LearningAsset>().WithMany()
                    .HasForeignKey(operation => operation.OldAssetId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<LearningAsset>().WithMany()
                    .HasForeignKey(operation => operation.NewAssetId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<VocabularyAssetReplacementAudit>(entity =>
            {
                entity.HasKey(audit => audit.Id);
                entity.Property(audit => audit.EventCode).HasMaxLength(40).IsRequired();
                entity.Property(audit => audit.ReasonCode).HasMaxLength(80).IsRequired();
                entity.Property(audit => audit.PayloadFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
                entity.HasIndex(audit => new { audit.OperationId, audit.EventCode }).IsUnique();
                entity.HasIndex(audit => new { audit.VocabularyId, audit.OccurredAtUtc });
                // Deliberately no actor/asset FK: audit evidence must survive account or asset lifecycle changes.
            });

            modelBuilder.Entity<AiVocabularyContentRecord>(entity =>
            {
                entity.HasKey(record => record.Id);
                entity.Property(record => record.RequestItemId).HasMaxLength(64).IsRequired();
                entity.Property(record => record.Headword).HasMaxLength(80).IsRequired();
                entity.Property(record => record.PartOfSpeech).HasMaxLength(30).IsRequired();
                entity.Property(record => record.OriginalContentJson).IsRequired();
                entity.Property(record => record.CurrentContentJson).IsRequired();
                entity.Property(record => record.OriginalContentSha256).HasMaxLength(64).IsFixedLength().IsRequired();
                entity.Property(record => record.CurrentContentSha256).HasMaxLength(64).IsFixedLength().IsRequired();
                entity.Property(record => record.ContractVersion).HasMaxLength(100).IsRequired();
                entity.Property(record => record.ModelName).HasMaxLength(100).IsRequired();
                entity.Property(record => record.ModelVersion).HasMaxLength(100).IsRequired();
                entity.Property(record => record.PromptTemplateId).HasMaxLength(100).IsRequired();
                entity.Property(record => record.QualityPolicyVersion).HasMaxLength(100).IsRequired();
                ConfigureConcurrencyToken<AiVocabularyContentRecord>(modelBuilder, record => record.RowVersion);
                entity.HasIndex(record => new { record.ModerationStatus, record.GeneratedAtUtc });
                entity.HasIndex(record => new { record.ModerationStatus, record.ExpiresAtUtc });
                entity.HasIndex(record => record.VocabularyId).IsUnique().HasFilter(SqlDialectHelper.AdaptSql("[VocabularyId] IS NOT NULL", isNpgsql));
                entity.HasMany(record => record.Revisions)
                    .WithOne(revision => revision.Record)
                    .HasForeignKey(revision => revision.AiVocabularyContentRecordId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne<Vocabulary>()
                    .WithOne(vocabulary => vocabulary.AiVocabularyContentRecord)
                    .HasForeignKey<AiVocabularyContentRecord>(record => record.VocabularyId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<AiContentGovernanceAuditLog>(entity =>
            {
                entity.HasKey(log => log.Id);
                entity.Property(log => log.Action).HasMaxLength(30).IsRequired();
                entity.Property(log => log.PolicyVersion).HasMaxLength(60).IsRequired();
                entity.Property(log => log.Details).HasMaxLength(1000);
                entity.HasIndex(log => new { log.Action, log.OccurredAtUtc });
            });

            modelBuilder.Entity<AiContentRejectionBlock>(entity =>
            {
                entity.HasKey(block => block.Id);
                entity.Property(block => block.NormalizedHeadword).HasMaxLength(80).IsRequired();
                entity.Property(block => block.PartOfSpeech).HasMaxLength(30).IsRequired();
                entity.Property(block => block.ReasonCode).HasMaxLength(40).IsRequired();
                entity.Property(block => block.PolicyVersion).HasMaxLength(60).IsRequired();
                entity.HasIndex(block => new { block.NormalizedHeadword, block.PartOfSpeech });
            });

            modelBuilder.Entity<AiProviderUsageRecord>(entity =>
            {
                entity.HasKey(record => record.Id);
                entity.Property(record => record.PeriodMonth).HasMaxLength(7).IsFixedLength().IsRequired();
                entity.Property(record => record.ProviderCode).HasMaxLength(40).IsRequired();
                entity.Property(record => record.ModelVersion).HasMaxLength(100).IsRequired();
                entity.Property(record => record.PromptVersion).HasMaxLength(100).IsRequired();
                entity.Property(record => record.QualityPolicyVersion).HasMaxLength(100).IsRequired();
                entity.Property(record => record.PricingVersion).HasMaxLength(60).IsRequired();
                entity.Property(record => record.Status).HasMaxLength(30).IsRequired();
                entity.Property(record => record.ThresholdCode).HasMaxLength(50);
                entity.HasIndex(record => new { record.PeriodMonth, record.ProviderCode, record.Status });
                entity.HasIndex(record => record.StartedAtUtc);
                entity.ToTable(table =>
                {
                    table.HasCheckConstraint("CK_AiProviderUsageRecords_Tokens",
                        SqlDialectHelper.AdaptSql("[RequestedItemCount] > 0 AND [ReservedTokens] >= 0 AND [ActualTokens] >= 0", isNpgsql));
                    table.HasCheckConstraint("CK_AiProviderUsageRecords_Cost",
                        SqlDialectHelper.AdaptSql("[ReservedMicroUsd] >= 0 AND [FinalMicroUsd] >= 0", isNpgsql));
                });
            });

            modelBuilder.Entity<UserBudgetProfile>(entity =>
            {
                entity.HasKey(profile => profile.UserId);
                entity.Property(profile => profile.TierCode).HasMaxLength(32).IsRequired();
                entity.Property(profile => profile.BlockedReason).HasMaxLength(300);
                ConfigureConcurrencyToken<UserBudgetProfile>(modelBuilder, profile => profile.RowVersion);
                entity.HasOne(profile => profile.User)
                    .WithOne(user => user.BudgetProfile)
                    .HasForeignKey<UserBudgetProfile>(profile => profile.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(profile => new { profile.TierCode, profile.IsAiBlocked });
                entity.ToTable(table =>
                {
                    table.HasCheckConstraint("CK_UserBudgetProfiles_Overrides",
                        SqlDialectHelper.AdaptSql(
                            "([MonthlyBudgetMicroUsdOverride] IS NULL OR [MonthlyBudgetMicroUsdOverride] >= 0) AND " +
                            "([DailyAiCoachLimitOverride] IS NULL OR [DailyAiCoachLimitOverride] >= 0) AND " +
                            "([DailyPronunciationLimitOverride] IS NULL OR [DailyPronunciationLimitOverride] >= 0) AND " +
                            "([DailyAiVocabLimitOverride] IS NULL OR [DailyAiVocabLimitOverride] >= 0)",
                            isNpgsql));
                });
            });

            modelBuilder.Entity<UserMonthlyUsageSummary>(entity =>
            {
                entity.HasKey(summary => summary.Id);
                entity.Property(summary => summary.PeriodMonth).HasMaxLength(7).IsFixedLength().IsRequired();
                entity.Property(summary => summary.Capability).HasConversion<string>().HasMaxLength(32).IsRequired();
                ConfigureConcurrencyToken<UserMonthlyUsageSummary>(modelBuilder, summary => summary.RowVersion);
                entity.HasOne(summary => summary.User)
                    .WithMany()
                    .HasForeignKey(summary => summary.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(summary => new { summary.UserId, summary.PeriodMonth, summary.Capability }).IsUnique();
                entity.HasIndex(summary => new { summary.PeriodMonth, summary.UsedMicroUsd });
                entity.ToTable(table =>
                {
                    table.HasCheckConstraint("CK_UserMonthlyUsageSummaries_Counts",
                        SqlDialectHelper.AdaptSql(
                            "[RequestCount] >= 0 AND [CacheHitCount] >= 0 AND [TotalUnits] >= 0 AND [UsedMicroUsd] >= 0 AND [BlockedCount] >= 0",
                            isNpgsql));
                });
            });

            modelBuilder.Entity<UserUsageLedgerEntry>(entity =>
            {
                entity.HasKey(entry => entry.Id);
                entity.Property(entry => entry.PeriodMonth).HasMaxLength(7).IsFixedLength().IsRequired();
                entity.Property(entry => entry.Capability).HasConversion<string>().HasMaxLength(32).IsRequired();
                entity.Property(entry => entry.OperationId).HasMaxLength(120).IsRequired();
                entity.Property(entry => entry.ProviderCode).HasMaxLength(40).IsRequired();
                entity.Property(entry => entry.ModelVersion).HasMaxLength(100).IsRequired();
                entity.Property(entry => entry.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
                entity.HasOne(entry => entry.User)
                    .WithMany()
                    .HasForeignKey(entry => entry.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(entry => new { entry.UserId, entry.Capability, entry.OperationId }).IsUnique();
                entity.HasIndex(entry => new { entry.UserId, entry.UsageDateUtc, entry.Capability });
                entity.HasIndex(entry => new { entry.Status, entry.CreatedAtUtc });
                entity.ToTable(table =>
                {
                    table.HasCheckConstraint("CK_UserUsageLedgerEntries_Values",
                        SqlDialectHelper.AdaptSql(
                            "[Units] >= 0 AND [ReservedMicroUsd] >= 0 AND [FinalMicroUsd] >= 0",
                            isNpgsql));
                });
            });

            modelBuilder.Entity<AiVocabularyContentRevision>(entity =>
            {
                entity.HasKey(revision => revision.Id);
                entity.Property(revision => revision.Action).HasMaxLength(20).IsRequired();
                entity.Property(revision => revision.Reason).HasMaxLength(500);
                entity.Property(revision => revision.DecisionCategory)
                    .HasMaxLength(30).HasDefaultValue("OTHER").IsRequired();
                entity.Property(revision => revision.ContentSnapshotJson).IsRequired();
                entity.Property(revision => revision.ContentSha256).HasMaxLength(64).IsFixedLength().IsRequired();
                entity.HasIndex(revision => new { revision.AiVocabularyContentRecordId, revision.RevisionNumber }).IsUnique();
            });

            modelBuilder.Entity<AiContentRebaseCommitRecord>(entity =>
            {
                entity.HasKey(record => record.Id);
                entity.Property(record => record.BaseVersionDigest).HasMaxLength(64).IsFixedLength().IsRequired();
                entity.Property(record => record.TargetVersionDigest).HasMaxLength(64).IsFixedLength().IsRequired();
                entity.Property(record => record.ResolvedFieldsJson).IsRequired();
                entity.HasIndex(record => record.ConflictId).IsUnique();
                entity.HasIndex(record => new { record.AiVocabularyContentRecordId, record.CommittedAtUtc });
                entity.HasOne<AiVocabularyContentRecord>()
                    .WithMany()
                    .HasForeignKey(record => record.AiVocabularyContentRecordId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(record => record.RebasedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<ContentDecisionAppeal>(entity =>
            {
                entity.HasKey(appeal => appeal.Id);
                entity.Property(appeal => appeal.Reason).HasMaxLength(2000).IsRequired();
                entity.Property(appeal => appeal.RightsEvidenceId).HasMaxLength(200);
                entity.Property(appeal => appeal.ReviewerNotes).HasMaxLength(2000);
                entity.Property(appeal => appeal.Version).IsConcurrencyToken();
                ConfigureConcurrencyToken<ContentDecisionAppeal>(modelBuilder, appeal => appeal.RowVersion);
                entity.HasIndex(appeal => new
                {
                    appeal.AiVocabularyContentRecordId,
                    appeal.DecisionRevision
                }).IsUnique();
                entity.HasIndex(appeal => new { appeal.State, appeal.SubmittedAtUtc });
            });

            modelBuilder.Entity<ContentDecisionAppealEvent>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Action).HasMaxLength(40).IsRequired();
                entity.Property(e => e.Detail).HasMaxLength(2000);
                entity.Property(e => e.PolicyVersion).HasMaxLength(100).IsRequired();
                entity.HasIndex(e => new { e.AppealId, e.OccurredAtUtc });
                entity.HasIndex(e => new { e.AppealId, e.OperationId })
                    .IsUnique().HasFilter(SqlDialectHelper.AdaptSql("[OperationId] IS NOT NULL", isNpgsql));
            });

            //LearningSession 1 - N AnswerRecord relationship
            modelBuilder.Entity<LearningSession>()
                .HasMany(ls => ls.AnswerRecords)
                .WithOne(a => a.LearningSession)
                .HasForeignKey(a => a.LearningSessionId)
                .OnDelete(DeleteBehavior.Cascade); // Cascade: deleting a session removes its answer records

            modelBuilder.Entity<LearningSession>()
                .Property(ls => ls.FlowVersion)
                .HasDefaultValue(1);


            // User 1 - N LearningSession relationship
            modelBuilder.Entity<User>() 
                .HasMany(u => u.LearningSessions)
                .WithOne(ls => ls.User) 
                .HasForeignKey(ls => ls.UserId)
                .OnDelete(DeleteBehavior.Cascade); // Cascade delete if user is deleted

            // User 1 - N Notification relationship
            modelBuilder.Entity<User>()
                .HasMany(u => u.Notifications)
                .WithOne(ls => ls.User)
                .HasForeignKey(ls => ls.UserId)
                .OnDelete(DeleteBehavior.Cascade); // Cascade delete if user is deleted

            // VocabularySet 1 - N LearningSession relationship
            modelBuilder.Entity<VocabularySet>()
                .HasMany(vs => vs.LearningSessions)
                .WithOne(ls => ls.VocabularySet)
                .HasForeignKey(ls => ls.VocabularySetId)  
                .OnDelete(DeleteBehavior.NoAction); // No cascade delete, as we want to keep sessions even if the set is deleted

            // Cấu hình mối quan hệ CreatedBy (1-N: User -> VocabularySet)
            modelBuilder.Entity<VocabularySet>()
                .HasOne(vs => vs.CreatedBy)
                .WithMany(u => u.CreatedVocabularySets)  // Nếu bạn thêm collection ở User
                .HasForeignKey(vs => vs.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);  // Tránh xóa cascade nếu user bị xóa

            // User N - N VocabularySet relationship (UserVocabularySet)
            modelBuilder.Entity<UserVocabularySet>()
            .HasKey(uvs => new { uvs.UserId, uvs.VocabularySetId }); // Khóa chính composite

            modelBuilder.Entity<UserVocabularySet>()
                .HasOne(uvs => uvs.User)
                .WithMany(u => u.UserVocabularySets)
                .HasForeignKey(uvs => uvs.UserId)
                .OnDelete(DeleteBehavior.Cascade); // Cascade delete if user is deleted

            modelBuilder.Entity<UserVocabularySet>()
                .HasOne(uvs => uvs.VocabularySet)
                .WithMany(p => p.UserVocabularySets)
                .HasForeignKey(uvs => uvs.VocabularySetId)
                .OnDelete(DeleteBehavior.Cascade); // Cascade delete if vocabulary set is deleted

            // Cấu hình UserOwnedPet
            modelBuilder.Entity<UserOwnedPet>()
                .HasKey(uop => uop.Id); // Đặt Id là khóa chính

            modelBuilder.Entity<UserOwnedPet>()
                .Property(uop => uop.Id)
                .ValueGeneratedOnAdd(); // Tự động tăng

            modelBuilder.Entity<UserOwnedPet>()
                .HasIndex(uop => new { uop.UserId, uop.PetId })
                .IsUnique();
            modelBuilder.Entity<UserOwnedPet>()
                .HasIndex(uop => uop.UserId)
                .IsUnique()
                .HasFilter(SqlDialectHelper.AdaptSql("[IsActive] = 1", isNpgsql));
            ConfigureConcurrencyToken<UserOwnedPet>(modelBuilder, uop => uop.RowVersion);
            modelBuilder.Entity<UserOwnedPet>()
                .Property(uop => uop.AcquisitionSource)
                .HasMaxLength(30);
            modelBuilder.Entity<UserOwnedPet>()
                .Property(uop => uop.AcquisitionReferenceId)
                .HasMaxLength(120);
            modelBuilder.Entity<UserOwnedPet>()
                .Property(uop => uop.LevelPolicyVersion)
                .HasMaxLength(30);
            modelBuilder.Entity<UserOwnedPet>()
                .Property(uop => uop.AssetVersion)
                .HasDefaultValue(1L);
            modelBuilder.Entity<UserOwnedPet>()
                .ToTable(table => table.HasCheckConstraint(
                    "CK_UserOwnedPets_AssetVersion",
                    SqlDialectHelper.AdaptSql("[AssetVersion] >= 1", isNpgsql)));

            modelBuilder.Entity<PetExperienceLedgerEntry>()
                .HasIndex(x => new { x.SourceModule, x.ReferenceEventId })
                .IsUnique();
            modelBuilder.Entity<PetExperienceLedgerEntry>()
                .HasOne<UserOwnedPet>().WithMany()
                .HasForeignKey(x => x.UserOwnedPetId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<PetExperienceLedgerEntry>()
                .HasIndex(x => new { x.UserOwnedPetId, x.CreatedAtUtc });

            modelBuilder.Entity<PetEvolutionOperation>()
                .HasOne<UserOwnedPet>().WithMany()
                .HasForeignKey(x => x.UserOwnedPetId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<PetEvolutionOperation>()
                .HasIndex(x => new { x.UserOwnedPetId, x.CompletedAtUtc });

            modelBuilder.Entity<PetActiveSelectionOperation>()
                .HasIndex(x => new { x.UserId, x.CompletedAtUtc });
            modelBuilder.Entity<PetActiveSelectionOperation>()
                .Property(x => x.RequestFingerprint).HasMaxLength(64);
            modelBuilder.Entity<PetActiveSelectionOperation>()
                .Property(x => x.PolicyVersion).HasMaxLength(50);

            modelBuilder.Entity<PetCollectionState>()
                .HasKey(x => x.UserId);
            modelBuilder.Entity<PetCollectionState>()
                .Property(x => x.UserId).ValueGeneratedNever();
            ConfigureConcurrencyToken<PetCollectionState>(modelBuilder, x => x.RowVersion);
            modelBuilder.Entity<PetCollectionState>()
                .HasOne<User>().WithOne().HasForeignKey<PetCollectionState>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PetEffectCatalogRelease>()
                .HasIndex(x => x.Version).IsUnique();
            ConfigureConcurrencyTokenNullable<PetEffectCatalogRelease>(modelBuilder, x => x.RowVersion);
            modelBuilder.Entity<PetEffectCatalogRelease>()
                .HasIndex(x => x.EffectiveFromUtc).IsUnique();
            modelBuilder.Entity<PetEffectCatalogRelease>().Property(x => x.Version).HasMaxLength(30);
            modelBuilder.Entity<PetEffectCatalogRelease>().Property(x => x.GovernanceContractVersion).HasMaxLength(50);
            modelBuilder.Entity<PetEffectCatalogRelease>().Property(x => x.BalanceSimulationPolicyVersion).HasMaxLength(50);
            modelBuilder.Entity<PetEffectCatalogRelease>().Property(x => x.BalanceSimulationFingerprint).HasMaxLength(64);
            modelBuilder.Entity<PetEffectCatalogRelease>().Property(x => x.BalanceSimulationDecision).HasMaxLength(20);
            modelBuilder.Entity<PetEffectCatalogRelease>().Property(x => x.ApprovalNote).HasMaxLength(500);
            modelBuilder.Entity<PetEffectCatalogRelease>().Property(x => x.AssetMutationPolicy).HasMaxLength(50);
            modelBuilder.Entity<PetEffectCatalogRelease>().Property(x => x.EmergencyDisableReason).HasMaxLength(500);
            modelBuilder.Entity<PetEffectCatalogRelease>().HasData(new PetEffectCatalogRelease
            {
                Id = 1,
                Version = "PET-EFFECTS-1.0.0",
                EffectiveFromUtc = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                CreatedAtUtc = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });

            modelBuilder.Entity<PetEffectDefinition>()
                .HasIndex(x => new { x.CatalogReleaseId, x.Code }).IsUnique();
            modelBuilder.Entity<PetEffectDefinition>()
                .HasIndex(x => new { x.CatalogReleaseId, x.ConsumerModule, x.ApplicationOrder }).IsUnique();
            modelBuilder.Entity<PetEffectDefinition>()
                .HasOne(x => x.CatalogRelease).WithMany(x => x.Definitions)
                .HasForeignKey(x => x.CatalogReleaseId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<PetEffectDefinition>().Property(x => x.CatalogReleaseId).HasDefaultValue(1);
            modelBuilder.Entity<PetEffectDefinition>().Property(x => x.Code).HasMaxLength(50);
            modelBuilder.Entity<PetEffectDefinition>().Property(x => x.DisplayName).HasMaxLength(100);
            modelBuilder.Entity<PetEffectDefinition>().Property(x => x.Description).HasMaxLength(500);
            modelBuilder.Entity<PetEffectDefinition>().Property(x => x.ConsumerModule).HasMaxLength(10);
            modelBuilder.Entity<PetEffectDefinition>().Property(x => x.Unit).HasMaxLength(30);
            modelBuilder.Entity<PetEffectDefinition>().Property(x => x.MissingBehavior).HasMaxLength(30);
            modelBuilder.Entity<PetEffectDefinition>().Property(x => x.MinimumValue).HasPrecision(18, 6);
            modelBuilder.Entity<PetEffectDefinition>().Property(x => x.MaximumValue).HasPrecision(18, 6);
            modelBuilder.Entity<PetEffectDefinition>().Property(x => x.MissingValue).HasPrecision(18, 6);
            modelBuilder.Entity<PetEffectDefinition>().HasData(
                EffectSeed(1, "LEARNING_XP_MULTIPLIER", "Learning XP multiplier", "M03", "MULTIPLIER", 1m, 1.4m, 100, "USE_BASELINE", 1m),
                EffectSeed(2, "CATCH_RATE_BONUS", "Catch-rate bonus", "M03", "RATIO_DELTA", 0m, 0.2m, 200, "NO_EFFECT", null),
                EffectSeed(3, "SESSION_HINT_SHIELD", "Session hint shield", "M03", "COUNT", 0m, 1m, 300, "NO_EFFECT", null),
                EffectSeed(4, "WRONG_ANSWER_PENALTY_SHIELD", "Wrong-answer penalty shield", "M03", "COUNT", 0m, 1m, 400, "NO_EFFECT", null));

            modelBuilder.Entity<PetAcquisitionOperation>()
                .HasIndex(x => new { x.SourceModule, x.ReferenceEventId })
                .IsUnique();
            modelBuilder.Entity<PetAcquisitionOperation>()
                .HasOne(x => x.UserOwnedPet)
                .WithMany()
                .HasForeignKey(x => x.UserOwnedPetId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<PetDuplicateClaim>()
                .HasIndex(x => x.AcquisitionOperationId).IsUnique();
            modelBuilder.Entity<PetDuplicateClaim>()
                .HasOne<PetAcquisitionOperation>().WithMany()
                .HasForeignKey(x => x.AcquisitionOperationId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<PetDuplicateClaim>()
                .HasOne<UserOwnedPet>().WithMany()
                .HasForeignKey(x => x.UserOwnedPetId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<PetDuplicateClaim>()
                .HasIndex(x => new { x.UserId, x.State, x.CreatedAtUtc });
            modelBuilder.Entity<PetDuplicateLedgerEntry>()
                .HasIndex(x => x.ClaimId).IsUnique();
            modelBuilder.Entity<PetDuplicateLedgerEntry>()
                .HasOne<PetDuplicateClaim>().WithMany()
                .HasForeignKey(x => x.ClaimId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<PetDuplicateLedgerEntry>()
                .HasIndex(x => x.ResolutionOperationId).IsUnique();
            modelBuilder.Entity<OwnedPetVariant>()
                .HasIndex(x => x.ClaimId).IsUnique();
            modelBuilder.Entity<OwnedPetVariant>()
                .HasOne<PetDuplicateClaim>().WithMany()
                .HasForeignKey(x => x.ClaimId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<OwnedPetVariant>()
                .HasOne<UserOwnedPet>().WithMany()
                .HasForeignKey(x => x.UserOwnedPetId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<OwnedPetVariant>()
                .HasIndex(x => new { x.UserOwnedPetId, x.VariantNumber }).IsUnique();
            modelBuilder.Entity<PetGrowthMaterialBalance>()
                .HasKey(x => x.UserId);
            modelBuilder.Entity<PetGrowthMaterialBalance>()
                .Property(x => x.UserId).ValueGeneratedNever();
            modelBuilder.Entity<PetGrowthMaterialBalance>()
                .HasOne<User>().WithOne().HasForeignKey<PetGrowthMaterialBalance>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PetGrowthMaterialLedgerEntry>()
                .HasIndex(x => new { x.SourceModule, x.ReferenceEventId })
                .IsUnique();
            modelBuilder.Entity<PetGrowthMaterialLedgerEntry>()
                .HasIndex(x => new { x.UserId, x.CreatedAtUtc });
            modelBuilder.Entity<PetGrowthMaterialLedgerEntry>()
                .HasOne<User>().WithMany().HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserStreakFreezeHistory>()
                .HasIndex(x => new { x.UserId, x.FrozenVietnamDate })
                .IsUnique();
            modelBuilder.Entity<UserStreakFreezeHistory>()
                .HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserOwnedPet>()
                .HasOne(uop => uop.User)
                .WithMany(u => u.UserOwnedPets)
                .HasForeignKey(uop => uop.UserId)
                .OnDelete(DeleteBehavior.Cascade); // Xóa User thì xóa UserOwnedPet

            modelBuilder.Entity<UserOwnedPet>()
                .HasOne(uop => uop.Pet)
                .WithMany(p => p.UserOwnedPets)
                .HasForeignKey(uop => uop.PetId)
                .OnDelete(DeleteBehavior.Restrict); // Không xóa Pet nếu UserOwnedPet bị xóa

            modelBuilder.Entity<PetImageAsset>()
                .HasOne(x => x.Pet)
                .WithMany(x => x.ImageAssets)
                .HasForeignKey(x => x.PetId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<PetImageAsset>()
                .Property(x => x.Slot)
                .HasDefaultValue(PetImageSlot.Base);
            modelBuilder.Entity<PetImageAsset>()
                .HasIndex(x => new { x.PetId, x.Slot, x.Version })
                .IsUnique();
            modelBuilder.Entity<PetImageAsset>()
                .HasIndex(x => new { x.PetId, x.Slot })
                .IsUnique()
                .HasFilter(SqlDialectHelper.AdaptSql("[Status] = 'ACTIVE'", isNpgsql));

            // Pet N - N VocabularySet relationship (SetRewardPet)
            modelBuilder.Entity<SetRewardPet>()
            .HasKey(ps => new { ps.PetId, ps.VocabularySetId }); // Khóa chính composite

            modelBuilder.Entity<SetRewardPet>()
                .Property(x => x.ConfigVersion)
                .HasDefaultValue(1);

            modelBuilder.Entity<SetRewardConfiguration>(entity =>
            {
                entity.HasKey(x => x.VocabularySetId);
                ConfigureConcurrencyToken<SetRewardConfiguration>(modelBuilder, x => x.RowVersion);
                entity.HasOne(x => x.VocabularySet)
                    .WithOne(x => x.RewardConfiguration)
                    .HasForeignKey<SetRewardConfiguration>(x => x.VocabularySetId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<SetRewardConfigurationMutation>(entity =>
            {
                entity.HasKey(x => x.OperationId);
                entity.Property(x => x.Action).HasMaxLength(20);
                entity.Property(x => x.PayloadFingerprint).HasMaxLength(64);
                entity.Property(x => x.PolicyVersion).HasMaxLength(100);
                entity.HasIndex(x => new { x.VocabularySetId, x.ResultVersion });
            });

            modelBuilder.Entity<LearningSession>()
                .Property(x => x.PetRewardPolicyVersion)
                .HasMaxLength(100);
            modelBuilder.Entity<LearningSession>()
                .Property(x => x.PetRewardConfigDigest)
                .HasMaxLength(64);

            modelBuilder.Entity<SetRewardPet>()
                .HasOne(srp => srp.Pet)
                .WithMany(p => p.SetRewardPets)
                .HasForeignKey(srp => srp.PetId)
                .OnDelete(DeleteBehavior.Cascade); // Cascade delete if pet is deleted

            modelBuilder.Entity<SetRewardPet>()
                .HasOne(srp => srp.VocabularySet)
                .WithMany(vs => vs.SetRewardPets)
                .HasForeignKey(srp => srp.VocabularySetId)
                .OnDelete(DeleteBehavior.Cascade); // Cascade delete if vocabulary set is deleted

            // User N - N Item relationship (UserItem)

            modelBuilder.Entity<UserItem>()
               .HasKey(ui => ui.Id); // Đặt Id là khóa chính

            modelBuilder.Entity<UserItem>()
                .HasIndex(ui => new { ui.UserId, ui.ItemId })
                .IsUnique();


            modelBuilder.Entity<UserItem>()
                .Property(ui => ui.Id)
                .ValueGeneratedOnAdd(); // Tự động tăng
            ConfigureConcurrencyToken<UserItem>(modelBuilder, ui => ui.RowVersion);

            modelBuilder.Entity<UserItem>()
                .HasOne(ui => ui.Item)
                .WithMany(i => i.UserItems)
                .HasForeignKey(ui => ui.ItemId)
                .OnDelete(DeleteBehavior.Cascade); // Cascade delete if pet is deleted

            modelBuilder.Entity<UserItem>()
                .HasOne(ui => ui.User)
                .WithMany(u => u.UserItems)
                .HasForeignKey(ui => ui.UserId)
                .OnDelete(DeleteBehavior.Cascade); // Cascade delete if pet is deleted

            // User N - N Achievement relationship (UserItem)

            modelBuilder.Entity<UserAchievement>()
              .HasKey(ua => ua.Id); // Đặt Id là khóa chính

            modelBuilder.Entity<UserAchievement>()
                .Property(ua => ua.Id)
                .ValueGeneratedOnAdd(); // Tự động tăng


            modelBuilder.Entity<UserAchievement>()
                .HasOne(ua => ua.Achievement)
                .WithMany(a => a.UserAchievements)
                .HasForeignKey(ua => ua.AchievementId)
                .OnDelete(DeleteBehavior.Restrict); // Preserve user achievement history when a definition is retired

            modelBuilder.Entity<UserAchievement>()
               .HasOne(ua => ua.User)
               .WithMany(u => u.UserAchievements)
               .HasForeignKey(ua => ua.UserId)
               .OnDelete(DeleteBehavior.Cascade); // Cascade delete if pet is deleted

            modelBuilder.Entity<UserAchievement>()
                .HasIndex(ua => new { ua.UserId, ua.AchievementId })
                .IsUnique();

            modelBuilder.Entity<Achievement>()
                .Property(a => a.TierGroupCode)
                .HasMaxLength(100);

            modelBuilder.Entity<Achievement>()
                .Property(a => a.TierOrder)
                .HasDefaultValue(1);

            modelBuilder.Entity<Achievement>().Property(a => a.LearningValue).HasMaxLength(300);
            modelBuilder.Entity<Achievement>().Property(a => a.SourceEventType).HasMaxLength(150);
            modelBuilder.Entity<Achievement>().Property(a => a.RewardPackageCode).HasMaxLength(100);
            modelBuilder.Entity<Achievement>().Property(a => a.DefinitionVersion).HasMaxLength(50);
            modelBuilder.Entity<Achievement>().Property(a => a.HiddenHint).HasMaxLength(300);
            modelBuilder.Entity<Achievement>().Property(a => a.SeasonCode).HasMaxLength(100);
            modelBuilder.Entity<Achievement>().Property(a => a.RetirementReason).HasMaxLength(300);
            modelBuilder.Entity<Achievement>().HasIndex(a => a.SeasonCode);

            modelBuilder.Entity<Achievement>()
                .HasIndex(a => new { a.ConditionType, a.TierGroupCode, a.TierOrder })
                .IsUnique()
                .HasFilter(SqlDialectHelper.AdaptSql("[TierGroupCode] IS NOT NULL", isNpgsql));

            modelBuilder.Entity<AchievementUnlockRecord>(entity =>
            {
                entity.HasKey(record => record.Id);
                entity.Property(record => record.PolicyVersion).HasMaxLength(100).IsRequired();
                entity.HasIndex(record => new { record.UserId, record.AchievementId }).IsUnique();
                entity.HasOne(record => record.UserAchievement)
                    .WithMany(userAchievement => userAchievement.UnlockRecords)
                    .HasForeignKey(record => record.UserAchievementId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<AchievementInitializationRecord>(entity =>
            {
                entity.HasKey(record => record.Id);
                entity.Property(record => record.ReasonCode).HasMaxLength(100).IsRequired();
                entity.Property(record => record.SourceVersion).HasMaxLength(100);
                entity.Property(record => record.PolicyVersion).HasMaxLength(100).IsRequired();
                entity.HasIndex(record => new { record.UserId, record.AchievementId }).IsUnique();
                entity.HasOne<User>().WithMany().HasForeignKey(record => record.UserId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne<Achievement>().WithMany().HasForeignKey(record => record.AchievementId).OnDelete(DeleteBehavior.Restrict);
            });


            // User N - N Vocabulary relationship (UserVocabularyProgress)
            modelBuilder.Entity<UserVocabularyProgress>()
            .HasKey(uvp => new { uvp.UserId, uvp.VocabularyId }); // Khóa chính composite

            modelBuilder.Entity<UserVocabularyProgress>()
                .HasOne(uvp => uvp.User)
                .WithMany(u => u.UserVocabularyProgresses)
                .HasForeignKey(uvp => uvp.UserId)
                .OnDelete(DeleteBehavior.Cascade); // Cascade delete if user is deleted

            modelBuilder.Entity<UserVocabularyProgress>()
                .HasOne(uvp => uvp.Vocabulary)
                .WithMany(v => v.UserVocabularyProgresses)
                .HasForeignKey(uvp => uvp.VocabularyId)
                .OnDelete(DeleteBehavior.Restrict); // Restrict delete if vocabulary is deleted, to prevent accidental loss of progress

            // VocabularySet N - N Vocabulary relationship (SetVocabulary)
            modelBuilder.Entity<SetVocabulary>()
                .HasKey(vsv => new { vsv.VocabularySetId, vsv.VocabularyId }); // Khóa chính composite

            modelBuilder.Entity<SetVocabulary>()
                .HasOne(sv => sv.VocabularySet)
                .WithMany(vs => vs.SetVocabularies)
                .HasForeignKey(sv => sv.VocabularySetId)
                .OnDelete(DeleteBehavior.Cascade); // Cascade delete if vocabulary set is deleted

            modelBuilder.Entity<SetVocabulary>()
                .HasOne(sv => sv.Vocabulary)
                .WithMany(v => v.SetVocabularies)
                .HasForeignKey(sv => sv.VocabularyId)
                .OnDelete(DeleteBehavior.Cascade); // Cascade delete if vocabulary is deleted

            // LearningSession N - N Vocabulary relationship (SessionVocabulary)
            modelBuilder.Entity<SessionVocabulary>()
                .HasKey(lsv => new { lsv.LearningSessionId, lsv.VocabularyId }); // Khóa chính composite

            modelBuilder.Entity<SessionVocabulary>()
                .Property(lsv => lsv.ContentRevisionDigest)
                .HasMaxLength(64)
                .IsFixedLength();

            modelBuilder.Entity<LearningSessionCompletedOutboxMessage>(entity =>
            {
                entity.HasKey(message => message.EventId);
                entity.HasIndex(message => message.SessionId).IsUnique();
                entity.Property(message => message.ContractVersion).HasMaxLength(60).IsRequired();
                // Delivery evidence survives session lifecycle; no cascading foreign key.
            });

            modelBuilder.Entity<SessionVocabulary>()
                .HasOne(sv => sv.LearningSession)
                .WithMany(ls => ls.SessionVocabularies)
                .HasForeignKey(sv => sv.LearningSessionId)
                .OnDelete(DeleteBehavior.Cascade); // Cascade delete if learning session is deleted

            modelBuilder.Entity<SessionVocabulary>()
                .HasOne(sv => sv.Vocabulary)
                .WithMany(v => v.SessionVocabularies)
                .HasForeignKey(sv => sv.VocabularyId)
                .OnDelete(DeleteBehavior.Restrict); // Restrict delete if vocabulary is deleted, to prevent accidental loss of session vocabularies

            modelBuilder.Entity<SessionVocabulary>()
                .HasOne(sv => sv.InitialRecallAnswerRecord)
                .WithMany()
                .HasForeignKey(sv => sv.InitialRecallAnswerRecordId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SessionVocabulary>()
                .HasIndex(sv => sv.InitialRecallAnswerRecordId)
                .IsUnique();

            modelBuilder.Entity<AnswerRecord>()
                .HasIndex(a => new { a.LearningSessionId, a.SubmissionId })
                .IsUnique();

            modelBuilder.Entity<UserVocabularyProgress>()
                .Property(x => x.RetentionScore)
                .HasPrecision(5, 2);

            // Configure VocabularyReviewHistory relationships
            modelBuilder.Entity<VocabularyReviewHistory>()
                .HasOne(vrh => vrh.User)
                .WithMany()
                .HasForeignKey(vrh => vrh.UserId)
                .OnDelete(DeleteBehavior.Cascade); // Cascade delete if user is deleted

            modelBuilder.Entity<VocabularyReviewHistory>()
                .HasOne(vrh => vrh.Vocabulary)
                .WithMany()
                .HasForeignKey(vrh => vrh.VocabularyId)
                .OnDelete(DeleteBehavior.Restrict); // Prevent accidental deletion of vocabulary

            modelBuilder.Entity<VocabularyReviewHistory>()
                .HasOne(vrh => vrh.InitialRecallAnswerRecord)
                .WithMany()
                .HasForeignKey(vrh => vrh.InitialRecallAnswerRecordId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<VocabularyReviewHistory>()
                .HasIndex(vrh => vrh.InitialRecallAnswerRecordId)
                .IsUnique();

            // Indexes for ActivityLog to optimize common queries
            modelBuilder.Entity<ActivityLog>()
                .HasIndex(al => al.UserId);
            modelBuilder.Entity<ActivityLog>()
                .HasIndex(al => al.Timestamp);
            modelBuilder.Entity<ActivityLog>()
                .HasIndex(al => al.Action);

            // Indexes for Vocabulary to optimize search and filtering
            modelBuilder.Entity<Vocabulary>()
                .HasIndex(v => v.Word);
            modelBuilder.Entity<Vocabulary>()
                .HasIndex(v => new { v.PartOfSpeech, v.CEFRLevel });

            // Indexes for VocabularySet to optimize search and filtering
            modelBuilder.Entity<VocabularySet>()
                .HasIndex(vs => vs.Title);
            modelBuilder.Entity<VocabularySet>()
                .HasIndex(vs => new { vs.Theme, vs.DifficultyLevel, vs.CreatedAt });
            modelBuilder.Entity<VocabularySet>()
                .Property(vs => vs.DifficultyScore)
                .HasPrecision(5, 2);
            modelBuilder.Entity<VocabularySet>()
                .HasIndex(vs => vs.IsPublic);

            // Indexes for SetVocabulary to optimize 
            modelBuilder.Entity<SetVocabulary>()
                .HasIndex(sv => sv.VocabularySetId);
            modelBuilder.Entity<SetVocabulary>()
                .HasIndex(sv => sv.Order);

            // Configure DailyQuest
            modelBuilder.Entity<DailyQuest>()
                .Property(dq => dq.Title)
                .HasMaxLength(100);

            modelBuilder.Entity<DailyQuest>()
                .Property(dq => dq.Description)
                .HasMaxLength(300);

            // Configure UserDailyQuest relationships
            modelBuilder.Entity<UserDailyQuest>()
                .HasOne(udq => udq.User)
                .WithMany(u => u.UserDailyQuests)
                .HasForeignKey(udq => udq.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserDailyQuest>()
                .HasOne(udq => udq.DailyQuest)
                .WithMany()
                .HasForeignKey(udq => udq.DailyQuestId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<UserDailyQuest>()
                .HasIndex(udq => new { udq.UserId, udq.DailyQuestId, udq.QuestDate })
                .IsUnique();

            // ── Gym Leader Progression ────────────────────────────────────────────

            // UserGymProgress: composite PK
            modelBuilder.Entity<UserGymProgress>()
                .HasKey(ugp => new { ugp.UserId, ugp.GymLeaderId });

            modelBuilder.Entity<UserGymProgress>()
                .HasOne(ugp => ugp.User)
                .WithMany(u => u.UserGymProgresses)
                .HasForeignKey(ugp => ugp.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserGymProgress>()
                .HasOne(ugp => ugp.GymLeader)
                .WithMany(gl => gl.UserGymProgresses)
                .HasForeignKey(ugp => ugp.GymLeaderId)
                .OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<UserGymProgress>()
                .ToTable(table =>
                {
                    table.HasCheckConstraint("CK_UserGymProgresses_BestScore", SqlDialectHelper.AdaptSql("[BestScore] >= 0 AND [BestScore] <= 100", isNpgsql));
                    table.HasCheckConstraint("CK_UserGymProgresses_BestStarRating", SqlDialectHelper.AdaptSql("[BestStarRating] >= 0 AND [BestStarRating] <= 3", isNpgsql));
                    table.HasCheckConstraint("CK_UserGymProgresses_TotalClearsCount", SqlDialectHelper.AdaptSql("[TotalClearsCount] >= 0", isNpgsql));
                    table.HasCheckConstraint("CK_UserGymProgresses_FirstClearEvent", SqlDialectHelper.AdaptSql("[FirstClearEventId] IS NULL OR [FirstClearedAtUtc] IS NOT NULL", isNpgsql));
                });

            // GymLeader → Achievement (badge)
            modelBuilder.Entity<GymLeader>()
                .HasOne(gl => gl.BadgeAchievement)
                .WithMany()
                .HasForeignKey(gl => gl.BadgeAchievementId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<GymLeader>()
                .HasOne<GymLeader>()
                .WithMany()
                .HasForeignKey(gl => gl.PrerequisiteGymLeaderId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);
            modelBuilder.Entity<GymLeader>()
                .Property(gl => gl.UnlockCriteriaVersion)
                .HasMaxLength(64);
            modelBuilder.Entity<GymLeader>()
                .Property(gl => gl.IsActive)
                .HasDefaultValue(true);
            modelBuilder.Entity<GymLeader>()
                .HasIndex(gl => new { gl.IsActive, gl.GymOrder });
            modelBuilder.Entity<GymLeader>()
                .ToTable(table =>
                {
                    table.HasCheckConstraint("CK_GymLeaders_RequiredLevel", SqlDialectHelper.AdaptSql("[RequiredLevel] >= 1", isNpgsql));
                    table.HasCheckConstraint("CK_GymLeaders_RequiredSrsMasteredWords", SqlDialectHelper.AdaptSql("[RequiredSrsMasteredWords] >= 0", isNpgsql));
                    table.HasCheckConstraint("CK_GymLeaders_NoSelfPrerequisite", SqlDialectHelper.AdaptSql("[PrerequisiteGymLeaderId] IS NULL OR [PrerequisiteGymLeaderId] <> [Id]", isNpgsql));
                });

            // BattleSession: Challenger
            modelBuilder.Entity<BattleSession>()
                .HasOne(bs => bs.ChallengerUser)
                .WithMany()
                .HasForeignKey(bs => bs.ChallengerUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<BattleSession>().Property(bs => bs.QuestionSetContractVersion).HasMaxLength(80);
            modelBuilder.Entity<BattleSession>().Property(bs => bs.QuestionSetContentVersion).HasMaxLength(64);
            modelBuilder.Entity<BattleSession>().Property(bs => bs.QuestionGradingPolicyVersion).HasMaxLength(80);

            // BattleSession: Opponent (nullable)
            modelBuilder.Entity<BattleSession>()
                .HasOne(bs => bs.OpponentUser)
                .WithMany()
                .HasForeignKey(bs => bs.OpponentUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            // BattleSession: GymLeader (nullable)
            modelBuilder.Entity<BattleSession>()
                .HasOne(bs => bs.GymLeader)
                .WithMany(gl => gl.BattleSessions)
                .HasForeignKey(bs => bs.GymLeaderId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            // ── BattleRound ─────────────────────────────────
            modelBuilder.Entity<BattleRound>()
                .HasOne(br => br.BattleSession)
                .WithMany(bs => bs.Rounds)
                .HasForeignKey(br => br.BattleSessionId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<BattleRound>()
                .HasOne(br => br.Vocabulary)
                .WithMany()
                .HasForeignKey(br => br.VocabularyId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<BattleRound>()
                .HasIndex(br => new { br.BattleSessionId, br.RoundIndex })
                .IsUnique();

            // ── BattlePetState ─────────────────────────────
            modelBuilder.Entity<BattlePetState>()
                .HasOne(bps => bps.BattleSession)
                .WithMany(bs => bs.PetStates)
                .HasForeignKey(bps => bps.BattleSessionId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<BattlePetState>()
                .HasOne(bps => bps.UserOwnedPet)
                .WithMany()
                .HasForeignKey(bps => bps.UserOwnedPetId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            modelBuilder.Entity<BattlePetState>()
                .HasOne(bps => bps.GymLeaderPet)
                .WithMany()
                .HasForeignKey(bps => bps.GymLeaderPetId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            modelBuilder.Entity<BattlePetState>()
                .HasIndex(bps => new { bps.BattleSessionId, bps.PlayerIndex, bps.SlotIndex })
                .IsUnique();

            // ── GymLeaderPet ───────────────────────────────
            modelBuilder.Entity<GymLeaderPet>()
                .HasOne(glp => glp.GymLeader)
                .WithMany(gl => gl.GymLeaderPets)
                .HasForeignKey(glp => glp.GymLeaderId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<GymLeaderPet>()
                .HasOne(glp => glp.Pet)
                .WithMany()
                .HasForeignKey(glp => glp.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<GymLeaderPet>()
                .HasIndex(glp => new { glp.GymLeaderId, glp.SlotIndex })
                .IsUnique();

            // Indexes
            modelBuilder.Entity<BattleSession>()
                .HasIndex(bs => new { bs.ChallengerUserId, bs.Status });
            modelBuilder.Entity<BattleSession>()
                .HasIndex(bs => bs.ChallengerUserId)
                .IsUnique()
                .HasDatabaseName("UX_BattleSessions_OneActivePvePerUser")
                .HasFilter(SqlDialectHelper.AdaptSql("[Type] = 0 AND [Status] IN (0, 1, 4)", isNpgsql));
            modelBuilder.Entity<BattleSession>()
                .HasIndex(bs => new { bs.Status, bs.ExpiresAtUtc });
            modelBuilder.Entity<BattleSession>()
                .Property(bs => bs.RulesetVersion)
                .HasMaxLength(32);
            modelBuilder.Entity<BattleSession>()
                .Property(bs => bs.RetryOutcomeCode)
                .HasMaxLength(32);
            modelBuilder.Entity<BattleSession>()
                .Property(bs => bs.RetryPolicyVersion)
                .HasMaxLength(64);
            modelBuilder.Entity<BattleSession>()
                .Property(bs => bs.ResourceDisposition)
                .HasMaxLength(64);
            modelBuilder.Entity<BattleSession>()
                .Property(bs => bs.RulesetDigest)
                .HasMaxLength(64)
                .IsFixedLength();
            modelBuilder.Entity<BattleSession>()
                .Property(bs => bs.ChallengerFormationDigest)
                .HasMaxLength(64)
                .IsFixedLength();
            modelBuilder.Entity<BattleSession>()
                .Property(bs => bs.OpponentFormationDigest)
                .HasMaxLength(64)
                .IsFixedLength();
            modelBuilder.Entity<BattleSession>()
                .Property(bs => bs.FormationPolicyVersion)
                .HasMaxLength(64);
            modelBuilder.Entity<BattleSession>()
                .Property(bs => bs.FormationSnapshotVersion)
                .HasMaxLength(32);
            modelBuilder.Entity<BattleSession>()
                .Property(bs => bs.FormationSnapshotDigest)
                .HasMaxLength(64)
                .IsFixedLength();
            modelBuilder.Entity<BattleSession>()
                .ToTable(table =>
                {
                    table.HasTrigger("TR_BattleSessions_ImmutableFormationSnapshot");
                    table.HasCheckConstraint(
                        "CK_BattleSessions_FormationSnapshotBoundary",
                        SqlDialectHelper.AdaptSql("[Status] = 0 OR ([FormationSnapshotJson] <> '' AND [FormationSnapshotDigest] <> '' AND [FormationSnapshotVersion] <> '')", isNpgsql));
                    table.HasCheckConstraint(
                        "CK_BattleSessions_QuestionSetContractBoundary",
                        SqlDialectHelper.AdaptSql("[Status] = 0 OR ([QuestionSetContractVersion] <> '' AND [QuestionSetContentVersion] <> '' AND [QuestionGradingPolicyVersion] <> '')", isNpgsql));
                });

            modelBuilder.Entity<BattlePetState>()
                .Property(state => state.AssetStatusSnapshot)
                .HasMaxLength(30);
            modelBuilder.Entity<BattlePetState>()
                .Property(state => state.StatPolicyVersion)
                .HasMaxLength(50);
            modelBuilder.Entity<BattlePetState>()
                .Property(state => state.AssetVerificationContractVersion)
                .HasMaxLength(64);

            modelBuilder.Entity<CombatRulesetVersion>()
                .HasIndex(item => item.Version)
                .IsUnique();
            modelBuilder.Entity<CombatRulesetVersion>()
                .HasIndex(item => item.IsActive)
                .IsUnique()
                .HasFilter(SqlDialectHelper.AdaptSql("[IsActive] = 1", isNpgsql));
            modelBuilder.Entity<CombatRulesetVersion>()
                .Property(item => item.Version)
                .HasMaxLength(32);
            modelBuilder.Entity<CombatRulesetVersion>()
                .Property(item => item.SnapshotDigest)
                .HasMaxLength(64)
                .IsFixedLength();
            modelBuilder.Entity<CombatRulesetVersion>()
                .Property(item => item.CreatedBy)
                .HasMaxLength(100);
            modelBuilder.Entity<UserGymProgress>()
                .HasIndex(ugp => new { ugp.UserId, ugp.Status });
            modelBuilder.Entity<UserGymProgress>()
                .HasIndex(ugp => ugp.UnlockEventId)
                .IsUnique()
                .HasFilter(SqlDialectHelper.AdaptSql("[UnlockEventId] IS NOT NULL", isNpgsql));
            modelBuilder.Entity<UserGymProgress>()
                .Property(ugp => ugp.UnlockTriggerSource)
                .HasMaxLength(40);
            modelBuilder.Entity<UserGymProgress>()
                .Property(ugp => ugp.UnlockCriteriaVersion)
                .HasMaxLength(64);
            modelBuilder.Entity<UserGymProgress>()
                .Property(ugp => ugp.LastBattleOutcomeCode)
                .HasMaxLength(32);
            modelBuilder.Entity<UserGymProgress>()
                .Property(ugp => ugp.RetryPolicyVersion)
                .HasMaxLength(64);
            modelBuilder.Entity<UserGymProgress>()
                .HasIndex(ugp => ugp.FirstClearEventId)
                .IsUnique()
                .HasFilter(SqlDialectHelper.AdaptSql("[FirstClearEventId] IS NOT NULL", isNpgsql));
            modelBuilder.Entity<UserGymProgress>()
                .Property(ugp => ugp.ClearPolicyVersion)
                .HasMaxLength(64);
            modelBuilder.Entity<UserGymProgress>()
                .Property(ugp => ugp.FirstClearRewardDisposition)
                .HasMaxLength(64);

            modelBuilder.Entity<RoomUnlockedOutboxMessage>()
                .HasIndex(message => message.EventId)
                .IsUnique();
            modelBuilder.Entity<RoomUnlockedOutboxMessage>()
                .HasIndex(message => new { message.UserId, message.RoomId })
                .IsUnique();
            modelBuilder.Entity<RoomUnlockedOutboxMessage>()
                .Property(message => message.TriggerSource)
                .HasMaxLength(40);
            modelBuilder.Entity<RoomUnlockedOutboxMessage>()
                .Property(message => message.CriteriaVersion)
                .HasMaxLength(64);

            modelBuilder.Entity<PveRoomFirstClearedOutboxMessage>()
                .HasIndex(message => message.EventId)
                .IsUnique();
            modelBuilder.Entity<PveRoomFirstClearedOutboxMessage>()
                .HasIndex(message => new { message.UserId, message.GymLeaderId })
                .IsUnique();
            modelBuilder.Entity<PveRoomFirstClearedOutboxMessage>()
                .HasIndex(message => message.BattleSessionId)
                .IsUnique();
            modelBuilder.Entity<PveRoomFirstClearedOutboxMessage>()
                .Property(message => message.PolicyVersion)
                .HasMaxLength(64);
            modelBuilder.Entity<PveRoomFirstClearedOutboxMessage>()
                .Property(message => message.RewardDisposition)
                .HasMaxLength(64);
            modelBuilder.Entity<PveRoomFirstClearedOutboxMessage>()
                .ToTable(table =>
                {
                    table.HasCheckConstraint("CK_PveRoomFirstClear_Score", SqlDialectHelper.AdaptSql("[ScorePercent] >= 0 AND [ScorePercent] <= 100", isNpgsql));
                    table.HasCheckConstraint("CK_PveRoomFirstClear_Star", SqlDialectHelper.AdaptSql("[StarRating] >= 1 AND [StarRating] <= 3", isNpgsql));
                });

            // ── External Login ────────────────────────────────────
            // Unique index chỉ áp dụng khi Provider không null (filtered index)
            modelBuilder.Entity<User>()
                .HasIndex(u => new { u.ExternalLoginProvider, u.ExternalLoginProviderKey })
                .IsUnique()
                .HasFilter(SqlDialectHelper.AdaptSql("[ExternalLoginProvider] IS NOT NULL", isNpgsql));
            // ── User Groups ─────────────────────────────────────────
            modelBuilder.Entity<UserGroupMember>()
                .HasKey(m => new { m.UserGroupId, m.UserId });

            modelBuilder.Entity<UserGroupMember>()
                .HasOne(m => m.UserGroup)
                .WithMany(g => g.Members)
                .HasForeignKey(m => m.UserGroupId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserGroupMember>()
                .HasOne(m => m.User)
                .WithMany()
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserGroup>()
                .HasOne(g => g.CreatedByUser)
                .WithMany()
                .HasForeignKey(g => g.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<UserGroup>()
                .HasIndex(g => g.Name);

            // ── PronunciationAttempt ─────────────────────────────────────────
            modelBuilder.Entity<PronunciationAttempt>()
                .HasOne(pa => pa.User)
                .WithMany()
                .HasForeignKey(pa => pa.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PronunciationAttempt>()
                .HasOne(pa => pa.Vocabulary)
                .WithMany()
                .HasForeignKey(pa => pa.VocabularyId)
                .OnDelete(DeleteBehavior.Restrict); // Giữ lịch sử phát âm kể cả khi xoá từ vựng

            // Index để tối ưu query lịch sử phát âm theo user + từ
            modelBuilder.Entity<PronunciationAttempt>()
                .HasIndex(pa => new { pa.UserId, pa.VocabularyId, pa.AttemptTime });

            // Index cho achievement check (count Perfect theo userId)
            modelBuilder.Entity<PronunciationAttempt>()
                .HasIndex(pa => new { pa.UserId, pa.Result });

            modelBuilder.Entity<PronunciationAttempt>()
                .HasIndex(pa => new { pa.UserId, pa.AudioAttemptId })
                .IsUnique();
            modelBuilder.Entity<PronunciationAttempt>().Property(pa => pa.Fingerprint).HasMaxLength(64);
            modelBuilder.Entity<PronunciationAttempt>().Property(pa => pa.TargetAccent).HasMaxLength(20);
            modelBuilder.Entity<PronunciationAttempt>().Property(pa => pa.PolicyVersion).HasMaxLength(50);
            modelBuilder.Entity<PronunciationAttempt>().Property(pa => pa.QuotaPolicyVersion).HasMaxLength(50);
            modelBuilder.Entity<PronunciationAttempt>().Property(pa => pa.Provider).HasMaxLength(50);
            modelBuilder.Entity<PronunciationAttempt>().Property(pa => pa.ProviderVersion).HasMaxLength(50);
            modelBuilder.Entity<PronunciationAttempt>().Property(pa => pa.Classification).HasMaxLength(30);
            modelBuilder.Entity<PronunciationAttempt>().Property(pa => pa.ScoreCapReason).HasMaxLength(50);
            modelBuilder.Entity<PronunciationAttempt>().Property(pa => pa.StreakDisposition).HasMaxLength(40);
            modelBuilder.Entity<PronunciationAttempt>()
                .HasIndex(pa => new { pa.UserId, pa.AttemptTime, pa.Status });

            modelBuilder.Entity<VoiceConsentRecord>()
                .HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<VoiceConsentRecord>()
                .HasIndex(x => new { x.UserId, x.PolicyVersion, x.Id });
            modelBuilder.Entity<VoiceConsentRecord>().Property(x => x.PolicyVersion).HasMaxLength(50);

            modelBuilder.Entity<PronunciationSupportAccessGrant>()
                .HasOne<User>().WithMany().HasForeignKey(x => x.SubjectUserId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<PronunciationSupportAccessGrant>()
                .HasIndex(x => new { x.SubjectUserId, x.VocabularyId, x.CaseReference, x.ExpiresAtUtc });
            modelBuilder.Entity<PronunciationSupportAccessGrant>().Property(x => x.CaseReference).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSupportAccessGrant>().Property(x => x.Purpose).HasMaxLength(40);

            modelBuilder.Entity<PronunciationHistoryAccessAudit>().HasIndex(x => x.EventId).IsUnique();
            modelBuilder.Entity<PronunciationHistoryAccessAudit>().HasIndex(x => x.EventHash).IsUnique();
            modelBuilder.Entity<PronunciationHistoryAccessAudit>().HasIndex(x => x.PreviousEventHash).IsUnique();
            modelBuilder.Entity<PronunciationHistoryAccessAudit>()
                .HasIndex(x => new { x.SubjectUserId, x.OccurredAtUtc });
            modelBuilder.Entity<PronunciationHistoryAccessAudit>()
                .HasIndex(x => new { x.ActorUserId, x.OccurredAtUtc });
            modelBuilder.Entity<PronunciationHistoryAccessAudit>().Property(x => x.ActionId).HasMaxLength(100);
            modelBuilder.Entity<PronunciationHistoryAccessAudit>().Property(x => x.PermissionId).HasMaxLength(100);
            modelBuilder.Entity<PronunciationHistoryAccessAudit>().Property(x => x.CaseReference).HasMaxLength(50);
            modelBuilder.Entity<PronunciationHistoryAccessAudit>().Property(x => x.Purpose).HasMaxLength(40);
            modelBuilder.Entity<PronunciationHistoryAccessAudit>().Property(x => x.DataProfile).HasMaxLength(50);
            modelBuilder.Entity<PronunciationHistoryAccessAudit>().Property(x => x.HistoryKind).HasMaxLength(30);
            modelBuilder.Entity<PronunciationHistoryAccessAudit>().Property(x => x.Outcome).HasMaxLength(20);
            modelBuilder.Entity<PronunciationHistoryAccessAudit>().Property(x => x.PreviousEventHash).HasMaxLength(64);
            modelBuilder.Entity<PronunciationHistoryAccessAudit>().Property(x => x.EventHash).HasMaxLength(64);

            modelBuilder.Entity<PronunciationSkillProfile>()
                .HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<PronunciationSkillProfile>()
                .HasOne<Vocabulary>().WithMany().HasForeignKey(x => x.VocabularyId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<PronunciationSkillProfile>()
                .HasIndex(x => new { x.UserId, x.VocabularyId, x.TargetAccent,
                    x.AssessmentPolicyVersion, x.Provider, x.ProviderVersion }).IsUnique();
            modelBuilder.Entity<PronunciationSkillProfile>().Property(x => x.TargetAccent).HasMaxLength(20);
            modelBuilder.Entity<PronunciationSkillProfile>().Property(x => x.AssessmentPolicyVersion).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSkillProfile>().Property(x => x.Provider).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSkillProfile>().Property(x => x.ProviderVersion).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSkillProfile>().Property(x => x.ImpactPolicyVersion).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSkillProfile>().Property(x => x.LastClassification).HasMaxLength(30);

            modelBuilder.Entity<PronunciationSkillEvidence>()
                .HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<PronunciationSkillEvidence>()
                .HasOne<Vocabulary>().WithMany().HasForeignKey(x => x.VocabularyId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<PronunciationSkillEvidence>().HasIndex(x => x.EventId).IsUnique();
            modelBuilder.Entity<PronunciationSkillEvidence>().HasIndex(x => x.AudioAttemptId).IsUnique();
            modelBuilder.Entity<PronunciationSkillEvidence>()
                .HasIndex(x => new { x.UserId, x.VocabularyId, x.OccurredAtUtc });
            modelBuilder.Entity<PronunciationSkillEvidence>().Property(x => x.TargetAccent).HasMaxLength(20);
            modelBuilder.Entity<PronunciationSkillEvidence>().Property(x => x.Classification).HasMaxLength(30);
            modelBuilder.Entity<PronunciationSkillEvidence>().Property(x => x.ResultCode).HasMaxLength(30);
            modelBuilder.Entity<PronunciationSkillEvidence>().Property(x => x.ScoreCapReason).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSkillEvidence>().Property(x => x.AssessmentPolicyVersion).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSkillEvidence>().Property(x => x.PublicationPolicyVersion).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSkillEvidence>().Property(x => x.Provider).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSkillEvidence>().Property(x => x.ProviderVersion).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSkillEvidence>().Property(x => x.EligibilityReasonCode).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSkillEvidence>().Property(x => x.ImpactDisposition).HasMaxLength(30);
            modelBuilder.Entity<PronunciationSkillEvidence>().Property(x => x.ImpactReasonCode).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSkillEvidence>().Property(x => x.ImpactPolicyVersion).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSkillEvidence>().Property(x => x.PayloadDigest).HasMaxLength(64);

            modelBuilder.Entity<PronunciationSkillInboxClaim>()
                .HasIndex(x => new { x.ConsumerId, x.EventId }).IsUnique();
            modelBuilder.Entity<PronunciationSkillInboxClaim>()
                .HasIndex(x => new { x.ConsumerId, x.Source, x.AudioAttemptId, x.EventType }).IsUnique();
            modelBuilder.Entity<PronunciationSkillInboxClaim>().Property(x => x.ConsumerId).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSkillInboxClaim>().Property(x => x.Source).HasMaxLength(20);
            modelBuilder.Entity<PronunciationSkillInboxClaim>().Property(x => x.EventType).HasMaxLength(60);
            modelBuilder.Entity<PronunciationSkillInboxClaim>().Property(x => x.DeduplicationKey).HasMaxLength(120);
            modelBuilder.Entity<PronunciationSkillInboxClaim>().Property(x => x.PayloadDigest).HasMaxLength(64);

            modelBuilder.Entity<PronunciationSkillQuarantineRecord>()
                .HasIndex(x => new { x.ConsumerId, x.EventId, x.PayloadDigest, x.ReasonCode }).IsUnique();
            modelBuilder.Entity<PronunciationSkillQuarantineRecord>()
                .HasIndex(x => new { x.Status, x.LastSeenAtUtc });
            modelBuilder.Entity<PronunciationSkillQuarantineRecord>().Property(x => x.ConsumerId).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSkillQuarantineRecord>().Property(x => x.Source).HasMaxLength(20);
            modelBuilder.Entity<PronunciationSkillQuarantineRecord>().Property(x => x.EventType).HasMaxLength(60);
            modelBuilder.Entity<PronunciationSkillQuarantineRecord>().Property(x => x.DeduplicationKey).HasMaxLength(120);
            modelBuilder.Entity<PronunciationSkillQuarantineRecord>().Property(x => x.PayloadDigest).HasMaxLength(64);
            modelBuilder.Entity<PronunciationSkillQuarantineRecord>().Property(x => x.ReasonCode).HasMaxLength(50);
            modelBuilder.Entity<PronunciationSkillQuarantineRecord>().Property(x => x.Status).HasMaxLength(30);
            modelBuilder.Entity<PronunciationSkillQuarantineRecord>().Property(x => x.ReconcileOutcome).HasMaxLength(30);

            // ── System Configuration Seeding ─────────────────────────────────
            var seedTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            modelBuilder.Entity<SystemConfiguration>().HasData(
                new SystemConfiguration { Key = "SrsPolicyVersion", Value = "1", DataType = "Integer", Category = "SRS", Description = "Automatically incremented whenever SRS algorithm settings change", MinValue = 1, IsLiveEditable = false, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "SrsMinEf", Value = "1.3", DataType = "Float", Category = "SRS", Description = "Minimum Ease Factor for SM-2 Algorithm", MinValue = 1, MaxValue = 3, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "SrsMaxEf", Value = "4.0", DataType = "Float", Category = "SRS", Description = "Maximum Ease Factor for SM-2 Algorithm", MinValue = 1.3, MaxValue = 5, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "SrsDefaultEf", Value = "2.5", DataType = "Float", Category = "SRS", Description = "Initial Ease Factor assigned to new vocabulary progress", MinValue = 1.3, MaxValue = 4, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "SrsInitialInterval1", Value = "1", DataType = "Integer", Category = "SRS", Description = "First interval in days for SM-2", MinValue = 0, MaxValue = 30, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "SrsInitialInterval2", Value = "6", DataType = "Integer", Category = "SRS", Description = "Second interval in days for SM-2", MinValue = 1, MaxValue = 90, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "SrsMasteredIntervalDays", Value = "21", DataType = "Integer", Category = "SRS", Description = "Minimum interval in days for a vocabulary to be considered mastered", MinValue = 7, MaxValue = 365, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "SrsRetentionBonusPerRepetition", Value = "2", DataType = "Float", Category = "SRS", Description = "Retention score bonus per successful repetition", MinValue = 0, MaxValue = 10, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "SrsRetentionBonusMax", Value = "20", DataType = "Float", Category = "SRS", Description = "Maximum retention score bonus from repetitions", MinValue = 0, MaxValue = 100, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "SrsDesiredRetention", Value = "0.90", DataType = "Float", Category = "SRS", Description = "Target FSRS recall probability for interval scheduling (0.70-0.99)", MinValue = 0.70, MaxValue = 0.99, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "SrsFsrsShadowEnabled", Value = "true", DataType = "Boolean", Category = "SRS", Description = "Compute and log FSRS-5 shadow D/S/R metrics alongside SM-2", LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "WordsPerSession", Value = "5", DataType = "Integer", Category = "LEARNING", Description = "Number of vocabulary items included in each learning or review session", MinValue = 1, MaxValue = 30, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "ListeningMuteCooldownMinutes", Value = "30", DataType = "Integer", Category = "LEARNING", Description = "Cooldown duration in minutes when a user temporarily disables listening questions", MinValue = 1, MaxValue = 1440, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "CatchRateWrongPenalty", Value = "0.05", DataType = "Float", Category = "GAME_BALANCE", Description = "Penalty applied to catch rate for each wrong answer (e.g. 0.05 = 5%)", MinValue = 0, MaxValue = 1, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "XpRewardNewSession", Value = "70", DataType = "Integer", Category = "GAME_BALANCE", Description = "XP rewarded for completing a learning session with new words", MinValue = 0, MaxValue = 10000, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "XpRewardReviewSession", Value = "100", DataType = "Integer", Category = "GAME_BALANCE", Description = "XP rewarded for completing a review session", MinValue = 0, MaxValue = 10000, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "ReviewBaseAP", Value = "3", DataType = "Integer", Category = "GAME_BALANCE", Description = "Base AP rewarded for completing a review session", MinValue = 0, MaxValue = 1000, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "StreakFreezeCostGrowthMaterial", Value = "30", DataType = "Integer", Category = "GAME_BALANCE", Description = "Growth Material required to equip one Streak Freeze charge", MinValue = 5, MaxValue = 500, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "MaxStreakFreezes", Value = "2", DataType = "Integer", Category = "GAME_BALANCE", Description = "Maximum Streak Freeze charges held per user", MinValue = 1, MaxValue = 5, LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                // General Settings
                new SystemConfiguration { Key = "AllowRegistration",     Value = "true",  DataType = "Boolean", Category = "GENERAL",      Description = "Allow new users to register on the platform",                                 LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "MaintenanceMode",       Value = "false", DataType = "Boolean", Category = "GENERAL",      Description = "Show maintenance notice to regular users (does not affect admins)",           LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "MaxGroupSize",          Value = "50",    DataType = "Integer", Category = "GENERAL",      Description = "Maximum number of members allowed in a single user group",                    LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "AppDisplayName",        Value = "VocaMon", DataType = "String", Category = "GENERAL",     Description = "Application display name shown to users in the UI",                          LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                
                // Admin branding configurations
                new SystemConfiguration { Key = "AdminAppName",        Value = "VocaMon Admin", DataType = "String", Category = "GENERAL",     Description = "Application name for the Admin portal",                       LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "AdminAppLogo",        Value = "https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759222012/egg-logo_pflvdz.png", DataType = "String", Category = "GENERAL",     Description = "Logo URL for the Admin portal",                               LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                
                // Web App branding configurations
                new SystemConfiguration { Key = "WebAppName",          Value = "VocaMon", DataType = "String", Category = "GENERAL",     Description = "Application name for the client Web App",                    LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "WebAppSubtitle",      Value = "Học từ vựng cùng thú cưng", DataType = "String", Category = "GENERAL",     Description = "Subtitle/Slogan for the client Web App",                     LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "WebAppLogo",          Value = "https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759222012/egg-logo_pflvdz.png", DataType = "String", Category = "GENERAL",     Description = "Logo URL for the client Web App",                            LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "WebAppFavicon",       Value = "https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759222012/egg-logo_pflvdz.png", DataType = "String", Category = "GENERAL",     Description = "Favicon URL for the client Web App",                         LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                
                // Recommended configurations
                new SystemConfiguration { Key = "ContactEmail",        Value = "support@vocamon.online", DataType = "String", Category = "GENERAL",     Description = "Support/contact email address shown to users",               LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "AllowGoogleLogin",     Value = "true",  DataType = "Boolean", Category = "GENERAL",      Description = "Enable or disable Google OAuth registration and login",       LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "FooterCopyright",      Value = "© 2026 VocaMon. All rights reserved.", DataType = "String", Category = "GENERAL",     Description = "Copyright text shown in the Web App footer",                 LastUpdatedBy = "System", LastUpdatedAt = seedTime },
                new SystemConfiguration { Key = "FacebookUrl",          Value = "https://www.facebook.com/giidavibe/", DataType = "String", Category = "GENERAL",     Description = "Official Facebook Fanpage link",                            LastUpdatedBy = "System", LastUpdatedAt = seedTime },

                // System Settings
                new SystemConfiguration { Key = "LogRetentionDays",      Value = "7",     DataType = "Integer", Category = "SYSTEM",       Description = "Number of days to keep system logs before auto-deleting",                     LastUpdatedBy = "System", LastUpdatedAt = seedTime }
            );

            // PostgreSQL specific configurations
            if (isNpgsql)
            {
                modelBuilder.HasPostgresExtension("citext");
                modelBuilder.Entity<User>().Property(u => u.Email).HasColumnType("citext");
                modelBuilder.Entity<User>().Property(u => u.Username).HasColumnType("citext");
                modelBuilder.Entity<Vocabulary>().Property(v => v.Word).HasColumnType("citext");
                modelBuilder.Entity<VocabularySet>().Property(s => s.Title).HasColumnType("citext");
                modelBuilder.Entity<Pet>().Property(p => p.Name).HasColumnType("citext");
                modelBuilder.Entity<UserGroup>().Property(g => g.Name).HasColumnType("citext");

                // PostgreSQL global UTC ValueConverter for DateTime
                foreach (var entityType in modelBuilder.Model.GetEntityTypes())
                {
                    foreach (var property in entityType.GetProperties())
                    {
                        if (property.ClrType == typeof(DateTime))
                        {
                            property.SetValueConverter(new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
                                v => v.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc),
                                v => DateTime.SpecifyKind(v, DateTimeKind.Utc)));
                        }
                        else if (property.ClrType == typeof(DateTime?))
                        {
                            property.SetValueConverter(new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime?, DateTime?>(
                                v => !v.HasValue ? v : (v.Value.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)),
                                v => !v.HasValue ? v : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)));
                        }
                    }
                }
            }
        }

        private void ConfigureConcurrencyToken<TEntity>(
            ModelBuilder modelBuilder,
            System.Linq.Expressions.Expression<Func<TEntity, byte[]>> propertyExpression) where TEntity : class
        {
            if (Database.IsSqlServer())
            {
                modelBuilder.Entity<TEntity>().Property(propertyExpression).IsRowVersion();
            }
            else if (Database.IsNpgsql())
            {
                modelBuilder.Entity<TEntity>().Property<uint>("xmin").IsRowVersion();
                modelBuilder.Entity<TEntity>().Property(propertyExpression).ValueGeneratedNever();
            }
            else
            {
                modelBuilder.Entity<TEntity>().Property(propertyExpression).IsConcurrencyToken().ValueGeneratedNever();
            }
        }

        private void ConfigureConcurrencyTokenNullable<TEntity>(
            ModelBuilder modelBuilder,
            System.Linq.Expressions.Expression<Func<TEntity, byte[]?>> propertyExpression) where TEntity : class
        {
            if (Database.IsSqlServer())
            {
                modelBuilder.Entity<TEntity>().Property(propertyExpression).IsRowVersion();
            }
            else if (Database.IsNpgsql())
            {
                modelBuilder.Entity<TEntity>().Property<uint>("xmin").IsRowVersion();
                modelBuilder.Entity<TEntity>().Property(propertyExpression).ValueGeneratedNever();
            }
            else
            {
                modelBuilder.Entity<TEntity>().Property(propertyExpression).IsConcurrencyToken().ValueGeneratedNever();
            }
        }

        private static PetEffectDefinition EffectSeed(
            int id, string code, string name, string consumer, string unit,
            decimal minimum, decimal maximum, int order, string missingBehavior, decimal? missingValue)
        {
            var seedTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            return new PetEffectDefinition
            {
                Id = id, CatalogReleaseId = 1, Code = code, DisplayName = name,
                Description = $"Canonical definition for {name.ToLowerInvariant()}.",
                ConsumerModule = consumer, Unit = unit, MinimumValue = minimum,
                MaximumValue = maximum, ApplicationOrder = order,
                MissingBehavior = missingBehavior, MissingValue = missingValue,
                CreatedAtUtc = seedTime, UpdatedAtUtc = seedTime
            };
        }

}   // class WordSoulDbContext

}   // namespace WordSoul.Infrastructure.Persistence

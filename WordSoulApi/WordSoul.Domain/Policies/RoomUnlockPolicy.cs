namespace WordSoul.Domain.Policies;

public static class RoomUnlockPolicy
{
    public const string ContractVersion = "M08-ROOM-UNLOCK-CRITERIA-1.0";
    public const string PlayerLevelPolicyVersion = "M01-USER-XP-LEVEL-1.0";
    public const string SrsMasteryPolicyVersion = "M04-SRS-MEMORY-STATE-1.0";
    public const int ExperiencePerLevel = 100;

    public static int CalculatePlayerLevel(int experience) =>
        1 + Math.Max(0, experience) / ExperiencePerLevel;

    public static RoomUnlockEvaluation Evaluate(RoomUnlockCriteria criteria, RoomUnlockContext context)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        ArgumentNullException.ThrowIfNull(context);

        if (criteria.RequiredLevel < 1)
            throw new ArgumentOutOfRangeException(nameof(criteria), "RequiredLevel must be at least 1.");
        if (criteria.RequiredSrsMasteredWords < 0)
            throw new ArgumentOutOfRangeException(nameof(criteria), "RequiredSrsMasteredWords cannot be negative.");
        if (!string.Equals(criteria.CriteriaVersion, ContractVersion, StringComparison.Ordinal))
            throw new InvalidOperationException($"Unsupported room unlock criteria version '{criteria.CriteriaVersion}'.");

        var missing = new List<RoomUnlockRequirement>();
        if (!criteria.IsActive)
        {
            missing.Add(new("ROOM_INACTIVE", "GymLeaders.IsActive",
                RoomDependencyGraphPolicy.ContractVersion, 1, 0,
                "This room is temporarily unavailable; dependent active rooms bypass it."));
            return new(
                criteria.RoomId,
                context.IsCompleted ? "COMPLETED" : "UNAVAILABLE",
                false,
                criteria.CriteriaVersion,
                context.EvaluatedAtUtc,
                context.PlayerLevel,
                context.SrsMasteredWords,
                criteria.ConfiguredPrerequisiteRoomId,
                criteria.EffectivePrerequisiteRoomId,
                missing);
        }

        if (context.PlayerLevel < criteria.RequiredLevel)
            missing.Add(new("PLAYER_LEVEL_REQUIRED", "Users.XP", PlayerLevelPolicyVersion,
                criteria.RequiredLevel, context.PlayerLevel,
                $"Reach player level {criteria.RequiredLevel} (current: {context.PlayerLevel})."));

        if (context.SrsMasteredWords < criteria.RequiredSrsMasteredWords)
            missing.Add(new("SRS_MASTERED_WORDS_REQUIRED", "UserVocabularyProgress.MemoryState=Mastered",
                SrsMasteryPolicyVersion, criteria.RequiredSrsMasteredWords, context.SrsMasteredWords,
                $"Master at least {criteria.RequiredSrsMasteredWords} vocabulary words (current: {context.SrsMasteredWords})."));

        if (criteria.EffectivePrerequisiteRoomId is int prerequisiteRoomId
            && !context.DefeatedRoomIds.Contains(prerequisiteRoomId))
            missing.Add(new("PREREQUISITE_ROOM_REQUIRED", "UserGymProgress.Status=Defeated",
                RoomDependencyGraphPolicy.ContractVersion, prerequisiteRoomId, null,
                $"Defeat prerequisite room {prerequisiteRoomId}."));

        return new(
            criteria.RoomId,
            context.IsCompleted ? "COMPLETED" : missing.Count == 0 ? "UNLOCKED" : "LOCKED",
            context.IsCompleted || missing.Count == 0,
            criteria.CriteriaVersion,
            context.EvaluatedAtUtc,
            context.PlayerLevel,
            context.SrsMasteredWords,
            criteria.ConfiguredPrerequisiteRoomId,
            criteria.EffectivePrerequisiteRoomId,
            missing);
    }
}

public static class RoomUnlockTriggerSources
{
    public const string PveVictory = "PVE_VICTORY";
    public const string LevelUp = "LEVEL_UP";
    public const string AdminOverride = "ADMIN_OVERRIDE";
    public const string ProgressionReconciliation = "PROGRESSION_RECONCILIATION";

    public static bool IsSupported(string value) => value is
        PveVictory or LevelUp or AdminOverride or ProgressionReconciliation;
}

public sealed record RoomUnlockCriteria(int RoomId, int RequiredLevel,
    int RequiredSrsMasteredWords, int? ConfiguredPrerequisiteRoomId,
    int? EffectivePrerequisiteRoomId, bool IsActive, string CriteriaVersion);

public sealed record RoomUnlockContext(int PlayerLevel, int SrsMasteredWords,
    IReadOnlySet<int> DefeatedRoomIds, bool IsCompleted, DateTime EvaluatedAtUtc);

public sealed record RoomUnlockRequirement(string Code, string Source, string SourceVersion,
    int Required, int? Current, string Message);

public sealed record RoomUnlockEvaluation(int RoomId, string Status, bool IsUnlocked,
    string CriteriaVersion, DateTime EvaluatedAtUtc, int CurrentLevel,
    int CurrentSrsMasteredWords, int? ConfiguredPrerequisiteRoomId,
    int? EffectivePrerequisiteRoomId,
    IReadOnlyList<RoomUnlockRequirement> MissingPrerequisites);

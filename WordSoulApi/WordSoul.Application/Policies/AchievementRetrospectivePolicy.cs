using WordSoul.Domain.Enums;

namespace WordSoul.Application.Policies;

public enum AchievementRetrospectiveSource
{
    VocabularyFirstLearnedLedger,
    CompletedSetReceipt,
    PetAcquisitionReceipt,
    GymFirstDefeatReceipt,
    PronunciationQualifiedAttempt,
    ConsecutiveActivityDayLedger
}

public enum AchievementRetrospectiveStatus
{
    Eligible,
    NotEligible,
    Indeterminate
}

public sealed record AchievementRetrospectiveInput(
    ConditionType ConditionType,
    AchievementRetrospectiveSource Source,
    int EvidenceCount,
    int TargetCount,
    DateTime AccountCreatedAtUtc,
    DateTime CoverageStartedAtUtc,
    DateTime CoverageEndedAtUtc,
    DateTime CutoffAtUtc,
    bool SourceAvailable,
    string? SourceVersion);

public sealed record AchievementRetrospectiveResult(
    AchievementRetrospectiveStatus Status,
    int? VerifiedCount,
    string ReasonCode,
    string LearnerMessage,
    DateTime WindowStartedAtUtc,
    DateTime WindowEndedAtUtc,
    string PolicyVersion);

public static class AchievementRetrospectivePolicy
{
    public const string Version = "M07-ACHIEVEMENT-RETROSPECTIVE-1.0";

    private static readonly IReadOnlyDictionary<ConditionType, AchievementRetrospectiveSource> TrustedSources =
        new Dictionary<ConditionType, AchievementRetrospectiveSource>
        {
            [ConditionType.MasterWords] = AchievementRetrospectiveSource.VocabularyFirstLearnedLedger,
            [ConditionType.CompletedSet] = AchievementRetrospectiveSource.CompletedSetReceipt,
            [ConditionType.CatchedPets] = AchievementRetrospectiveSource.PetAcquisitionReceipt,
            [ConditionType.GymDefeated] = AchievementRetrospectiveSource.GymFirstDefeatReceipt,
            [ConditionType.PronunciationMastered] = AchievementRetrospectiveSource.PronunciationQualifiedAttempt,
            [ConditionType.DailyStreak] = AchievementRetrospectiveSource.ConsecutiveActivityDayLedger
        };

    public static AchievementRetrospectiveResult Evaluate(AchievementRetrospectiveInput input)
    {
        Validate(input);
        var unavailable = !input.SourceAvailable || string.IsNullOrWhiteSpace(input.SourceVersion);
        var sourceMismatch = !TrustedSources.TryGetValue(input.ConditionType, out var trusted) || trusted != input.Source;
        var incompleteWindow = input.CoverageStartedAtUtc > input.AccountCreatedAtUtc ||
                               input.CoverageEndedAtUtc < input.CutoffAtUtc;

        if (unavailable || sourceMismatch || incompleteWindow)
        {
            var reason = unavailable
                ? "SOURCE_UNAVAILABLE"
                : sourceMismatch
                    ? "UNTRUSTED_SOURCE"
                    : "INCOMPLETE_HISTORY_WINDOW";
            return Result(
                AchievementRetrospectiveStatus.Indeterminate,
                null,
                reason,
                "We do not have enough reliable history to assess this achievement fairly.",
                input);
        }

        return input.EvidenceCount >= input.TargetCount
            ? Result(
                AchievementRetrospectiveStatus.Eligible,
                input.EvidenceCount,
                "VERIFIED_THRESHOLD_REACHED",
                "Your verified past activity qualifies for this achievement.",
                input)
            : Result(
                AchievementRetrospectiveStatus.NotEligible,
                input.EvidenceCount,
                "VERIFIED_THRESHOLD_NOT_REACHED",
                "Your verified history is preserved, but it does not yet reach this achievement tier.",
                input);
    }

    public static AchievementRetrospectiveSource GetTrustedSource(ConditionType conditionType) =>
        TrustedSources.TryGetValue(conditionType, out var source)
            ? source
            : throw new ArgumentOutOfRangeException(nameof(conditionType), "Unsupported achievement condition type.");

    private static void Validate(AchievementRetrospectiveInput input)
    {
        if (input.EvidenceCount < 0)
            throw new ArgumentOutOfRangeException(nameof(input), "Evidence count cannot be negative.");
        if (input.TargetCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(input), "Target count must be positive.");
        if (input.AccountCreatedAtUtc.Kind != DateTimeKind.Utc ||
            input.CoverageStartedAtUtc.Kind != DateTimeKind.Utc ||
            input.CoverageEndedAtUtc.Kind != DateTimeKind.Utc ||
            input.CutoffAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Retrospective boundaries must be UTC.", nameof(input));
        if (input.CoverageStartedAtUtc > input.CoverageEndedAtUtc ||
            input.CutoffAtUtc < input.AccountCreatedAtUtc)
            throw new ArgumentException("Retrospective history window is invalid.", nameof(input));
    }

    private static AchievementRetrospectiveResult Result(
        AchievementRetrospectiveStatus status,
        int? count,
        string reason,
        string message,
        AchievementRetrospectiveInput input) => new(
            status,
            count,
            reason,
            message,
            input.AccountCreatedAtUtc,
            input.CutoffAtUtc,
            Version);
}

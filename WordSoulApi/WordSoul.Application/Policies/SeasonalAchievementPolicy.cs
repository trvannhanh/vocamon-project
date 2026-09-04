using System.Text.RegularExpressions;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Policies;

public static partial class SeasonalAchievementPolicy
{
    public const string Version = "M07-HIDDEN-SEASONAL-ACHIEVEMENT-1.0";
    public const string SecretName = "Thành tựu bí mật";

    public static void Validate(Achievement achievement)
    {
        if (!Enum.IsDefined(achievement.Visibility))
            throw new InvalidOperationException("Achievement visibility is invalid.");
        if (achievement.HiddenHint?.Length > 300)
            throw new InvalidOperationException("Achievement hidden hint exceeds 300 characters.");
        if (achievement.Visibility == AchievementVisibility.TeaserUntilUnlocked &&
            string.IsNullOrWhiteSpace(achievement.HiddenHint))
            throw new InvalidOperationException("A teaser achievement requires a non-empty hidden hint.");
        if (achievement.Visibility != AchievementVisibility.TeaserUntilUnlocked &&
            !string.IsNullOrWhiteSpace(achievement.HiddenHint))
            throw new InvalidOperationException("Only teaser achievements may define a hidden hint.");

        var seasonal = !string.IsNullOrWhiteSpace(achievement.SeasonCode);
        if (seasonal && !SafeCode().IsMatch(achievement.SeasonCode!))
            throw new InvalidOperationException("Achievement season code is invalid.");
        if (seasonal && achievement.EffectiveUntilUtc is null)
            throw new InvalidOperationException("A seasonal achievement requires an effective end.");
        if (seasonal && achievement.RewardClaimUntilUtc is null)
            throw new InvalidOperationException("A seasonal achievement requires a published reward deadline.");
        if (!seasonal && achievement.RewardClaimUntilUtc is not null)
            throw new InvalidOperationException("A permanent achievement reward must not expire.");
        if (achievement.RewardClaimUntilUtc is { Kind: not DateTimeKind.Utc })
            throw new InvalidOperationException("Achievement reward deadline must be UTC.");
        if (achievement.RewardClaimUntilUtc < achievement.EffectiveUntilUtc)
            throw new InvalidOperationException("Achievement reward deadline must not precede the season end.");
    }

    public static bool IsRevealed(Achievement achievement, UserAchievement state) =>
        achievement.Visibility == AchievementVisibility.Public || state.IsCompleted;

    public static string LifecycleStatus(Achievement achievement, UserAchievement state, DateTime now)
    {
        if (achievement.RetiredAtUtc is { } retiredAt && now >= retiredAt) return "Retired";
        if (achievement.EffectiveFromUtc is { } from && now < from) return "Upcoming";
        if (achievement.EffectiveUntilUtc is { } until && now >= until) return "SeasonEnded";
        return "Active";
    }

    public static string ProgressStatus(UserAchievement state, bool revealed)
    {
        if (!revealed) return "Hidden";
        if (state.IsClaimed) return "Claimed";
        if (state.IsCompleted) return "Completed";
        return state.ProgressValue > 0 ? "InProgress" : "NotStarted";
    }

    public static string RewardStatus(Achievement achievement, UserAchievement state, DateTime now)
    {
        if (state.IsClaimed) return "Claimed";
        if (!state.IsCompleted)
            return achievement.EffectiveUntilUtc is { } until && now >= until ? "ExpiredNotEarned" : "Locked";
        if (achievement.RewardClaimUntilUtc is { } deadline && now >= deadline)
            return string.IsNullOrWhiteSpace(achievement.RewardPackageCode)
                ? "AvailableAfterDeadline"
                : "PendingAfterDeadline";
        return "Available";
    }

    [GeneratedRegex("^[A-Z][A-Z0-9_:-]{2,99}$", RegexOptions.CultureInvariant)]
    private static partial Regex SafeCode();
}

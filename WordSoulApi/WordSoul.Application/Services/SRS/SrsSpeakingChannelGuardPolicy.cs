using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services.SRS;

public sealed record SrsSpeakingGuardDecision(
    bool Applied,
    double EffectiveEaseFactor,
    int EffectiveIntervalDays,
    int EffectiveRepetition,
    DateTime NextReviewUtc,
    string EffectiveMemoryState);

/// <summary>
/// Rule-based channel prior (SRS Phase 3 preparation):
/// Protects Mastered lexical memory from being demoted to "Relearning" after a Stage 0 Speaking failure,
/// shortening the next check-in to 3-7 days instead of wiping repetition/mastery.
/// </summary>
public sealed class SrsSpeakingChannelGuardPolicy
{
    public const string PolicyVersion = "m04-speaking-channel-guard-v1";

    public SrsSpeakingGuardDecision Evaluate(
        UserVocabularyProgress progress,
        int grade,
        QuestionType? recallQuestionType,
        DateTime utcNow,
        SrsAlgorithmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(progress);
        ArgumentNullException.ThrowIfNull(settings);

        var isMasteredTier =
            string.Equals(progress.MemoryState, "Mastered", StringComparison.Ordinal) ||
            (progress.Repetition >= 3 && progress.Interval >= settings.MasteredIntervalDays);

        if (recallQuestionType != QuestionType.Speaking || grade >= 3 || !isMasteredTier)
        {
            return new SrsSpeakingGuardDecision(
                Applied: false,
                progress.EasinessFactor,
                progress.Interval,
                progress.Repetition,
                progress.NextReviewTime,
                progress.MemoryState);
        }

        var conservativeDays = Math.Clamp(
            (int)Math.Round(progress.Interval * 0.5, MidpointRounding.AwayFromZero),
            3,
            7);
        var nudgedEf = Math.Max(
            settings.MinEaseFactor,
            Math.Round(progress.EasinessFactor - 0.05, 4));

        return new SrsSpeakingGuardDecision(
            Applied: true,
            EffectiveEaseFactor: nudgedEf,
            EffectiveIntervalDays: progress.Interval,
            EffectiveRepetition: progress.Repetition,
            NextReviewUtc: utcNow.AddDays(conservativeDays),
            EffectiveMemoryState: "Mastered");
    }
}

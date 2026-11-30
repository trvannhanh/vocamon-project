using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Learning.QuestionFlow;

/// <summary>
/// Selects and pins the Stage 0 (InitialRecall) modality for Review v6 based on SRS maturity
/// and runtime availability of audio/speaking/context assets.
/// </summary>
public sealed class ReviewModalitySelector
{
    public (QuestionType QuestionType, QuestionVariant Variant) SelectInitialRecallModality(
        UserVocabularyProgress? progress,
        Vocabulary vocabulary,
        bool speakingAvailable,
        bool listeningAvailable,
        int secondIntervalDays = 6,
        int masteredIntervalDays = 21)
    {
        ArgumentNullException.ThrowIfNull(vocabulary);

        var repetition = progress?.Repetition ?? 0;
        var interval = progress?.Interval ?? 0;
        var hasAudio = !string.IsNullOrWhiteSpace(vocabulary.PronunciationUrl);
        var hasContextSentence = ContextSentenceResolver.ResolvePromptSource(vocabulary) is not null;

        var textFallback = hasContextSentence
            ? (QuestionType.FillInBlank, QuestionVariant.FillInContext)
            : (QuestionType.FillInBlank, QuestionVariant.WordFromMeaning);

        // Mature / Mastered tier: prioritize Speaking, but step down 1 tier if the previous recall lapsed
        // to avoid repeatedly penalizing microphone/pronunciation difficulties.
        if (interval >= masteredIntervalDays && repetition >= 3)
        {
            var previousRecallFailed = progress is { LastGrade: < 3 } && progress.InitialRecallCount > 0;
            if (speakingAvailable && !previousRecallFailed)
                return (QuestionType.Speaking, QuestionVariant.SpeakWord);
            if (listeningAvailable && hasAudio)
                return (QuestionType.Listening, QuestionVariant.ListenAndType);
            return textFallback;
        }

        // Intermediate tier: prioritize Listening, fallback to FillInBlank
        if (repetition >= 2 && interval >= secondIntervalDays)
        {
            if (listeningAvailable && hasAudio)
                return (QuestionType.Listening, QuestionVariant.ListenAndType);
            return textFallback;
        }

        // Early learning / relearning tier: contextual recall or meaning-to-word recall
        return textFallback;
    }
}

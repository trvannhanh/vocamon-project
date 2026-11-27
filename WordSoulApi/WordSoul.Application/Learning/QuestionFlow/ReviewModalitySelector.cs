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
        var hasContextSentence = !string.IsNullOrWhiteSpace(vocabulary.Description)
            && !string.IsNullOrWhiteSpace(vocabulary.Word)
            && vocabulary.Description.Contains(vocabulary.Word, StringComparison.OrdinalIgnoreCase);

        var textFallback = hasContextSentence
            ? (QuestionType.FillInBlank, QuestionVariant.FillInContext)
            : (QuestionType.FillInBlank, QuestionVariant.WordFromMeaning);

        // Mature / Mastered tier: prioritize Speaking, fallback to Listening, then FillInBlank
        if (interval >= masteredIntervalDays && repetition >= 3)
        {
            if (speakingAvailable)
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

using WordSoul.Application.DTOs.Vocabulary;

namespace WordSoul.Application.Policies;

public static class AiContentEditorPolicy
{
    public const string Version = "M02-AI-CONTENT-EDITOR-FLOW-1.1";
    private static readonly HashSet<string> PartsOfSpeech =
        ["noun", "verb", "adjective", "adverb", "pronoun", "preposition",
         "conjunction", "interjection", "determiner", "auxiliaryverb", "particle"];
    private static readonly HashSet<string> CefrLevels = ["A1", "A2", "B1", "B2", "C1", "C2"];

    public static AiGeneratedVocabularyDto ValidateAndNormalize(AiGeneratedVocabularyDto content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var normalized = new AiGeneratedVocabularyDto
        {
            Word = content.Word?.Trim() ?? string.Empty,
            Meaning = content.Meaning?.Trim() ?? string.Empty,
            Pronunciation = content.Pronunciation?.Trim() ?? string.Empty,
            PartOfSpeech = content.PartOfSpeech?.Trim().ToLowerInvariant() ?? string.Empty,
            CefrLevel = content.CefrLevel?.Trim().ToUpperInvariant() ?? string.Empty,
            Description = content.Description?.Trim() ?? string.Empty,
            ExampleSentence = content.ExampleSentence?.Trim() ?? string.Empty
        };

        Require(normalized.Word, "AI_CONTENT_WORD_REQUIRED");
        if (normalized.Word.Length > 80)
            throw new InvalidOperationException("AI_CONTENT_WORD_TOO_LONG");
        Require(normalized.Meaning, "AI_CONTENT_MEANING_REQUIRED");
        Require(normalized.Pronunciation, "AI_CONTENT_PRONUNCIATION_REQUIRED");
        Require(normalized.PartOfSpeech, "AI_CONTENT_PART_OF_SPEECH_REQUIRED");
        Require(normalized.CefrLevel, "AI_CONTENT_CEFR_LEVEL_REQUIRED");
        Require(normalized.Description, "AI_CONTENT_DESCRIPTION_REQUIRED");
        Require(normalized.ExampleSentence, "AI_CONTENT_EXAMPLE_REQUIRED");
        if (!PartsOfSpeech.Contains(normalized.PartOfSpeech))
            throw new InvalidOperationException("AI_CONTENT_PART_OF_SPEECH_INVALID");
        if (!CefrLevels.Contains(normalized.CefrLevel))
            throw new InvalidOperationException("AI_CONTENT_CEFR_LEVEL_INVALID");

        var quality = AiVocabularyQualityPolicy.EvaluateOutput(normalized.Word, normalized);
        if (!quality.IsAccepted)
            throw new InvalidOperationException(quality.Flags.FirstOrDefault() ??
                                                quality.ReasonCode ??
                                                "AI_CONTENT_QUALITY_REJECTED");
        return normalized;
    }

    public static string ValidateReason(string? reason)
    {
        var normalized = reason?.Trim() ?? string.Empty;
        if (normalized.Length == 0)
            throw new InvalidOperationException("AI_REJECTION_REASON_REQUIRED");
        if (normalized.Length > 500)
            throw new InvalidOperationException("AI_REJECTION_REASON_TOO_LONG");
        return normalized;
    }

    public static string? NormalizeApprovalNotes(string? notes)
    {
        var normalized = notes?.Trim();
        if (normalized?.Length > 500)
            throw new InvalidOperationException("AI_APPROVAL_NOTES_TOO_LONG");
        return string.IsNullOrEmpty(normalized) ? null : normalized;
    }

    private static void Require(string value, string code)
    {
        if (value.Length == 0) throw new InvalidOperationException(code);
    }
}

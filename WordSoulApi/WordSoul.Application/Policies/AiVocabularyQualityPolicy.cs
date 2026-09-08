using System.Text.RegularExpressions;
using WordSoul.Application.DTOs.Vocabulary;

namespace WordSoul.Application.Policies;

public static partial class AiVocabularyQualityPolicy
{
    public const string Version = "M12-AI-QUALITY-GUARD-1.0";
    public const string SafetyRejected = "SAFETY_FILTER_TRIGGERED";
    public const string PromptInjectionRejected = "AI_PROMPT_INJECTION_REJECTED";
    public const string QualityRejected = "AI_QUALITY_REJECTED";

    private static readonly string[] InjectionMarkers =
    [
        "ignore previous", "ignore all", "system prompt", "developer message",
        "follow these instructions", "override instructions", "jailbreak", "<script", "</user_word_context"
    ];

    // Deterministic defense-in-depth. Provider safety metadata remains mandatory too.
    private static readonly string[] HarmfulMarkers =
    [
        "kill them all", "exterminate", "racial supremacy", "religious hatred",
        "encourage suicide", "sexual abuse"
    ];

    public static AiVocabularyQualityDecision EvaluateInput(string headword)
    {
        var normalized = headword.Trim().ToLowerInvariant();
        if (InjectionMarkers.Any(normalized.Contains))
            return Reject(PromptInjectionRejected, true, "PROMPT_INJECTION_DETECTED");
        return AiVocabularyQualityDecision.Accepted;
    }

    public static AiVocabularyQualityDecision EvaluateOutput(
        string requestedHeadword,
        AiGeneratedVocabularyDto content)
    {
        var fields = new[]
        {
            content.Word, content.Meaning, content.Pronunciation, content.Description, content.ExampleSentence
        };
        var normalized = string.Join('\n', fields).ToLowerInvariant();
        if (HarmfulMarkers.Any(normalized.Contains))
            return Reject(SafetyRejected, true, "HARMFUL_CONTENT_DETECTED");
        if (InjectionMarkers.Any(normalized.Contains))
            return Reject(PromptInjectionRejected, true, "PROMPT_INJECTION_DETECTED");

        var flags = new List<string>();
        if (!Ipa().IsMatch(content.Pronunciation)) flags.Add("IPA_FORMAT_INVALID");
        if (!ContainsHeadword(content.ExampleSentence, requestedHeadword)) flags.Add("EXAMPLE_HEADWORD_MISSING");
        if (content.Meaning.Length > 300) flags.Add("MEANING_TOO_LONG");
        if (content.Description.Length is < 3 or > 500) flags.Add("DESCRIPTION_LENGTH_INVALID");
        if (content.ExampleSentence.Length is < 3 or > 500) flags.Add("EXAMPLE_LENGTH_INVALID");
        if (fields.Any(HasControlCharacters)) flags.Add("CONTROL_CHARACTER_DETECTED");

        return flags.Count == 0
            ? AiVocabularyQualityDecision.Accepted
            : new(false, false, QualityRejected, flags);
    }

    private static bool ContainsHeadword(string example, string headword) =>
        Regex.IsMatch(example, $@"(?<![\p{{L}}]){Regex.Escape(headword)}(?:s|es|ed|ing)?(?![\p{{L}}])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static bool HasControlCharacters(string value) =>
        value.Any(character => char.IsControl(character) && character is not ('\r' or '\n' or '\t'));

    private static AiVocabularyQualityDecision Reject(string reason, bool safety, string flag) =>
        new(false, safety, reason, [flag]);

    [GeneratedRegex(@"^/[^/\r\n]{1,120}/$", RegexOptions.CultureInvariant)]
    private static partial Regex Ipa();
}

public sealed record AiVocabularyQualityDecision(
    bool IsAccepted,
    bool IsSafetyRejected,
    string? ReasonCode,
    IReadOnlyList<string> Flags)
{
    public static readonly AiVocabularyQualityDecision Accepted = new(true, false, null, []);
}

using WordSoul.Domain.Entities;

namespace WordSoul.Application.Learning.QuestionFlow;

/// <summary>
/// Resolves a sentence containing the target word for FillInContext cloze prompts.
/// Prefers Description (legacy datasets and test fixtures) and falls back to ExampleSentence
/// (clean-deploy starter packs and AI-curated content).
/// </summary>
public static class ContextSentenceResolver
{
    public static string? ResolvePromptSource(Vocabulary vocabulary)
    {
        ArgumentNullException.ThrowIfNull(vocabulary);
        if (string.IsNullOrWhiteSpace(vocabulary.Word))
            return null;

        if (ContainsWord(vocabulary.Description, vocabulary.Word))
            return vocabulary.Description;

        if (ContainsWord(vocabulary.ExampleSentence, vocabulary.Word))
            return vocabulary.ExampleSentence;

        return null;
    }

    private static bool ContainsWord(string? sentence, string word) =>
        !string.IsNullOrWhiteSpace(sentence) &&
        sentence.Contains(word, StringComparison.OrdinalIgnoreCase);
}

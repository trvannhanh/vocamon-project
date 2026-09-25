using WordSoul.Application.Exceptions;

namespace WordSoul.Application.Policies;

public static class AiPreviewRequestPolicy
{
    public const string Version = "M02-AI-PREVIEW-REQUEST-1.1";
    public const int MaxItems = 20;
    public const int MaxWordLength = 100;
    public const string ReusedStatus = "REUSED";
    public const string CatalogSource = "WORDSOUL_CATALOG";

    public static IReadOnlyList<string> ValidateAndNormalize(IReadOnlyList<string>? words)
    {
        if (words is null || words.Count == 0)
            throw new BadRequestException("At least one word is required.");
        if (words.Count > MaxItems)
            throw new AiPreviewBatchSizeExceededException(words.Count, MaxItems);

        var normalized = new List<string>(words.Count);
        foreach (var rawWord in words)
        {
            if (string.IsNullOrWhiteSpace(rawWord))
                throw new BadRequestException("Preview words must not be empty.");
            if (rawWord.Any(char.IsControl))
                throw new BadRequestException("Preview words must not contain control characters.");

            var word = rawWord.Trim().ToLowerInvariant();
            if (word.Length > MaxWordLength)
                throw new BadRequestException(
                    $"Preview words must contain at most {MaxWordLength} characters.");
            normalized.Add(word);
        }

        return normalized;
    }
}

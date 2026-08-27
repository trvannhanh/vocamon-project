using System.Text;
using System.Text.Json;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Exceptions;

namespace WordSoul.Application.Services;

public static class PronunciationPracticePagination
{
    public const string Version = "M05-PRACTICE-PAGINATION-LIMITS-1.1";
    public const int MinimumPageSize = 5;
    public const int DefaultPageSize = 10;
    public const int MaximumPageSize = 20;
    public const string NoEligibleWords = "NO_ELIGIBLE_WORDS";
    public const string AllPracticeCompletedToday = "ALL_PRACTICE_COMPLETED_TODAY";
    public const string NoMoreWordsAvailable = "NO_MORE_WORDS_AVAILABLE";
    public static readonly TimeSpan CursorLifetime = TimeSpan.FromHours(1);

    public static int NormalizePageSize(int? requested) =>
        Math.Clamp(requested ?? DefaultPageSize, MinimumPageSize, MaximumPageSize);

    internal static string EncodeCursor(PronunciationPracticeCursor cursor)
    {
        var json = JsonSerializer.Serialize(cursor);
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(json))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    internal static PronunciationPracticeCursor DecodeCursor(string encoded)
    {
        if (string.IsNullOrWhiteSpace(encoded) || encoded.Length > 1024)
            throw InvalidCursor();

        try
        {
            var base64 = encoded.Replace('-', '+').Replace('_', '/');
            base64 = base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '=');
            var cursor = JsonSerializer.Deserialize<PronunciationPracticeCursor>(
                Encoding.UTF8.GetString(Convert.FromBase64String(base64)));
            if (cursor is null || cursor.ContractVersion != Version || cursor.VocabularyId <= 0 ||
                cursor.AsOfUtc == default || string.IsNullOrWhiteSpace(cursor.QueueMode) ||
                cursor.PriorityPolicyVersion != PronunciationPriorityCalculator.Version ||
                cursor.QueueMode is not ("STARTER" or "ADAPTIVE_STARTER" or "ADAPTIVE") ||
                !double.IsFinite(cursor.PriorityScore) || cursor.PriorityScore is < 0 or > 100)
                throw InvalidCursor();
            var normalized = cursor with { AsOfUtc = NormalizeUtc(cursor.AsOfUtc) };
            var nowUtc = DateTime.UtcNow;
            if (normalized.AsOfUtc > nowUtc.AddMinutes(1) || nowUtc - normalized.AsOfUtc > CursorLifetime)
                throw new BadRequestException("Practice cursor has expired. Restart pagination.");
            return normalized;
        }
        catch (BadRequestException)
        {
            throw;
        }
        catch (Exception exception) when (exception is FormatException or JsonException or ArgumentException)
        {
            throw InvalidCursor();
        }
    }

    internal static IReadOnlyList<PronunciationWordDto> AfterCursor(
        IReadOnlyList<PronunciationWordDto> ordered,
        PronunciationPracticeCursor cursor)
    {
        var currentMode = ordered.FirstOrDefault()?.PracticeQueueMode;
        if (currentMode is not null && !string.Equals(currentMode, cursor.QueueMode, StringComparison.Ordinal))
            throw new BadRequestException("Practice cursor no longer matches the current queue mode. Restart pagination.");
        var currentStarterVersion = ordered.FirstOrDefault()?.StarterCatalogVersion;
        if (currentMode is "STARTER" or "ADAPTIVE_STARTER" &&
            !string.Equals(currentStarterVersion, cursor.StarterCatalogVersion, StringComparison.Ordinal))
            throw new BadRequestException("Practice cursor no longer matches the starter catalog. Restart pagination.");

        if (cursor.QueueMode == "STARTER")
        {
            if (cursor.StarterPosition is null)
                throw InvalidCursor();
            return ordered.Where(item => item.StarterPosition > cursor.StarterPosition).ToList();
        }

        return ordered.Where(item =>
                item.PracticePriorityScore < cursor.PriorityScore ||
                (item.PracticePriorityScore.Equals(cursor.PriorityScore) && item.VocabularyId > cursor.VocabularyId))
            .ToList();
    }

    internal static PronunciationPracticeCursor CreateCursor(
        PronunciationWordDto lastItem,
        DateTime asOfUtc) => new(
            Version,
            NormalizeUtc(asOfUtc),
            lastItem.PracticeQueueMode,
            PronunciationPriorityCalculator.Version,
            lastItem.StarterCatalogVersion,
            lastItem.PracticePriorityScore,
            lastItem.VocabularyId,
            lastItem.StarterPosition);

    private static BadRequestException InvalidCursor() =>
        new("Practice cursor is invalid or incompatible. Restart pagination.");

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}

internal sealed record PronunciationPracticeCursor(
    string ContractVersion,
    DateTime AsOfUtc,
    string QueueMode,
    string PriorityPolicyVersion,
    string? StarterCatalogVersion,
    double PriorityScore,
    int VocabularyId,
    int? StarterPosition);

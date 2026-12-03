using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.Battle;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Infrastructure.Persistence;

public sealed class BattleQuestionSetProvider(WordSoulDbContext db) : IBattleQuestionSetProvider
{
    private static readonly string[] EligibleMemoryStates = ["Learning", "Review", "Mastered"];

    public async Task<BattleQuestionSetDto> CreatePveSetAsync(
        int userId,
        VocabularySetTheme theme,
        CEFRLevel difficulty,
        int requiredCount,
        CancellationToken ct = default)
    {
        // Realm Warden trials cover all active published vocabulary in the Biome at or above RequiredCefrLevel,
        // prioritizing the learner's own studied words in that Theme (exact CEFR first, then higher CEFR learned words).
        var inRoomScope = db.Vocabularies
            .AsNoTracking()
            .Where(vocabulary =>
                vocabulary.PublicationStatus == VocabularyPublicationStatus.Published &&
                vocabulary.CEFRLevel.HasValue &&
                vocabulary.CEFRLevel.Value >= difficulty &&
                vocabulary.SetVocabularies.Any(link =>
                    link.VocabularySet!.IsActive &&
                    link.VocabularySet.IsPublic &&
                    link.VocabularySet.Theme == theme));

        var learned = await inRoomScope
            .Where(vocabulary => vocabulary.UserVocabularyProgresses.Any(progress =>
                progress.UserId == userId && EligibleMemoryStates.Contains(progress.MemoryState)))
            .OrderBy(vocabulary => vocabulary.CEFRLevel == difficulty ? 0 : 1)
            .ThenBy(vocabulary => vocabulary.Id)
            .Take(requiredCount)
            .ToListAsync(ct);

        var selected = learned.ToList();
        if (selected.Count < requiredCount)
        {
            var selectedIds = selected.Select(vocabulary => vocabulary.Id).ToArray();
            var fallback = await inRoomScope
                .Where(vocabulary => !selectedIds.Contains(vocabulary.Id))
                .OrderBy(vocabulary => vocabulary.CEFRLevel == difficulty ? 0 : 1)
                .ThenBy(vocabulary => vocabulary.Id)
                .Take(requiredCount - selected.Count)
                .ToListAsync(ct);
            selected.AddRange(fallback);
        }

        var result = BuildValidated(
            selected,
            requiredCount,
            vocabulary => learned.Any(item => item.Id == vocabulary.Id)
                ? PveQuestionScopePolicy.Learned
                : PveQuestionScopePolicy.UnlearnedFallback,
            new PveQuestionScopeDto
            {
                PolicyVersion = PveQuestionScopePolicy.Version,
                ThemeCode = theme.ToString(),
                DifficultyCode = difficulty.ToString(),
                FallbackPolicyCode = PveQuestionScopePolicy.FallbackPolicy,
                LearnedItemCount = learned.Count,
                UnlearnedItemCount = selected.Count - learned.Count
            });
        PveQuestionScopePolicy.EnsureValid(result, requiredCount);
        BattleQuestionSetPolicy.EnsureValid(result, requiredCount);
        return result;
    }

    public async Task<BattleQuestionSetDto> CreatePvpSetAsync(
        int challengerUserId,
        int opponentUserId,
        int requiredCount,
        CancellationToken ct = default)
    {
        var challengerCount = (requiredCount + 1) / 2;
        var opponentCount = requiredCount - challengerCount;
        var challenger = await SelectUserItemsAsync(
            challengerUserId, challengerCount, new HashSet<int>(), ct);
        var used = challenger.Select(vocabulary => vocabulary.Id).ToHashSet();
        var opponent = await SelectUserItemsAsync(opponentUserId, opponentCount, used, ct);
        var selected = challenger.Concat(opponent).DistinctBy(vocabulary => vocabulary.Id).ToList();

        await FillAsync(selected, requiredCount, _ => true, ct);
        var result = BuildValidated(selected, requiredCount, _ => "PVP_USER_POOL", null);
        BattleQuestionSetPolicy.EnsureValid(result, requiredCount);
        return result;
    }

    private async Task<List<Vocabulary>> SelectUserItemsAsync(
        int userId,
        int count,
        IReadOnlySet<int> excludedIds,
        CancellationToken ct) =>
        await db.UserVocabularyProgresses
            .AsNoTracking()
            .Where(progress => progress.UserId == userId &&
                EligibleMemoryStates.Contains(progress.MemoryState) &&
                progress.Vocabulary!.PublicationStatus == VocabularyPublicationStatus.Published &&
                !excludedIds.Contains(progress.VocabularyId))
            .Select(progress => progress.Vocabulary!)
            .OrderBy(vocabulary => vocabulary.Id)
            .Take(count)
            .ToListAsync(ct);

    private async Task FillAsync(
        List<Vocabulary> selected,
        int requiredCount,
        System.Linq.Expressions.Expression<Func<Vocabulary, bool>> scope,
        CancellationToken ct)
    {
        if (selected.Count >= requiredCount) return;
        var selectedIds = selected.Select(vocabulary => vocabulary.Id).ToArray();
        var fill = await db.Vocabularies
            .AsNoTracking()
            .Where(vocabulary => vocabulary.PublicationStatus == VocabularyPublicationStatus.Published &&
                !selectedIds.Contains(vocabulary.Id))
            .Where(scope)
            .OrderBy(vocabulary => vocabulary.Id)
            .Take(requiredCount - selected.Count)
            .ToListAsync(ct);
        selected.AddRange(fill);
    }

    private static BattleQuestionSetDto BuildValidated(
        IReadOnlyList<Vocabulary> vocabularies,
        int requiredCount,
        Func<Vocabulary, string> selectionSource,
        PveQuestionScopeDto? pveScope)
    {
        var items = vocabularies.Select(vocabulary => new BattleQuestionItemDto
        {
            VocabularyId = vocabulary.Id,
            Word = vocabulary.Word?.Trim() ?? string.Empty,
            CorrectAnswer = vocabulary.Meaning?.Trim() ?? string.Empty,
            Pronunciation = vocabulary.Pronunciation,
            DifficultyCode = vocabulary.CEFRLevel?.ToString() ?? string.Empty,
            QuestionType = BattleQuestionSetPolicy.MultipleChoice,
            ContentRevision = ContentRevision(vocabulary),
            IsPublished = vocabulary.PublicationStatus == VocabularyPublicationStatus.Published,
            SelectionSource = selectionSource(vocabulary)
        }).ToList();
        var contentVersion = Digest(JsonSerializer.Serialize(items.Select(item => new
        {
            item.VocabularyId,
            item.ContentRevision,
            item.DifficultyCode,
            item.QuestionType,
            item.SelectionSource,
            PveScopePolicy = pveScope?.PolicyVersion,
            PveScopeTheme = pveScope?.ThemeCode,
            PveScopeDifficulty = pveScope?.DifficultyCode,
            PveScopeFallback = pveScope?.FallbackPolicyCode,
            PveScopeLearnedCount = pveScope?.LearnedItemCount,
            PveScopeUnlearnedCount = pveScope?.UnlearnedItemCount
        })));
        var result = new BattleQuestionSetDto
        {
            ContractVersion = BattleQuestionSetPolicy.ContractVersion,
            ContentVersion = contentVersion,
            GradingPolicyVersion = BattleQuestionSetPolicy.GradingPolicyVersion,
            PveScope = pveScope,
            Items = items
        };
        return result;
    }

    private static string ContentRevision(Vocabulary vocabulary) => Digest(JsonSerializer.Serialize(new
    {
        vocabulary.Id,
        vocabulary.Word,
        vocabulary.Meaning,
        vocabulary.Pronunciation,
        Difficulty = vocabulary.CEFRLevel?.ToString(),
        Publication = vocabulary.PublicationStatus.ToString()
    }));

    private static string Digest(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}

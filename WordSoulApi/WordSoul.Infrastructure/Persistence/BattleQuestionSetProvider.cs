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
        CEFRLevel difficulty,
        int requiredCount,
        CancellationToken ct = default)
    {
        var selected = await db.UserVocabularyProgresses
            .AsNoTracking()
            .Where(progress => progress.UserId == userId &&
                EligibleMemoryStates.Contains(progress.MemoryState) &&
                progress.Vocabulary!.PublicationStatus == VocabularyPublicationStatus.Published &&
                progress.Vocabulary.CEFRLevel == difficulty)
            .Select(progress => progress.Vocabulary!)
            .OrderBy(vocabulary => vocabulary.Id)
            .Take(requiredCount)
            .ToListAsync(ct);

        await FillAsync(selected, requiredCount,
            vocabulary => vocabulary.CEFRLevel == difficulty, ct);
        return BuildValidated(selected, requiredCount);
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
        return BuildValidated(selected, requiredCount);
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
        int requiredCount)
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
            IsPublished = vocabulary.PublicationStatus == VocabularyPublicationStatus.Published
        }).ToList();
        var contentVersion = Digest(JsonSerializer.Serialize(items.Select(item => new
        {
            item.VocabularyId,
            item.ContentRevision,
            item.DifficultyCode,
            item.QuestionType
        })));
        var result = new BattleQuestionSetDto
        {
            ContractVersion = BattleQuestionSetPolicy.ContractVersion,
            ContentVersion = contentVersion,
            GradingPolicyVersion = BattleQuestionSetPolicy.GradingPolicyVersion,
            Items = items
        };
        BattleQuestionSetPolicy.EnsureValid(result, requiredCount);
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

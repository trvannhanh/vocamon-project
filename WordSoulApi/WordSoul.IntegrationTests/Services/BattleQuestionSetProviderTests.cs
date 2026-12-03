using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.IntegrationTests.Services;

[Trait("Suite", "M08CrossFunctional")]
public sealed class BattleQuestionSetProviderTests : IntegrationTestBase
{
    [Fact]
    public async Task CreatePveSet_UsesOnlyPublishedVersionedContentWithoutMutation()
    {
        var published = Enumerable.Range(1, 3).Select(index => Vocabulary(
            $"word-{index}", $"meaning-{index}", VocabularyPublicationStatus.Published)).ToList();
        var recalled = Vocabulary("recalled", "must-not-appear", VocabularyPublicationStatus.Recalled);
        AddSet(VocabularySetTheme.DailyLife, true, true, [.. published, recalled]);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var result = await new BattleQuestionSetProvider(_context)
            .CreatePveSetAsync(123, VocabularySetTheme.DailyLife, CEFRLevel.A1, 3);

        result.ContractVersion.Should().Be(BattleQuestionSetPolicy.ContractVersion);
        result.GradingPolicyVersion.Should().Be(BattleQuestionSetPolicy.GradingPolicyVersion);
        result.ContentVersion.Should().HaveLength(64);
        result.Items.Should().HaveCount(3).And.OnlyContain(item => item.IsPublished);
        result.Items.Should().NotContain(item => item.CorrectAnswer == "must-not-appear");
        result.Items.Should().OnlyContain(item => item.ContentRevision.Length == 64 && item.DifficultyCode == "A1");
        result.PveScope.Should().NotBeNull();
        result.PveScope!.PolicyVersion.Should().Be(PveQuestionScopePolicy.Version);
        result.PveScope.ThemeCode.Should().Be(nameof(VocabularySetTheme.DailyLife));
        result.PveScope.UnlearnedItemCount.Should().Be(3);
        _context.ChangeTracker.Entries().Should().OnlyContain(entry => entry.State == EntityState.Unchanged);
    }

    [Fact]
    public async Task CreatePveSet_PrioritizesLearnedThenFallsBackOnlyWithinRoomScope()
    {
        var user = await _dataBuilder.CreateUserAsync("pve-scope-user");
        var learned = Vocabulary("learned", "known", VocabularyPublicationStatus.Published);
        var sameScopeFallback = Vocabulary("fallback", "new", VocabularyPublicationStatus.Published);
        var wrongTheme = Vocabulary("technology", "wrong-theme", VocabularyPublicationStatus.Published);
        var inactive = Vocabulary("inactive", "retired-set", VocabularyPublicationStatus.Published);
        var privateWord = Vocabulary("private", "private-set", VocabularyPublicationStatus.Published);
        AddSet(VocabularySetTheme.DailyLife, true, true, learned, sameScopeFallback);
        AddSet(VocabularySetTheme.Technology, true, true, wrongTheme);
        AddSet(VocabularySetTheme.DailyLife, false, true, inactive);
        AddSet(VocabularySetTheme.DailyLife, true, false, privateWord);
        await _context.SaveChangesAsync();
        _context.UserVocabularyProgresses.Add(new UserVocabularyProgress
        {
            UserId = user.Id,
            VocabularyId = learned.Id,
            MemoryState = "Review",
            NextReviewTime = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();

        var result = await new BattleQuestionSetProvider(_context)
            .CreatePveSetAsync(user.Id, VocabularySetTheme.DailyLife, CEFRLevel.A1, 2);

        result.Items.Select(item => item.Word).Should().Equal("learned", "fallback");
        result.Items.Select(item => item.SelectionSource).Should().Equal(
            PveQuestionScopePolicy.Learned,
            PveQuestionScopePolicy.UnlearnedFallback);
        result.PveScope!.LearnedItemCount.Should().Be(1);
        result.PveScope.UnlearnedItemCount.Should().Be(1);
        result.PveScope.FallbackPolicyCode.Should().Be(PveQuestionScopePolicy.FallbackPolicy);
    }

    [Fact]
    public async Task CreatePveSet_IncludesHigherCefrLearnedWordsWithinSameThemeBeforeUnlearnedFallback()
    {
        var user = await _dataBuilder.CreateUserAsync("pve-theme-learned-user");
        var learnedA1 = Vocabulary("lantern", "đèn lồng", VocabularyPublicationStatus.Published, CEFRLevel.A1);
        var learnedA2 = Vocabulary("schedule", "lịch trình", VocabularyPublicationStatus.Published, CEFRLevel.A2);
        var unlearnedA1 = Vocabulary("blanket", "chăn", VocabularyPublicationStatus.Published, CEFRLevel.A1);
        AddSet(VocabularySetTheme.DailyLife, true, true, learnedA1, learnedA2, unlearnedA1);
        await _context.SaveChangesAsync();

        _context.UserVocabularyProgresses.AddRange(
            new UserVocabularyProgress
            {
                UserId = user.Id,
                VocabularyId = learnedA1.Id,
                MemoryState = "Learning",
                NextReviewTime = DateTime.UtcNow
            },
            new UserVocabularyProgress
            {
                UserId = user.Id,
                VocabularyId = learnedA2.Id,
                MemoryState = "Review",
                NextReviewTime = DateTime.UtcNow
            });
        await _context.SaveChangesAsync();

        var result = await new BattleQuestionSetProvider(_context)
            .CreatePveSetAsync(user.Id, VocabularySetTheme.DailyLife, CEFRLevel.A1, 2);

        result.Items.Select(item => item.Word).Should().Equal("lantern", "schedule");
        result.PveScope!.LearnedItemCount.Should().Be(2);
        result.PveScope.UnlearnedItemCount.Should().Be(0);
    }

    [Fact]
    public async Task CreatePveSet_InsufficientEligibleContent_FailsBeforeMatchCanStart()
    {
        AddSet(VocabularySetTheme.DailyLife, true, true,
            Vocabulary("only", "one", VocabularyPublicationStatus.Published));
        await _context.SaveChangesAsync();

        var action = () => new BattleQuestionSetProvider(_context)
            .CreatePveSetAsync(123, VocabularySetTheme.DailyLife, CEFRLevel.A1, 2);

        var error = await action.Should().ThrowAsync<BattleQuestionSetInvalidException>();
        error.Which.IssueCodes.Should().Contain("PVE_SCOPE_INSUFFICIENT_CONTENT");
    }

    private void AddSet(
        VocabularySetTheme theme,
        bool active,
        bool isPublic,
        params Vocabulary[] vocabularies)
    {
        var set = new VocabularySet
        {
            Title = $"{theme}-{Guid.NewGuid():N}",
            Theme = theme,
            DifficultyLevel = VocabularyDifficultyLevel.Easy,
            IsActive = active,
            IsPublic = isPublic
        };
        set.SetVocabularies = vocabularies.Select((vocabulary, index) => new SetVocabulary
        {
            VocabularySet = set,
            Vocabulary = vocabulary,
            Order = index
        }).ToList();
        _context.VocabularySets.Add(set);
    }

    private static Vocabulary Vocabulary(
        string word,
        string meaning,
        VocabularyPublicationStatus status,
        CEFRLevel cefrLevel = CEFRLevel.A1) => new()
        {
            Word = word,
            Meaning = meaning,
            Pronunciation = $"/{word}/",
            CEFRLevel = cefrLevel,
            PartOfSpeech = PartOfSpeech.Noun,
            PublicationStatus = status
        };
}

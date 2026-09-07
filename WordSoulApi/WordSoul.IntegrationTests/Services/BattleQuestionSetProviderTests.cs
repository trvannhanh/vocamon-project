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
        _context.AddRange(published.Append(recalled));
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var result = await new BattleQuestionSetProvider(_context)
            .CreatePveSetAsync(123, CEFRLevel.A1, 3);

        result.ContractVersion.Should().Be(BattleQuestionSetPolicy.ContractVersion);
        result.GradingPolicyVersion.Should().Be(BattleQuestionSetPolicy.GradingPolicyVersion);
        result.ContentVersion.Should().HaveLength(64);
        result.Items.Should().HaveCount(3).And.OnlyContain(item => item.IsPublished);
        result.Items.Should().NotContain(item => item.CorrectAnswer == "must-not-appear");
        result.Items.Should().OnlyContain(item => item.ContentRevision.Length == 64 && item.DifficultyCode == "A1");
        _context.ChangeTracker.Entries().Should().OnlyContain(entry => entry.State == EntityState.Unchanged);
    }

    [Fact]
    public async Task CreatePveSet_InsufficientEligibleContent_FailsBeforeMatchCanStart()
    {
        _context.Vocabularies.Add(Vocabulary(
            "only", "one", VocabularyPublicationStatus.Published));
        await _context.SaveChangesAsync();

        var action = () => new BattleQuestionSetProvider(_context)
            .CreatePveSetAsync(123, CEFRLevel.A1, 2);

        var error = await action.Should().ThrowAsync<BattleQuestionSetInvalidException>();
        error.Which.IssueCodes.Should().Contain("QUESTION_SET_COUNT_MISMATCH");
    }

    private static Vocabulary Vocabulary(
        string word,
        string meaning,
        VocabularyPublicationStatus status) => new()
        {
            Word = word,
            Meaning = meaning,
            Pronunciation = $"/{word}/",
            CEFRLevel = CEFRLevel.A1,
            PartOfSpeech = PartOfSpeech.Noun,
            PublicationStatus = status
        };
}

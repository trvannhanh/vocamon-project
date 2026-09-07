using FluentAssertions;
using Microsoft.AspNetCore.Http;
using WordSoul.Api.Errors;
using WordSoul.Application.DTOs.Battle;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;

namespace WordSoul.Tests.Policies;

[Trait("Suite", "M08CrossFunctional")]
public sealed class BattleQuestionSetPolicyTests
{
    [Fact]
    public void EnsureValid_CompleteVersionedSet_IsAccepted()
    {
        var set = ValidSet(3);

        var action = () => BattleQuestionSetPolicy.EnsureValid(set, 3);

        action.Should().NotThrow();
    }

    [Fact]
    public void EnsureValid_MissingCountAnswerDifficultyOrVersion_ReportsAllIssues()
    {
        var set = new BattleQuestionSetDto
        {
            ContractVersion = BattleQuestionSetPolicy.ContractVersion,
            GradingPolicyVersion = BattleQuestionSetPolicy.GradingPolicyVersion,
            Items = [new BattleQuestionItemDto
            {
                VocabularyId = 1,
                Word = "word",
                CorrectAnswer = " ",
                QuestionType = BattleQuestionSetPolicy.MultipleChoice,
                IsPublished = true
            }]
        };

        Action action = () => BattleQuestionSetPolicy.EnsureValid(set, 2);
        var error = action.Should()
            .Throw<BattleQuestionSetInvalidException>().Which;

        error.IssueCodes.Should().Contain([
            "QUESTION_SET_VERSION_MISSING",
            "QUESTION_SET_COUNT_MISMATCH",
            "QUESTION_ITEM_ANSWER_MISSING",
            "QUESTION_ITEM_DIFFICULTY_MISSING",
            "QUESTION_ITEM_VERSION_MISSING"
        ]);
    }

    [Fact]
    public void EnsureValid_RecalledDuplicateOrUnsupportedQuestion_FailsClosed()
    {
        var first = Item(1, "same");
        var set = new BattleQuestionSetDto
        {
            ContractVersion = BattleQuestionSetPolicy.ContractVersion,
            ContentVersion = "content-v1",
            GradingPolicyVersion = BattleQuestionSetPolicy.GradingPolicyVersion,
            Items = [first, new BattleQuestionItemDto
            {
                VocabularyId = 1,
                Word = "word-1",
                CorrectAnswer = "same",
                DifficultyCode = "A1",
                QuestionType = "PRONUNCIATION",
                ContentRevision = "revision-1",
                IsPublished = false
            }]
        };

        Action action = () => BattleQuestionSetPolicy.EnsureValid(set, 2);
        var error = action.Should()
            .Throw<BattleQuestionSetInvalidException>().Which;

        error.IssueCodes.Should().Contain([
            "QUESTION_SET_DUPLICATE_ITEM",
            "QUESTION_ITEM_NOT_ELIGIBLE",
            "QUESTION_TYPE_NOT_ALLOWED",
            "QUESTION_SET_AMBIGUOUS_ANSWERS"
        ]);
    }

    [Fact]
    public void InvalidQuestionSet_HasStableHttp422Contract()
    {
        var descriptor = ApiErrorCatalog.ForApplicationCode(ErrorCodes.BattleQuestionSetInvalid);

        descriptor.Code.Should().Be("BATTLE_QUESTION_SET_INVALID");
        descriptor.Status.Should().Be(StatusCodes.Status422UnprocessableEntity);
    }

    [Fact]
    public void PublicQuestion_DoesNotExposeCorrectAnswerOrMeaning()
    {
        var properties = typeof(RoundQuestionDto).GetProperties()
            .Select(property => property.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        properties.Should().NotContain(["CorrectAnswer", "Meaning"]);
    }

    [Fact]
    public void BattleSession_QuestionContract_CanOnlyBePinnedOnce()
    {
        var session = new BattleSession();
        session.PinQuestionSetContract(
            BattleQuestionSetPolicy.ContractVersion,
            "content-v1",
            BattleQuestionSetPolicy.GradingPolicyVersion);

        var action = () => session.PinQuestionSetContract(
            BattleQuestionSetPolicy.ContractVersion,
            "content-v2",
            BattleQuestionSetPolicy.GradingPolicyVersion);

        action.Should().Throw<InvalidOperationException>();
        session.QuestionSetContentVersion.Should().Be("content-v1");
    }

    [Fact]
    public void PveScope_ValidLearnedAndFallbackEvidence_IsAccepted()
    {
        var set = PveSet(2, 1, 1);

        var action = () => PveQuestionScopePolicy.EnsureValid(set, 2);

        action.Should().NotThrow();
    }

    [Fact]
    public void PveScope_MissingItemsOrMismatchedEvidence_FailsClosed()
    {
        var set = PveSet(1, 1, 1);

        var error = ((Action)(() => PveQuestionScopePolicy.EnsureValid(set, 2)))
            .Should().Throw<BattleQuestionSetInvalidException>().Which;

        error.IssueCodes.Should().Contain([
            "PVE_SCOPE_INSUFFICIENT_CONTENT",
            "PVE_SCOPE_EVIDENCE_MISMATCH"
        ]);
    }

    private static BattleQuestionSetDto PveSet(int itemCount, int learnedCount, int fallbackCount) => new()
    {
        ContractVersion = BattleQuestionSetPolicy.ContractVersion,
        ContentVersion = "content-v1",
        GradingPolicyVersion = BattleQuestionSetPolicy.GradingPolicyVersion,
        PveScope = new PveQuestionScopeDto
        {
            PolicyVersion = PveQuestionScopePolicy.Version,
            ThemeCode = "DailyLife",
            DifficultyCode = "A1",
            FallbackPolicyCode = PveQuestionScopePolicy.FallbackPolicy,
            LearnedItemCount = learnedCount,
            UnlearnedItemCount = fallbackCount
        },
        Items = Enumerable.Range(1, itemCount).Select(index => new BattleQuestionItemDto
        {
            VocabularyId = index,
            Word = $"word-{index}",
            CorrectAnswer = $"answer-{index}",
            DifficultyCode = "A1",
            QuestionType = BattleQuestionSetPolicy.MultipleChoice,
            ContentRevision = $"revision-{index}",
            IsPublished = true,
            SelectionSource = index <= learnedCount
                ? PveQuestionScopePolicy.Learned
                : PveQuestionScopePolicy.UnlearnedFallback
        }).ToList()
    };

    private static BattleQuestionSetDto ValidSet(int count) => new()
    {
        ContractVersion = BattleQuestionSetPolicy.ContractVersion,
        ContentVersion = "content-v1",
        GradingPolicyVersion = BattleQuestionSetPolicy.GradingPolicyVersion,
        Items = Enumerable.Range(1, count).Select(index => Item(index, $"answer-{index}")).ToList()
    };

    private static BattleQuestionItemDto Item(int id, string answer) => new()
    {
        VocabularyId = id,
        Word = $"word-{id}",
        CorrectAnswer = answer,
        DifficultyCode = "A1",
        QuestionType = BattleQuestionSetPolicy.MultipleChoice,
        ContentRevision = $"revision-{id}",
        IsPublished = true
    };
}

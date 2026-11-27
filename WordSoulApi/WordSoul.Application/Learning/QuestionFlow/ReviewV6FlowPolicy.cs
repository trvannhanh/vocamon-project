using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Learning.QuestionFlow;

/// <summary>
/// Dynamic multimodal Review question flow (LRN-115, FlowVersion = 6).
/// Stage 0 uses the pinned modality chosen at session creation (FillInContext, ListenAndType, or SpeakWord);
/// Stage 1 shows Feedback Flashcard; Stage 2 reinforces with a complementary CorrectiveRecall modality.
/// </summary>
public sealed class ReviewV6FlowPolicy : IQuestionFlowPolicy
{
    public int Version => QuestionFlowVersions.ReviewV6;
    public int TotalStages => 3;

    public FlowStep GetStep(int stageIndex) =>
        GetStep(stageIndex, sessionVocabulary: null);

    public FlowStep GetStep(int stageIndex, SessionVocabulary? sessionVocabulary)
    {
        ValidateStageIndex(stageIndex);

        var (initialType, initialVariant) = ResolveInitialStageModality(sessionVocabulary);

        return stageIndex switch
        {
            0 => new FlowStep(
                initialType,
                QuestionPhase.InitialRecall,
                RevealsAnswer: false,
                CountsAsRecall: true,
                IsRemediation: false,
                Variant: initialVariant),
            1 => new FlowStep(
                QuestionType.Flashcard,
                QuestionPhase.Feedback,
                RevealsAnswer: true,
                CountsAsRecall: false,
                IsRemediation: true,
                Variant: QuestionVariant.StandardFlashcard),
            2 => ResolveCorrectiveRecallStep(initialType),
            _ => throw new InvalidOperationException(
                $"Stage index {stageIndex} is outside review v6 question flow.")
        };
    }

    public FlowTransition Evaluate(int stageIndex, bool isCorrect)
    {
        ValidateStageIndex(stageIndex);

        return stageIndex switch
        {
            0 when isCorrect => new FlowTransition(null, IsCompleted: true),
            0 => new FlowTransition(1, IsCompleted: false),
            1 => new FlowTransition(2, IsCompleted: false),
            2 when isCorrect => new FlowTransition(null, IsCompleted: true),
            2 => new FlowTransition(1, IsCompleted: false),
            _ => throw new InvalidOperationException(
                $"Stage index {stageIndex} is outside review v6 question flow.")
        };
    }

    private static (QuestionType QuestionType, QuestionVariant Variant) ResolveInitialStageModality(
        SessionVocabulary? sessionVocabulary)
    {
        if (sessionVocabulary?.InitialQuestionType is { } pinnedType)
        {
            var pinnedVariant = sessionVocabulary.InitialVariant ?? pinnedType switch
            {
                QuestionType.Speaking => QuestionVariant.SpeakWord,
                QuestionType.Listening => QuestionVariant.ListenAndType,
                QuestionType.MultipleChoice => QuestionVariant.WordFromMeaning,
                _ => QuestionVariant.FillInContext
            };
            return (pinnedType, pinnedVariant);
        }

        return (QuestionType.FillInBlank, QuestionVariant.FillInContext);
    }

    private static FlowStep ResolveCorrectiveRecallStep(QuestionType initialType)
    {
        // Never repeat Listening -> Feedback -> Listening; reinforce failed Listening with FillInContext.
        if (initialType == QuestionType.Listening)
        {
            return new FlowStep(
                QuestionType.FillInBlank,
                QuestionPhase.CorrectiveRecall,
                RevealsAnswer: false,
                CountsAsRecall: true,
                IsRemediation: true,
                Variant: QuestionVariant.FillInContext);
        }

        return new FlowStep(
            QuestionType.Listening,
            QuestionPhase.CorrectiveRecall,
            RevealsAnswer: false,
            CountsAsRecall: true,
            IsRemediation: true,
            Variant: QuestionVariant.ListenAndType);
    }

    private void ValidateStageIndex(int stageIndex)
    {
        if (stageIndex < 0 || stageIndex >= TotalStages)
        {
            throw new InvalidOperationException(
                $"Stage index {stageIndex} is outside review v6 question flow (0-{TotalStages - 1}).");
        }
    }
}

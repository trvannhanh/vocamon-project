using WordSoul.Domain.Enums;

namespace WordSoul.Application.Learning.QuestionFlow;

/// <summary>
/// Learning flow v5:
/// 1. Tightens Stage 0 PreTest so fast correct MCQ advances to ProductiveRecall (Listening -> Speaking)
///    and slow/hinted correct advances to FillInContext rather than completing directly from recognition.
/// 2. Reorders scaffolding after Flashcard so MeaningFromWord (Recognition) precedes FillInContext (GuidedRecall).
/// </summary>
public sealed class AdaptiveLearningV5FlowPolicy : IAdaptiveFlowPolicy
{
    public const double PreTestFastResponseThresholdSeconds =
        AdaptiveLearningFlowPolicy.PreTestFastResponseThresholdSeconds;

    private static readonly IReadOnlyList<FlowStep> Steps =
    [
        new(QuestionType.MultipleChoice, QuestionPhase.PreTest, false, true, false, QuestionVariant.WordFromMeaning),     // Stage 0: PreTest
        new(QuestionType.Flashcard, QuestionPhase.Study, true, false, false, QuestionVariant.StandardFlashcard),            // Stage 1: Study
        new(QuestionType.MultipleChoice, QuestionPhase.Recognition, false, true, false, QuestionVariant.MeaningFromWord),  // Stage 2: Recognition
        new(QuestionType.FillInBlank, QuestionPhase.GuidedRecall, false, true, false, QuestionVariant.FillInContext),      // Stage 3: GuidedRecall
        new(QuestionType.Listening, QuestionPhase.ProductiveRecall, false, true, false, QuestionVariant.ListenAndType),    // Stage 4: ProductiveRecall (Listening)
        new(QuestionType.Speaking, QuestionPhase.ProductiveRecall, false, true, false, QuestionVariant.SpeakWord)          // Stage 5: ProductiveRecall (Speaking)
    ];

    public int Version => QuestionFlowVersions.AdaptiveV5;
    public int TotalStages => Steps.Count;

    public FlowStep GetStep(int stageIndex)
    {
        ValidateStageIndex(stageIndex);
        return Steps[stageIndex];
    }

    public FlowTransition Evaluate(int stageIndex, bool isCorrect)
    {
        var verdict = isCorrect
            ? new AnswerVerdict(AnswerOutcome.Correct, true, null, null)
            : new AnswerVerdict(AnswerOutcome.Forgotten, false, null, null);

        return EvaluateAdaptive(stageIndex, verdict, responseTimeSeconds: 10.0, hintCount: 0);
    }

    public FlowTransition EvaluateAdaptive(
        int stageIndex,
        AnswerVerdict verdict,
        double responseTimeSeconds,
        int hintCount)
    {
        ValidateStageIndex(stageIndex);

        var isCorrect = verdict.AcademicCorrect;

        return stageIndex switch
        {
            0 => isCorrect
                ? responseTimeSeconds <= PreTestFastResponseThresholdSeconds && hintCount == 0
                    ? new FlowTransition(4, IsCompleted: false)
                    : new FlowTransition(3, IsCompleted: false)
                : new FlowTransition(1, IsCompleted: false),
            1 => new FlowTransition(2, IsCompleted: false),
            2 => isCorrect
                ? new FlowTransition(3, IsCompleted: false)
                : new FlowTransition(1, IsCompleted: false),
            3 => isCorrect
                ? new FlowTransition(4, IsCompleted: false)
                : new FlowTransition(2, IsCompleted: false),
            4 => isCorrect
                ? new FlowTransition(5, IsCompleted: false)
                : new FlowTransition(3, IsCompleted: false),
            5 => isCorrect
                ? new FlowTransition(null, IsCompleted: true)
                : new FlowTransition(4, IsCompleted: false),
            _ => throw new InvalidOperationException($"Unhandled stage index {stageIndex}.")
        };
    }

    private void ValidateStageIndex(int stageIndex)
    {
        if (stageIndex < 0 || stageIndex >= TotalStages)
        {
            throw new InvalidOperationException(
                $"Stage index {stageIndex} is outside adaptive v5 question flow (0-{TotalStages - 1}).");
        }
    }
}

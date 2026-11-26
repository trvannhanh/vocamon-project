using WordSoul.Domain.Enums;

namespace WordSoul.Application.Learning.QuestionFlow;

public sealed class AdaptiveLearningFlowPolicy : IAdaptiveFlowPolicy
{
    public const double PreTestFastResponseThresholdSeconds = 5.0;
    public const double GuidedRecallFastResponseThresholdSeconds = 8.0;

    internal static readonly IReadOnlyList<FlowStep> BaseSteps =
    [
        new(QuestionType.MultipleChoice, QuestionPhase.PreTest, false, true, false, QuestionVariant.WordFromMeaning),       // Stage 0: PreTest
        new(QuestionType.Flashcard, QuestionPhase.Study, true, false, false, QuestionVariant.StandardFlashcard),              // Stage 1: Study
        new(QuestionType.FillInBlank, QuestionPhase.GuidedRecall, false, true, false, QuestionVariant.FillInContext),        // Stage 2: GuidedRecall
        new(QuestionType.MultipleChoice, QuestionPhase.Recognition, false, true, false, QuestionVariant.MeaningFromWord),    // Stage 3: Recognition (Đảo chiều)
        new(QuestionType.Listening, QuestionPhase.ProductiveRecall, false, true, false, QuestionVariant.ListenAndType)       // Stage 4: ProductiveRecall
    ];

    public int Version => QuestionFlowVersions.Adaptive;
    public int TotalStages => BaseSteps.Count;

    public FlowStep GetStep(int stageIndex)
    {
        ValidateStageIndex(stageIndex);
        return BaseSteps[stageIndex];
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
        return EvaluateCore(
            stageIndex,
            verdict,
            responseTimeSeconds,
            hintCount,
            hasSpeakingStage: false);
    }

    internal static FlowTransition EvaluateCore(
        int stageIndex,
        AnswerVerdict verdict,
        double responseTimeSeconds,
        int hintCount,
        bool hasSpeakingStage)
    {
        var isCorrect = verdict.AcademicCorrect;

        switch (stageIndex)
        {
            case 0: // PreTest (MCQ)
                if (isCorrect)
                {
                    // Fast correct without hints skips the whole session for this word
                    if (responseTimeSeconds <= PreTestFastResponseThresholdSeconds && hintCount == 0)
                    {
                        return new FlowTransition(null, IsCompleted: true);
                    }

                    // Correct but slow or hinted jumps straight to ProductiveRecall (Stage 4)
                    return new FlowTransition(4, IsCompleted: false);
                }

                // Wrong -> Fallback to Study Flashcard (Stage 1)
                return new FlowTransition(1, IsCompleted: false);

            case 1: // Study (Flashcard)
                // Continue to Guided Recall (Stage 2)
                return new FlowTransition(2, IsCompleted: false);

            case 2: // GuidedRecall (FillInBlank)
                if (isCorrect)
                {
                    // Fast correct without hints skips Recognition -> jumps straight to ProductiveRecall (Stage 4)
                    if (responseTimeSeconds <= GuidedRecallFastResponseThresholdSeconds && hintCount == 0)
                    {
                        return new FlowTransition(4, IsCompleted: false);
                    }

                    // Normal correct -> Stage 3 (Recognition MCQ)
                    return new FlowTransition(3, IsCompleted: false);
                }

                // Wrong -> Fallback to Study Flashcard (Stage 1)
                return new FlowTransition(1, IsCompleted: false);

            case 3: // Recognition (MCQ)
                if (isCorrect)
                {
                    // Correct -> Stage 4 (ProductiveRecall Listening)
                    return new FlowTransition(4, IsCompleted: false);
                }

                // Wrong -> Fallback to GuidedRecall (Stage 2)
                return new FlowTransition(2, IsCompleted: false);

            case 4: // ProductiveRecall (Listening)
                if (isCorrect)
                {
                    return hasSpeakingStage
                        ? new FlowTransition(5, IsCompleted: false)
                        : new FlowTransition(null, IsCompleted: true);
                }

                // Wrong -> Fallback to Recognition (Stage 3)
                return new FlowTransition(3, IsCompleted: false);

            case 5 when hasSpeakingStage: // Speaking (ProductiveRecall)
                if (isCorrect)
                {
                    return new FlowTransition(null, IsCompleted: true);
                }

                // Wrong -> Fallback to Listening (Stage 4) to reinforce audio before speaking again
                return new FlowTransition(4, IsCompleted: false);

            default:
                throw new InvalidOperationException($"Unhandled stage index {stageIndex}.");
        }
    }

    private void ValidateStageIndex(int stageIndex)
    {
        if (stageIndex < 0 || stageIndex >= TotalStages)
        {
            throw new InvalidOperationException(
                $"Stage index {stageIndex} is outside adaptive question flow (0-{TotalStages - 1}).");
        }
    }
}

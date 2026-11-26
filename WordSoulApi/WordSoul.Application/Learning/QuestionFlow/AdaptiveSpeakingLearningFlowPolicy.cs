using WordSoul.Domain.Enums;

namespace WordSoul.Application.Learning.QuestionFlow;

public sealed class AdaptiveSpeakingLearningFlowPolicy : IAdaptiveFlowPolicy
{
    private static readonly IReadOnlyList<FlowStep> Steps =
    [
        ..AdaptiveLearningFlowPolicy.BaseSteps,
        new(QuestionType.Speaking, QuestionPhase.ProductiveRecall, false, true, false, QuestionVariant.SpeakWord) // Stage 5: Speaking
    ];

    public int Version => QuestionFlowVersions.AdaptiveWithSpeaking;
    public int TotalStages => Steps.Count;

    public FlowStep GetStep(int stageIndex)
    {
        if (stageIndex < 0 || stageIndex >= TotalStages)
        {
            throw new InvalidOperationException(
                $"Stage index {stageIndex} is outside adaptive speaking question flow (0-{TotalStages - 1}).");
        }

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
        if (stageIndex < 0 || stageIndex >= TotalStages)
        {
            throw new InvalidOperationException(
                $"Stage index {stageIndex} is outside adaptive speaking question flow (0-{TotalStages - 1}).");
        }

        return AdaptiveLearningFlowPolicy.EvaluateCore(
            stageIndex,
            verdict,
            responseTimeSeconds,
            hintCount,
            hasSpeakingStage: true);
    }
}

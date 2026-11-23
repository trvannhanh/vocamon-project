namespace WordSoul.Application.Learning.QuestionFlow;

public interface IAdaptiveFlowPolicy : IQuestionFlowPolicy
{
    FlowTransition EvaluateAdaptive(
        int stageIndex,
        AnswerVerdict verdict,
        double responseTimeSeconds,
        int hintCount);
}

using WordSoul.Domain.Entities;

namespace WordSoul.Application.Learning.QuestionFlow;

public interface IQuestionFlowPolicy
{
    int Version { get; }
    int TotalStages { get; }

    FlowStep GetStep(int stageIndex);

    FlowStep GetStep(int stageIndex, SessionVocabulary sessionVocabulary) =>
        GetStep(stageIndex);

    FlowTransition Evaluate(
        int stageIndex,
        bool isCorrect);
}

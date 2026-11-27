using WordSoul.Domain.Enums;

namespace WordSoul.Application.Learning.InitialRecall;

public interface IInitialRecallGradingPolicy
{
    InitialRecallGradeResult Evaluate(
        bool isCorrect,
        double responseTimeSeconds,
        int hintCount,
        AnswerOutcome outcome = AnswerOutcome.Forgotten);

    InitialRecallGradeResult Evaluate(
        bool isCorrect,
        double responseTimeSeconds,
        int hintCount,
        AnswerOutcome outcome,
        QuestionType questionType,
        double? pronunciationScore = null) =>
        Evaluate(isCorrect, responseTimeSeconds, hintCount, outcome);
}

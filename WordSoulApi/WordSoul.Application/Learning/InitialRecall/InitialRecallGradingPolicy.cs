using WordSoul.Domain.Enums;

namespace WordSoul.Application.Learning.InitialRecall;

public sealed class InitialRecallGradingPolicy : IInitialRecallGradingPolicy
{
    public const int Version = 3;
    public const double SpeakingMasteredScoreThreshold = 85.0;
    public const double SpeakingGoodScoreThreshold = 75.0;

    public InitialRecallGradeResult Evaluate(
        bool isCorrect,
        double responseTimeSeconds,
        int hintCount,
        AnswerOutcome outcome = AnswerOutcome.Forgotten) =>
        Evaluate(
            isCorrect,
            responseTimeSeconds,
            hintCount,
            outcome,
            QuestionType.FillInBlank,
            pronunciationScore: null);

    public InitialRecallGradeResult Evaluate(
        bool isCorrect,
        double responseTimeSeconds,
        int hintCount,
        AnswerOutcome outcome,
        QuestionType questionType,
        double? pronunciationScore = null)
    {
        if (!isCorrect)
        {
            if (outcome == AnswerOutcome.NearMiss)
            {
                return new InitialRecallGradeResult(
                    2,
                    Version,
                    ReviewGradeReason.NearMissInitialRecall);
            }

            return new InitialRecallGradeResult(
                0,
                Version,
                ReviewGradeReason.FailedInitialRecall);
        }

        if (questionType == QuestionType.Speaking && pronunciationScore.HasValue)
        {
            if (hintCount == 0 && pronunciationScore.Value >= SpeakingMasteredScoreThreshold)
            {
                return new InitialRecallGradeResult(
                    5,
                    Version,
                    ReviewGradeReason.MasteredSpeakingRecall);
            }

            if (hintCount == 0 && pronunciationScore.Value >= SpeakingGoodScoreThreshold)
            {
                return new InitialRecallGradeResult(
                    4,
                    Version,
                    ReviewGradeReason.GoodSpeakingRecall);
            }

            return new InitialRecallGradeResult(
                3,
                Version,
                ReviewGradeReason.BorderlineSpeakingRecall);
        }

        if (hintCount == 0 && responseTimeSeconds <= 5)
        {
            return new InitialRecallGradeResult(
                5,
                Version,
                ReviewGradeReason.FastUnaidedRecall);
        }

        if (hintCount == 0 && responseTimeSeconds <= 10)
        {
            return new InitialRecallGradeResult(
                4,
                Version,
                ReviewGradeReason.HesitantUnaidedRecall);
        }

        return new InitialRecallGradeResult(
            3,
            Version,
            ReviewGradeReason.DifficultOrAssistedRecall);
    }
}

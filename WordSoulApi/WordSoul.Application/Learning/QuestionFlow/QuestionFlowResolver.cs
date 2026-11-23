using WordSoul.Domain.Enums;

namespace WordSoul.Application.Learning.QuestionFlow;

public sealed class QuestionFlowResolver : IQuestionFlowResolver
{
    private readonly LegacyQuestionFlowPolicy _legacyPolicy;
    private readonly LearningQuestionFlowPolicy _learningPolicy;
    private readonly ReviewQuestionFlowPolicy _reviewPolicy;
    private readonly AdaptiveLearningFlowPolicy _adaptiveLearningPolicy;

    public QuestionFlowResolver(
        LegacyQuestionFlowPolicy legacyPolicy,
        LearningQuestionFlowPolicy learningPolicy,
        ReviewQuestionFlowPolicy reviewPolicy,
        AdaptiveLearningFlowPolicy adaptiveLearningPolicy)
    {
        _legacyPolicy = legacyPolicy;
        _learningPolicy = learningPolicy;
        _reviewPolicy = reviewPolicy;
        _adaptiveLearningPolicy = adaptiveLearningPolicy;
    }

    public IQuestionFlowPolicy Resolve(
        SessionType sessionType,
        int flowVersion)
    {
        if (flowVersion == QuestionFlowVersions.Legacy)
        {
            return _legacyPolicy;
        }

        if (flowVersion == QuestionFlowVersions.Current)
        {
            return sessionType switch
            {
                SessionType.Learning => _learningPolicy,
                SessionType.Review => _reviewPolicy,
                _ => throw new InvalidOperationException(
                    $"Session type {sessionType} does not have a question flow.")
            };
        }

        if (flowVersion == QuestionFlowVersions.Adaptive)
        {
            return sessionType switch
            {
                SessionType.Learning => _adaptiveLearningPolicy,
                SessionType.Review => _reviewPolicy,
                _ => throw new InvalidOperationException(
                    $"Session type {sessionType} does not have a question flow.")
            };
        }

        throw new InvalidOperationException(
            $"Question flow version {flowVersion} is not supported.");
    }
}

using WordSoul.Domain.Enums;

namespace WordSoul.Application.Learning.QuestionFlow;

public sealed class QuestionFlowResolver : IQuestionFlowResolver
{
    private readonly LegacyQuestionFlowPolicy _legacyPolicy;
    private readonly LearningQuestionFlowPolicy _learningPolicy;
    private readonly ReviewQuestionFlowPolicy _reviewPolicy;
    private readonly AdaptiveLearningFlowPolicy _adaptiveLearningPolicy;
    private readonly AdaptiveSpeakingLearningFlowPolicy _adaptiveSpeakingPolicy;
    private readonly AdaptiveLearningV5FlowPolicy _adaptiveV5Policy;
    private readonly ReviewV6FlowPolicy _reviewV6Policy;

    public QuestionFlowResolver(
        LegacyQuestionFlowPolicy legacyPolicy,
        LearningQuestionFlowPolicy learningPolicy,
        ReviewQuestionFlowPolicy reviewPolicy,
        AdaptiveLearningFlowPolicy adaptiveLearningPolicy,
        AdaptiveSpeakingLearningFlowPolicy? adaptiveSpeakingPolicy = null,
        AdaptiveLearningV5FlowPolicy? adaptiveV5Policy = null,
        ReviewV6FlowPolicy? reviewV6Policy = null)
    {
        _legacyPolicy = legacyPolicy;
        _learningPolicy = learningPolicy;
        _reviewPolicy = reviewPolicy;
        _adaptiveLearningPolicy = adaptiveLearningPolicy;
        _adaptiveSpeakingPolicy = adaptiveSpeakingPolicy ?? new AdaptiveSpeakingLearningFlowPolicy();
        _adaptiveV5Policy = adaptiveV5Policy ?? new AdaptiveLearningV5FlowPolicy();
        _reviewV6Policy = reviewV6Policy ?? new ReviewV6FlowPolicy();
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

        if (flowVersion == QuestionFlowVersions.AdaptiveWithSpeaking)
        {
            return sessionType switch
            {
                SessionType.Learning => _adaptiveSpeakingPolicy,
                SessionType.Review => _reviewPolicy,
                _ => throw new InvalidOperationException(
                    $"Session type {sessionType} does not have a question flow.")
            };
        }

        if (flowVersion == QuestionFlowVersions.AdaptiveV5)
        {
            return sessionType switch
            {
                SessionType.Learning => _adaptiveV5Policy,
                SessionType.Review => _reviewPolicy,
                _ => throw new InvalidOperationException(
                    $"Session type {sessionType} does not have a question flow.")
            };
        }

        if (flowVersion == QuestionFlowVersions.ReviewV6)
        {
            return sessionType switch
            {
                SessionType.Learning => _adaptiveV5Policy,
                SessionType.Review => _reviewV6Policy,
                _ => throw new InvalidOperationException(
                    $"Session type {sessionType} does not have a question flow.")
            };
        }

        throw new InvalidOperationException(
            $"Question flow version {flowVersion} is not supported.");
    }
}

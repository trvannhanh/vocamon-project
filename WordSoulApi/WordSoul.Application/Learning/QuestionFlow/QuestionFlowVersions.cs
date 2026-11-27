namespace WordSoul.Application.Learning.QuestionFlow;

public static class QuestionFlowVersions
{
    public const int Legacy = 1;
    public const int Current = 2;
    public const int Adaptive = 3;
    public const int AdaptiveWithSpeaking = 4;
    public const int AdaptiveV5 = 5;
    public const int ReviewV6 = 6;

    public static bool IsVersioned(int flowVersion) =>
        flowVersion is Current or Adaptive or AdaptiveWithSpeaking or AdaptiveV5 or ReviewV6;
}

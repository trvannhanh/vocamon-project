namespace WordSoul.Application.Exceptions;

public sealed class AiPreviewBatchSizeExceededException(int submittedCount, int maximumCount)
    : WordSoulException($"Max allowed words per batch is {maximumCount}.")
{
    public override string Code => ErrorCodes.AiPreviewBatchSizeExceeded;
    public int SubmittedCount { get; } = submittedCount;
    public int MaximumCount { get; } = maximumCount;
}

using WordSoul.Application.DTOs.Vocabulary;

namespace WordSoul.Application.Exceptions;

public sealed class AiContentConcurrencyConflictException(AiContentConcurrencyConflictDto conflict)
    : Exception("AI_CONTENT_VERSION_CONFLICT")
{
    public AiContentConcurrencyConflictDto Conflict { get; } = conflict;
}

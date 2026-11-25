using WordSoul.Application.DTOs.QuizQuestion;

namespace WordSoul.Application.DTOs.LearningSession;

public sealed class UpdateListeningModeRequestDto
{
    public bool IsMuted { get; set; }
}

public sealed class ListeningModeResponseDto
{
    public bool IsListeningMuted { get; set; }
    public DateTime? ListeningMutedUntilUtc { get; set; }
    public List<QuizQuestionDto> Questions { get; set; } = [];
}

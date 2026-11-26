using WordSoul.Application.DTOs.QuizQuestion;

namespace WordSoul.Application.DTOs.LearningSession;

public sealed class UpdateSpeakingModeRequestDto
{
    public bool IsMuted { get; set; }
}

public sealed class SpeakingModeResponseDto
{
    public bool IsSpeakingMuted { get; set; }
    public DateTime? SpeakingMutedUntilUtc { get; set; }
    public List<QuizQuestionDto> Questions { get; set; } = [];
}

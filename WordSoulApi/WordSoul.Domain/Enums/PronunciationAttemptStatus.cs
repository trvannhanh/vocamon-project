namespace WordSoul.Domain.Enums;

public enum PronunciationAttemptStatus
{
    Processing = 0,
    Completed = 1,
    TechnicalFailure = 2,
    SubstandardAudio = 3
}

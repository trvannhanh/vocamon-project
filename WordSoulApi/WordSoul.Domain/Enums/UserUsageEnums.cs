namespace WordSoul.Domain.Enums;

public enum UserUsageCapability
{
    AiLanguageCoach = 1,
    AiVocabulary = 2,
    Pronunciation = 3,
    Tts = 4,
    AiImage = 5,
    AiMusic = 6
}

public enum UserUsageEntryStatus
{
    Reserved = 1,
    Succeeded = 2,
    Released = 3,
    Blocked = 4
}

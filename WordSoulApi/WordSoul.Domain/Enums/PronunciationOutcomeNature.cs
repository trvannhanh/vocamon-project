namespace WordSoul.Domain.Enums;

/// <summary>
/// Academic pronunciation outcomes are distinct from unusable audio and infrastructure faults.
/// </summary>
public enum PronunciationOutcomeNature
{
    ScoredPronunciation = 0,
    Mispronunciation = 1,
    SubstandardAudio = 2,
    TechnicalFault = 3
}

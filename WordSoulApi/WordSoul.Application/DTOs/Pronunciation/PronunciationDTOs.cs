using WordSoul.Domain.Enums;

namespace WordSoul.Application.DTOs.Pronunciation;

public sealed class PronunciationAssessResponse
{
    public Guid AudioAttemptId { get; set; }
    public string Status { get; set; } = "";
    public double? AccuracyScore { get; set; }
    public double? FluencyScore { get; set; }
    public double? CompletenessScore { get; set; }
    public double? PronunciationScore { get; set; }
    public PronunciationResult? Result { get; set; }
    public string? Classification { get; set; }
    public string PolicyVersion { get; set; } = "";
    public string Provider { get; set; } = "";
    public string ProviderVersion { get; set; } = "";
    public string? FailureCode { get; set; }
    public bool CanRetry { get; set; }
    public List<string> QualityFlags { get; set; } = [];
    public List<PhonemeResultDto> Phonemes { get; set; } = [];
}

public sealed class PhonemeResultDto
{
    public string Phoneme { get; set; } = "";
    public double AccuracyScore { get; set; }
    public string ResultLabel { get; set; } = "";
}

public sealed class VoiceConsentStatusDto
{
    public bool Granted { get; set; }
    public string PolicyVersion { get; set; } = "";
    public DateTime? DecidedAt { get; set; }
}

public class PronunciationWordDto
{
    public int VocabularyId { get; set; }
    public string Word { get; set; } = "";
    public string Meaning { get; set; } = "";
    public string? IpaTranscription { get; set; }
    public string? PronunciationUrl { get; set; }
    public string? ExampleSentence { get; set; }
    public string MemoryState { get; set; } = "";
    public int PronunciationWrongCount { get; set; }
    public DateTime? LastPronunciationAt { get; set; }
}

public sealed class PronunciationHistoryDto
{
    public DateTime AttemptTime { get; set; }
    public double PronunciationScore { get; set; }
    public string Result { get; set; } = "";
}

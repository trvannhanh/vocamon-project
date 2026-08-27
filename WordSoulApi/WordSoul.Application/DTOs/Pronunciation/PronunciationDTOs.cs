using WordSoul.Domain.Enums;
using WordSoul.Application.Services;

namespace WordSoul.Application.DTOs.Pronunciation;

public sealed class PronunciationAssessResponse
{
    public Guid AudioAttemptId { get; set; }
    public string TargetAccent { get; set; } = "";
    public string Status { get; set; } = "";
    public string? OutcomeNature { get; set; }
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
    public string? ScoreCapReason { get; set; }
    public int? ConsecutiveMasteredCount { get; set; }
    public string? StreakDisposition { get; set; }
    public string? StreakPolicyVersion { get; set; }
    public bool CanRetry { get; set; }
    public List<string> QualityFlags { get; set; } = [];
    public List<PhonemeResultDto> Phonemes { get; set; } = [];
    public FriendlyFeedbackDto? FriendlyFeedback { get; set; }
    public PriorityPhonemeFeedbackDto? PriorityPhonemeFeedback { get; set; }
}

public sealed class PhonemeResultDto
{
    public string Phoneme { get; set; } = "";
    public double AccuracyScore { get; set; }
    public string ResultLabel { get; set; } = "";
    public string HighlightColor { get; set; } = "";
    public int? CharStartIndex { get; set; }
    public int? CharLength { get; set; }
}

public sealed class FriendlyFeedbackDto
{
    public string Headline { get; set; } = "";
    public string EncouragementMessage { get; set; } = "";
    public string AccentHighlightColor { get; set; } = "";
    public List<ActionPromptDto> SuggestedActions { get; set; } = [];
}

public sealed class ActionPromptDto
{
    public string ActionType { get; set; } = "";
    public string ButtonLabel { get; set; } = "";
    public bool IsPrimary { get; set; }
}

public sealed class PriorityPhonemeFeedbackDto
{
    public string CanonicalWord { get; set; } = "";
    public List<TargetPhonemeTipDto> PriorityWeakPhonemes { get; set; } = [];
}

public sealed class TargetPhonemeTipDto
{
    public string PhonemeIpa { get; set; } = "";
    public double Score { get; set; }
    public int CharStartIndex { get; set; }
    public int CharLength { get; set; }
    public string ArticulationTipVi { get; set; } = "";
}

public sealed class VoiceConsentStatusDto
{
    public bool Granted { get; set; }
    public string PolicyVersion { get; set; } = "";
    public DateTime? DecidedAt { get; set; }
}

public sealed class PronunciationModelPlaybackDto
{
    public const string ContractVersion = "M05-AUDIO-SAMPLE-PLAYBACK-1.1";

    public Guid PlaybackEventId { get; set; }
    public int VocabularyId { get; set; }
    public double PlaybackRate { get; set; }
    public bool CacheHit { get; set; }
    public int StartLatencyMs { get; set; }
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
    public string EligibilityStatus { get; set; } = PronunciationWordEligibilityPolicy.ReadyStatus;
    public string EligibilityPolicyVersion { get; set; } = PronunciationWordEligibilityPolicy.Version;
    public double PracticePriorityScore { get; set; }
    public PronunciationPriorityExplanationDto PriorityExplanation { get; set; } = new();
    public string PracticeQueueMode { get; set; } = "ADAPTIVE";
    public string? StarterCatalogVersion { get; set; }
    public int? StarterPosition { get; set; }
    public AudioModelSampleDto? AudioModelSample { get; set; }
    public string? DefaultAccentCode { get; set; }
    public List<AudioModelSampleDto> AccentVariants { get; set; } = [];
    public PronunciationAudioAttributionDto? AudioAttribution { get; set; }
}

public sealed class AudioModelSampleDto
{
    public int VocabularyId { get; set; }
    public string Headword { get; set; } = "";
    public string Meaning { get; set; } = "";
    public string AccentCode { get; set; } = "";
    public string IpaTranscript { get; set; } = "";
    public int PrimaryStressIndex { get; set; }
    public int DurationMs { get; set; }
    public string AudioUrl { get; set; } = "";
    public string MimeType { get; set; } = "";
    public List<int> WaveformPeaks { get; set; } = [];
    public List<PhonemeTimingDto> Phonemes { get; set; } = [];
    public AudioModelProvenanceDto Provenance { get; set; } = new();
}

public sealed class PhonemeTimingDto
{
    public string PhonemeSymbol { get; set; } = "";
    public int StartTimeMs { get; set; }
    public int EndTimeMs { get; set; }
}

public sealed class AudioModelProvenanceDto
{
    public string DataVersion { get; set; } = "";
    public string SourceUrl { get; set; } = "";
    public string SourceSha1 { get; set; } = "";
    public string AccentEvidenceUrl { get; set; } = "";
    public string DerivedDataAlgorithmVersion { get; set; } = "";
    public string Creator { get; set; } = "";
    public string License { get; set; } = "";
    public string LicenseUrl { get; set; } = "";
}

public sealed class GetPracticeWordsRequestDto
{
    public int? PageSize { get; set; }
    public string? Cursor { get; set; }
}

public sealed class PracticeWordsPagedResponseDto
{
    public string ContractVersion { get; set; } = PronunciationPracticePagination.Version;
    public int PageSize { get; set; }
    public List<PronunciationWordDto> Items { get; set; } = [];
    public string? NextCursor { get; set; }
    public bool HasMore { get; set; }
    public string? EmptyState { get; set; }
    public string? EmptyMessage { get; set; }
}

public sealed class PronunciationAudioAttributionDto
{
    public string Creator { get; set; } = "";
    public string SourceUrl { get; set; } = "";
    public string License { get; set; } = "";
    public string LicenseUrl { get; set; } = "";
}

public sealed class PronunciationPriorityExplanationDto
{
    public string PolicyVersion { get; set; } = PronunciationPriorityCalculator.Version;
    public double ErrorScore { get; set; }
    public double SrsRecencyScore { get; set; }
    public double HardPhonemeScore { get; set; }
    public double CefrScore { get; set; }
    public bool CooldownApplied { get; set; }
}

public sealed class PronunciationHistoryDto
{
    public Guid AudioAttemptId { get; set; }
    public DateTime AttemptTime { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string EntryType { get; set; } = "";
    public string Status { get; set; } = "";
    public string? OutcomeNature { get; set; }
    public double? AccuracyScore { get; set; }
    public double? FluencyScore { get; set; }
    public double? CompletenessScore { get; set; }
    public double? PronunciationScore { get; set; }
    public string? Result { get; set; }
    public string? Classification { get; set; }
    public string TargetAccent { get; set; } = "";
    public string PolicyVersion { get; set; } = "";
    public string ProviderVersion { get; set; } = "";
    public string? FailureCode { get; set; }
    public int? ConsecutiveMasteredCount { get; set; }
    public string? StreakDisposition { get; set; }
}

public enum PronunciationHistoryKind
{
    All,
    Scored,
    TechnicalFailure,
    SubstandardAudio
}

public sealed class PronunciationHistoryPageDto
{
    public int VocabularyId { get; set; }
    public PronunciationHistoryKind Kind { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public int TotalScoredCount { get; set; }
    public int TotalTechnicalFailureCount { get; set; }
    public int TotalSubstandardAudioCount { get; set; }
    public List<PronunciationHistoryDto> Items { get; set; } = [];
}

public sealed class PronunciationTrendDto
{
    public int WindowDays { get; set; }
    public DateTime FromUtc { get; set; }
    public DateTime ToExclusiveUtc { get; set; }
    public string BucketTimeZone { get; set; } = "UTC";
    public string SampleState { get; set; } = "NoData";
    public string? WarningCode { get; set; }
    public List<PronunciationTrendSegmentDto> Segments { get; set; } = [];
    public List<PronunciationTrendBoundaryDto> Boundaries { get; set; } = [];
}

public sealed class PronunciationTrendSegmentDto
{
    public int Sequence { get; set; }
    public string TargetAccent { get; set; } = "";
    public string PolicyVersion { get; set; } = "";
    public string Provider { get; set; } = "";
    public string ProviderVersion { get; set; } = "";
    public DateTime StartedAtUtc { get; set; }
    public DateTime EndedAtUtc { get; set; }
    public int AttemptCount { get; set; }
    public string SampleState { get; set; } = "NoData";
    public string? WarningCode { get; set; }
    public string ComparisonMode { get; set; } = "WITHIN_SEGMENT_ONLY";
    public List<PronunciationTrendPointDto> Points { get; set; } = [];
}

public sealed class PronunciationTrendPointDto
{
    public DateTime DateUtc { get; set; }
    public int AttemptCount { get; set; }
    public double AveragePronunciationScore { get; set; }
    public double PerfectRate { get; set; }
}

public sealed class PronunciationTrendBoundaryDto
{
    public DateTime OccurredAtUtc { get; set; }
    public int FromSegmentSequence { get; set; }
    public int ToSegmentSequence { get; set; }
    public List<string> ChangeReasons { get; set; } = [];
    public bool ComparisonAllowed { get; set; }
    public string ComparisonStatus { get; set; } = "UNVERIFIED_EQUIVALENCE";
}

public enum PronunciationSupportPurpose
{
    Troubleshooting,
    QualityInvestigation,
    PrivacyRequest
}

public sealed class PronunciationSupportAccessGrantDto
{
    public Guid GrantId { get; set; }
    public int VocabularyId { get; set; }
    public string CaseReference { get; set; } = "";
    public PronunciationSupportPurpose Purpose { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public bool IsActive { get; set; }
}

public sealed class PronunciationSupportHistoryDto
{
    public Guid GrantId { get; set; }
    public int SubjectUserId { get; set; }
    public string DataProfile { get; set; } = "NORMALIZED_HISTORY_V1";
    public PronunciationHistoryPageDto History { get; set; } = new();
}



using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities
{
    public class Vocabulary
    {
        public int Id { get; set; }
        public string? Word { get; set; }
        public string? Meaning { get; set; }
        public string? Pronunciation { get; set; } // e.g., "/wɜːrd/"
        public PartOfSpeech? PartOfSpeech { get; set; }
        public CEFRLevel? CEFRLevel { get; set; } // Common European Framework of Reference for Languages level
        public string? Description { get; set; } // e.g., "A word used to describe something", "An action or state of being"
        public string? ExampleSentence { get; set; }
        public string? ImageUrl { get; set; } 
        public string? PronunciationUrl { get; set; }
        public VocabularyPublicationStatus PublicationStatus { get; set; } = VocabularyPublicationStatus.Draft;
        public VocabularyRetirementStatus RetirementStatus { get; set; } = VocabularyRetirementStatus.Active;
        public int? ReplacementVocabularyId { get; set; }
        public Vocabulary? ReplacementVocabulary { get; set; }
        public decimal QualityScore { get; set; }
        public bool RightsCleared { get; set; }
        public int LifecycleVersion { get; set; } = 1;
        public int AssetRevisionVersion { get; set; }
        public string? AssetRevisionDigest { get; set; }
        public Guid? PronunciationAssetId { get; set; }
        public Guid? ImageAssetId { get; set; }
        public DateTime? RetiredAtUtc { get; set; }
        public byte[] RowVersion { get; set; } = [];
        public bool PronunciationAudioRightsCleared { get; set; }
        public string? PronunciationAudioSourceUrl { get; set; }
        public string? PronunciationAudioLicense { get; set; }
        public string? PronunciationAudioLicenseUrl { get; set; }
        public string? PronunciationAudioAttribution { get; set; }
        public string? PronunciationAudioSourceSha1 { get; set; }
        public string? ExampleSentenceAudioUrl { get; set; } // Audio MP3 of example sentence (Azure TTS)
        public AiVocabularyContentRecord? AiVocabularyContentRecord { get; set; }

        public bool IsCustom { get; set; } = false; // Đánh dấu từ vựng do người dùng tạo
        public int? CreatorId { get; set; } // Người tạo (nếu IsCustom = true)

        public List<SetVocabulary> SetVocabularies { get; set; } = []; // Collection of vocabulary sets associated with the vocabulary word
        public List<SessionVocabulary> SessionVocabularies { get; set; } = []; // Collection of learning sessions associated with the vocabulary word
        public List<AnswerRecord> AnswerRecords { get; set; } = [];
        public List<UserVocabularyProgress> UserVocabularyProgresses { get; set; } = []; // Collection of user vocabulary progress records for the vocabulary word
        public List<VocabularyVariant> Variants { get; set; } = [];
        public List<VocabularyRevision> Revisions { get; set; } = [];
    }
    
}

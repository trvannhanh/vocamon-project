using System.ComponentModel.DataAnnotations;

namespace WordSoul.Application.DTOs.VocabularySet
{
    public class AiPreviewRequestDto
    {
        [Required(ErrorMessage = "At least one word is required")]
        public List<string> Words { get; set; } = [];

        /// <summary>
        /// Sense-aware request items. Use either Items or Words; Words remains supported
        /// as the backward-compatible, part-of-speech-unspecified shape.
        /// </summary>
        public List<AiPreviewRequestItemDto> Items { get; set; } = [];

        /// <summary>Nếu false, bỏ qua bước gọi AI provider – các từ thiếu sẽ để trống cho user tự điền.</summary>
        public bool UseAi { get; set; } = true;
    }

    public sealed class AiPreviewRequestItemDto
    {
        [Required]
        public string Word { get; set; } = string.Empty;
        public string? PartOfSpeech { get; set; }
    }

    public sealed class ExistingDefinitionSummaryDto
    {
        public int VocabularyId { get; init; }
        public string PartOfSpeech { get; init; } = string.Empty;
        public string MeaningVi { get; init; } = string.Empty;
    }

    public class VocabularyPreviewDto
    {
        public int? Id { get; set; } // Có ID nếu từ này đã tồn tại trong DB
        public bool IsExisting { get; set; } // true: Đã có trong DB, false: Mới sinh bằng AI
        public bool IsAiGenerated { get; set; } // true: Được AI sinh thành công, false: Sinh lỗi/User tự điền
        public bool IsCustom { get; set; } // true: Từ do người dùng tự thêm thủ công (không qua AI)

        [Required(ErrorMessage = "Word is required")]
        public string Word { get; set; } = "";
        
        public string? Meaning { get; set; }
        
        public string? Pronunciation { get; set; }
        
        public string? PartOfSpeech { get; set; }
        
        public string? CefrLevel { get; set; }
        public string? Description { get; set; }
        public string? ExampleSentence { get; set; }
        public string? AiStatus { get; set; }
        public string? AiReasonCode { get; set; }
        public decimal? AiConfidence { get; set; }
        public string? AiContractVersion { get; set; }
        public string? AiProviderCode { get; set; }
        public string? AiModelVersion { get; set; }
        public string? AiPromptVersion { get; set; }
        public string? AiQualityPolicyVersion { get; set; }
        public bool AiSafetyRejected { get; set; }
        public IReadOnlyList<string> AiQualityFlags { get; set; } = [];
        public Guid? AiContentRecordId { get; set; }
        public DateTime? AiGeneratedAtUtc { get; set; }
        public int? AiGenerationCostTokens { get; set; }
        public string? AiModerationStatus { get; set; }
        public string? AiCacheStatus { get; set; }
        public DateTime? AiCacheStoredAtUtc { get; set; }
        public string? AiCacheReasonCode { get; set; }
        public string? AiDegradationMode { get; set; }
        public bool AiManualEntryAllowed { get; set; }
        public string? AiUserMessageCode { get; set; }
        public bool IsReused { get; set; }
        public string ReuseSource { get; set; } = "NONE";
        public string ReuseRecommendation { get; set; } = "CALL_AI";
        public string? ReuseReasonCode { get; set; }
        public IReadOnlyList<ExistingDefinitionSummaryDto> ExistingDefinitions { get; set; } = [];
    }

    public sealed class AiSemanticCacheInvalidationRequestDto
    {
        [Required]
        public string Headword { get; set; } = string.Empty;
        public string TargetCulture { get; set; } = "vi-vn";
        public string PartOfSpeech { get; set; } = "any";
        public string SenseKey { get; set; } = "primary";
    }
}

namespace WordSoul.Application.DTOs.LearningSession
{
    public class LearningSessionDto
    {
        public int Id { get; set; }
        public int? VocabularySetId { get; set; }
        public string? VocabularySetTitle { get; set; }
        public string? VocabularySetTheme { get; set; }
        public string? BackgroundImageUrl { get; set; }
        public List<int> VocabularyIds { get; set; } = [];
        public bool IsCompleted { get; set; }
        public int? PetId { get; set; }
        public int? BuffPetId { get; set; }
        public double? CatchRate { get; set; }
        public int CurrentCorrectAnswered { get; set; }
        public int CompletedVocabularies { get; set; }
        public int TotalVocabularies { get; set; }
        public int CompletedStageSteps { get; set; }
        public int TotalStageSteps { get; set; }
        public double ProgressPercent { get; set; }

        public string? BuffName { get; set; }
        public string? BuffDescription { get; set; }
        public string? BuffIcon { get; set; }

        public double PetXpMultiplier { get; set; }
        public double PetCatchBonus { get; set; }
        public bool PetHintShield { get; set; }
        public bool PetHintShieldConsumed { get; set; }
        public bool PetReducePenalty { get; set; }
        public string? PetSnapshotContractVersion { get; set; }
        public string? PetEffectPolicyVersion { get; set; }
        public string? PetEffectCompositionVersion { get; set; }
        public bool PetEffectsEmergencyDisabled { get; set; }
        public DateTime? PetEffectSnapshottedAtUtc { get; set; }
        public DateTime? PetEffectValidUntilUtc { get; set; }
    }
}

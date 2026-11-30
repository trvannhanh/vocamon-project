using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities
{
    public class LearningSession
    {
        public int Id { get; set; }
        public SessionType Type { get; set; }
        public int FlowVersion { get; set; } = 1;
        public DateTime StartTime { get; set; } = DateTime.UtcNow;
        public DateTime EndTime { get; set; } = DateTime.UtcNow.AddHours(1);
        public bool IsCompleted { get; set; } = false;
        public string? CompletionSummaryJson { get; set; }
        [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
        public Guid FinalizationConcurrencyToken { get; set; } = Guid.NewGuid();
        public int UserId { get; set; }
        public User? User { get; set; } // Navigation property to User
        public int? VocabularySetId { get; set; }
        public VocabularySet? VocabularySet { get; set; } // Navigation property to VocabularySet
        public int? PetId { get; set; } // Optional reference to a Pet
        public int? BuffPetId { get; set; }
        public Pet? Pet { get; set; } // Navigation property to Pet
        public double? CatchRate { get; set; }
        public double PityCatchBonus { get; set; } = 0;
        public string? PetRewardPolicyVersion { get; set; }
        public int? PetRewardConfigVersion { get; set; }
        public string? PetRewardConfigDigest { get; set; }
        public string? PetRewardConfigSnapshotJson { get; set; }
        public double? PetRewardRoll { get; set; }
        public double? PetRewardTotalWeight { get; set; }
        public DateTime? PetRewardSelectedAtUtc { get; set; }

        public string? BuffName { get; set; }
        public string? BuffDescription { get; set; }
        public string? BuffIcon { get; set; }

        public double PetXpMultiplier { get; set; } = 1.0;
        public double PetCatchBonus { get; set; } = 0;
        public bool PetHintShield { get; set; } = false;
        public bool PetHintShieldConsumed { get; set; } = false;
        public bool PetReducePenalty { get; set; } = false;
        [System.ComponentModel.DataAnnotations.MaxLength(50)]
        public string? PetSnapshotContractVersion { get; set; }
        [System.ComponentModel.DataAnnotations.MaxLength(30)]
        public string? PetEffectPolicyVersion { get; set; }
        [System.ComponentModel.DataAnnotations.MaxLength(50)]
        public string? PetEffectCompositionVersion { get; set; }
        public bool PetEffectsEmergencyDisabled { get; set; }
        public DateTime? PetEffectSnapshottedAtUtc { get; set; }
        public DateTime? PetEffectValidUntilUtc { get; set; }
        [System.ComponentModel.DataAnnotations.MaxLength(1000)]
        public string? AppliedPetEffectsJson { get; set; }


        public List<SessionVocabulary> SessionVocabularies { get; set; } = [];
        public List<AnswerRecord> AnswerRecords { get; set; } = [];
    }

}

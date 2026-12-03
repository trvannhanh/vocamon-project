namespace WordSoul.Application.DTOs.LearningSession
{
    using WordSoul.Application.DTOs.AnswerRecord;

    public class CompleteSessionResponseDto
    {
        public int XpEarned { get; set; }
        public string? Message { get; set; }
        public int UserPetId { get; set; }
        public int UserPetExperience { get; set; }
        public int UserPetLevel { get; set; }
        public bool UserPetIsLevelUp { get; set; }
        public bool UserPetIsEvolved { get; set; }
        public string PetEffectBoundaryPolicyVersion { get; set; } = string.Empty;
        public string? PetEffectPolicyVersion { get; set; }
        public string? PetEffectCompositionVersion { get; set; }
        public IReadOnlyList<AppliedLearningPetEffectDto> AppliedPetEffects { get; set; } = [];
    }

    public class CompleteLearningSessionResponseDto : CompleteSessionResponseDto
    {
        public bool IsPetRewardGranted { get; set; }
        public bool IsPetAlreadyOwned { get; set; }
        public int? PetId { get; set; } // Pet được cấp nếu có
        public string? PetName { get; set; }
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public string? PetRarity { get; set; }
        public string? PetType { get; set; }
        public string? PetRewardOutcome { get; set; }
        public Guid? PetDuplicateClaimId { get; set; }
        public string? PetDuplicatePolicyVersion { get; set; }
        public IReadOnlyList<string> PetDuplicateActions { get; set; } = [];
        public int GrowthMaterialEarned { get; set; }
        public int CurrentGrowthMaterialBalance { get; set; }
        public double NextPityCatchBonus { get; set; }
    }


    public class CompleteReviewingSessionResponseDto : CompleteSessionResponseDto
    {
        public int ApEarned { get; set; }
    }
}

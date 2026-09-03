namespace WordSoul.Application.DTOs.AnswerRecord
{
    public class SubmitAnswerResponseDto
    {
        public bool IsCorrect { get; set; }
        public string CorrectAnswer { get; set; } = string.Empty;
        public int AttemptNumber { get; set; }
        public int NewStageIndex { get; set; }
        public bool IsVocabularyCompleted { get; set; }
        public double? CatchRate { get; set; }
        public string PetEffectBoundaryPolicyVersion { get; set; } = string.Empty;
        public string? PetEffectPolicyVersion { get; set; }
        public string? PetEffectCompositionVersion { get; set; }
        public IReadOnlyList<AppliedLearningPetEffectDto> AppliedPetEffects { get; set; } = [];
       
    }
}

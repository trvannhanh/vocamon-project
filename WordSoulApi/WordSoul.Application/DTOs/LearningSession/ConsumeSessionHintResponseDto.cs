namespace WordSoul.Application.DTOs.LearningSession;

public sealed class ConsumeSessionHintResponseDto
{
    public bool UsedPetShield { get; set; }
    public bool PetHintShieldConsumed { get; set; }
    public int RemainingHintBalance { get; set; }
    public string Message { get; set; } = string.Empty;
}

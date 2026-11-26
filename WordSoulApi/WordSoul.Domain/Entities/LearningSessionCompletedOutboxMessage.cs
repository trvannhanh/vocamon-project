using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities;

public sealed class LearningSessionCompletedOutboxMessage
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public int SessionId { get; init; }
    public int UserId { get; init; }
    public SessionType SessionType { get; init; }
    public DateTime OccurredAtUtc { get; init; }
    public bool IsNewPetCaught { get; init; }
    public bool IsVocabularySetNewlyCompleted { get; init; }
    public string ContractVersion { get; init; } = "LearningSessionCompletedV1";
    public DateTime? QuestDispatchedAtUtc { get; set; }
    public DateTime? GymDispatchedAtUtc { get; set; }
    public DateTime? AchievementDispatchedAtUtc { get; set; }
    public int DeliveryFailureCount { get; set; }
    public DateTime? RetryAtUtc { get; set; }
    [System.ComponentModel.DataAnnotations.ConcurrencyCheck]
    public Guid DeliveryConcurrencyToken { get; set; } = Guid.NewGuid();
}

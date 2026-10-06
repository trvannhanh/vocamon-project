namespace WordSoul.Application.DTOs.VocabularySet
{
    public class SetRewardPetDto
    {
        public int PetId { get; set; }
        [System.ComponentModel.DataAnnotations.Range(typeof(double), "0.0000001", "1")]
        public double DropRate { get; set; } = 1.0;
        public bool ConfirmHighImpactChange { get; set; }
        public Guid OperationId { get; set; }
        [System.ComponentModel.DataAnnotations.Range(0, int.MaxValue)]
        public int ExpectedConfigVersion { get; set; }
    }

    public class SetRewardPetMutationDto
    {
        public Guid OperationId { get; set; }
        [System.ComponentModel.DataAnnotations.Range(0, int.MaxValue)]
        public int ExpectedConfigVersion { get; set; }
        public bool ConfirmHighImpactChange { get; set; }
    }

    public sealed record SetRewardPetSnapshotItemDto(
        int PetId,
        double DropRate,
        int ConfigVersion,
        DateTime UpdatedAtUtc,
        string? PetName,
        string? PetImageUrl,
        string? Rarity);

    public sealed record SetRewardConfigurationSnapshotDto(
        int ConfigVersion,
        IReadOnlyList<SetRewardPetSnapshotItemDto> Items);
}

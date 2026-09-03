namespace WordSoul.Application.DTOs.Pet;

public sealed class PetCollectionMetricsDto
{
    public string ContractVersion { get; set; } = string.Empty;
    public DateTime WindowFromUtc { get; set; }
    public DateTime WindowToUtc { get; set; }
    public int AcquisitionReceipts { get; set; }
    public int UniqueRecipients { get; set; }
    public int CurrentOwners { get; set; }
    public int DuplicateReceipts { get; set; }
    public decimal DuplicateRate { get; set; }
    public IReadOnlyList<PetOwnerMetricDto> OwnersByRarity { get; set; } = [];
    public IReadOnlyList<PetAcquisitionSourceMetricDto> AcquisitionsBySourceAndRarity { get; set; } = [];
}

public sealed class PetOwnerMetricDto
{
    public string Rarity { get; set; } = string.Empty;
    public int UniqueOwners { get; set; }
    public int OwnedPets { get; set; }
}

public sealed class PetAcquisitionSourceMetricDto
{
    public string SourceModule { get; set; } = string.Empty;
    public string Rarity { get; set; } = string.Empty;
    public int AcquisitionReceipts { get; set; }
    public int UniqueRecipients { get; set; }
    public int DuplicateReceipts { get; set; }
    public decimal ReceiptShare { get; set; }
    public bool ConcentrationAnomaly { get; set; }
}

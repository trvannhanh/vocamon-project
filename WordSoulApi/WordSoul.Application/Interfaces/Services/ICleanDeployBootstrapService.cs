namespace WordSoul.Application.Interfaces.Services;

public sealed record CleanDeployBootstrapReport(
    bool CombatRulesetBootstrapped,
    string? ActiveCombatRulesetVersion,
    bool SuperAdminBootstrapped,
    bool SuperAdminAlreadyExists,
    string? BootstrappedSuperAdminUsername,
    IReadOnlyList<string> Warnings);

public sealed record SetupReadinessRarityCountDto(
    string Rarity,
    int ActiveCount,
    int RecommendedMinimum);

public sealed record SetupReadinessDto(
    bool HasSuperAdmin,
    bool HasActiveCombatRuleset,
    string? ActiveCombatRulesetVersion,
    int TotalPets,
    int ActivePets,
    int StarterEligiblePets,
    IReadOnlyList<SetupReadinessRarityCountDto> PetsByRarity,
    int TotalItems,
    int ActiveVocabularies,
    int TotalVocabularySets,
    int PublicActiveVocabularySets,
    int ActiveDailyQuests,
    int TotalAchievements,
    int TotalGyms,
    int ActiveGyms,
    int GymsReadyWithThreePets,
    bool IsReadyForGameplay,
    IReadOnlyList<string> Blockers);

public interface ICleanDeployBootstrapService
{
    Task<CleanDeployBootstrapReport> BootstrapAsync(CancellationToken ct = default);
    Task<SetupReadinessDto> GetSetupReadinessAsync(CancellationToken ct = default);
}

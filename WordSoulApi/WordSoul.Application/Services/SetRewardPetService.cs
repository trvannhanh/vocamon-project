using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using WordSoul.Application.Common;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.Application.Services;

public class SetRewardPetService : ISetRewardPetService
{
    public const string PolicyVersion = "M06-PET-ACQUISITION-ELIGIBILITY-1.0";
    private const int RollPrecision = 1_000_000;
    private readonly IUnitOfWork _uow;
    private readonly ILogger<SetRewardPetService> _logger;
    private readonly ITimeProvider _timeProvider;

    public SetRewardPetService(
        IUnitOfWork uow,
        ILogger<SetRewardPetService> logger,
        ITimeProvider timeProvider)
    {
        _uow = uow;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    public async Task<Pet?> GetRandomPetBySetIdAsync(
        int vocabularySetId,
        int milestone,
        CancellationToken cancellationToken = default) =>
        (await SelectRewardPetAsync(vocabularySetId, milestone, cancellationToken))?.Pet;

    public async Task<PetRewardSelection?> SelectRewardPetAsync(
        int vocabularySetId,
        int milestone,
        CancellationToken cancellationToken = default)
    {
        if (vocabularySetId <= 0 || milestone < 0)
            throw Invalid("INVALID_SELECTION_CONTEXT");

        var configured = (await _uow.SetRewardPet
            .GetPetsByVocabularySetIdAsync(vocabularySetId, cancellationToken))
            .OrderBy(x => x.PetId)
            .ToList();

        if (configured.Count == 0)
        {
            _logger.LogWarning("No reward pets configured for VocabularySetId {SetId}", vocabularySetId);
            return null;
        }

        ValidateConfiguration(configured);
        var configVersion = configured[0].ConfigVersion;
        var rarityMultiplier = GetRarityMultiplier(milestone);
        var weighted = configured
            .Select(entry => new WeightedPet(
                entry.Pet!,
                entry.DropRate,
                entry.DropRate <= 0.1 ? entry.DropRate * rarityMultiplier : entry.DropRate))
            .ToList();
        var totalWeight = weighted.Sum(x => x.EffectiveWeight);
        if (!double.IsFinite(totalWeight) || totalWeight <= 0)
            throw Invalid("INVALID_TOTAL_WEIGHT");

        var snapshot = JsonSerializer.Serialize(weighted.Select(x => new
        {
            petId = x.Pet.Id,
            rarity = x.Pet.Rarity.ToString(),
            configuredWeight = x.ConfiguredWeight,
            effectiveWeight = x.EffectiveWeight
        }));
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(snapshot)))
            .ToLowerInvariant();
        var roll = RandomNumberGenerator.GetInt32(0, RollPrecision) / (double)RollPrecision * totalWeight;

        var cumulative = 0d;
        var selected = weighted[^1].Pet;
        foreach (var candidate in weighted)
        {
            cumulative += candidate.EffectiveWeight;
            if (roll < cumulative)
            {
                selected = candidate.Pet;
                break;
            }
        }

        _logger.LogInformation(
            "Selected reward pet {PetId} from set {SetId}, config version {ConfigVersion}, policy {PolicyVersion}",
            selected.Id, vocabularySetId, configVersion, PolicyVersion);

        return new PetRewardSelection(
            selected,
            configVersion,
            PolicyVersion,
            digest,
            snapshot,
            roll,
            totalWeight,
            _timeProvider.UtcNow);
    }

    private static void ValidateConfiguration(IReadOnlyList<SetRewardPet> configured)
    {
        if (configured.Any(x => x.ConfigVersion <= 0) ||
            configured.Select(x => x.ConfigVersion).Distinct().Count() != 1)
            throw Invalid("CONFIG_VERSION_INCONSISTENT");
        if (configured.Select(x => x.PetId).Distinct().Count() != configured.Count)
            throw Invalid("DUPLICATE_PET");
        if (configured.Any(x => x.VocabularySet is null || !x.VocabularySet.IsActive))
            throw Invalid("VOCABULARY_SET_INACTIVE");
        if (configured.Any(x => x.Pet is null))
            throw Invalid("PET_MISSING");
        if (configured.Any(x => !x.Pet!.IsActive))
            throw Invalid("PET_INACTIVE");
        if (configured.Any(x => !double.IsFinite(x.DropRate) || x.DropRate <= 0 || x.DropRate > 1))
            throw Invalid("WEIGHT_OUT_OF_RANGE");
    }

    private static PetRewardConfigurationException Invalid(string issueCode) => new(issueCode);

    private static double GetRarityMultiplier(int milestone) => milestone switch
    {
        < 5 => 1.0,
        < 10 => 5.0,
        < 20 => 10.0,
        < 50 => 20.0,
        _ => 50.0
    };

    private sealed record WeightedPet(Pet Pet, double ConfiguredWeight, double EffectiveWeight);
}

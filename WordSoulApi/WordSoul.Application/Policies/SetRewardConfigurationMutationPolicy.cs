namespace WordSoul.Application.Policies;

public static class SetRewardConfigurationMutationPolicy
{
    public const string Version = "M02-PET-REWARD-CONFIG-VALIDATION-1.0";
    public const string HighImpactConfirmationRequired = "HIGH_IMPACT_CONFIRMATION_REQUIRED";
    public const string InactiveVocabularySet = "VOCABULARY_SET_INACTIVE";
    public static string? ValidateAddition(
        bool vocabularySetActive,
        bool confirmHighImpactChange,
        IReadOnlyCollection<int> existingPetIds,
        int petId,
        bool petActive,
        double dropRate)
    {
        return ValidateAdditionPreflight(
                   vocabularySetActive, confirmHighImpactChange,
                   existingPetIds, petId, dropRate)
               ?? ValidatePet(petActive);
    }

    public static string? ValidateAdditionPreflight(
        bool vocabularySetActive,
        bool confirmHighImpactChange,
        IReadOnlyCollection<int> existingPetIds,
        int petId,
        double dropRate)
    {
        if (!vocabularySetActive) return InactiveVocabularySet;
        if (!confirmHighImpactChange) return HighImpactConfirmationRequired;
        if (petId <= 0 || existingPetIds.Contains(petId)) return "DUPLICATE_OR_INVALID_PET";
        return ValidateWeight(dropRate);
    }

    public static string? ValidatePet(bool petActive) =>
        petActive ? null : "PET_INACTIVE_OR_MISSING";

    public static string? ValidateUpdate(
        double currentDropRate,
        double newDropRate,
        bool confirmHighImpactChange)
    {
        var weightIssue = ValidateWeight(newDropRate);
        if (weightIssue is not null) return weightIssue;
        if (!double.IsFinite(currentDropRate) || currentDropRate <= 0)
            return "CURRENT_WEIGHT_INVALID";

        var current = (decimal)currentDropRate;
        var next = (decimal)newDropRate;
        var relativeChange = decimal.Abs(next - current) / current;
        return relativeChange > 0.5m && !confirmHighImpactChange
            ? HighImpactConfirmationRequired
            : null;
    }

    public static string? ValidateRemoval(bool confirmHighImpactChange) =>
        confirmHighImpactChange ? null : HighImpactConfirmationRequired;

    public static string? ValidateWeight(double dropRate) =>
        !double.IsFinite(dropRate) || dropRate <= 0 || dropRate > 1
            ? "WEIGHT_OUT_OF_RANGE"
            : null;
}

using WordSoul.Application.DTOs.Pet;

namespace WordSoul.Application.Policies;

public static class PetEconomyAlertPolicy
{
    public const string ContractVersion = "M06-PET-ECONOMY-ALERTS-1.0";
    public const string PolicyVersion = "M06-PET-ECONOMY-ALERTS-1.0";

    public static PetEconomyAlertEvaluationDto Evaluate(
        PetCollectionMetricsDto current,
        PetCollectionMetricsDto previous)
    {
        var alerts = new List<PetEconomyAlertDto>();
        if (current.AcquisitionReceipts >= 20 &&
            current.AcquisitionReceipts >= Math.Max(previous.AcquisitionReceipts * 2, previous.AcquisitionReceipts + 10))
            alerts.Add(Alert("PET_ACQUISITION_INFLATION", "CRITICAL", "ECONOMY_OPERATIONS", null, current, true));

        if (current.AcquisitionReceipts >= 20 && current.DuplicateRate >= 0.50m)
            alerts.Add(Alert("PET_DUPLICATE_RATE_SPIKE", "WARNING", "ECONOMY_OPERATIONS", null, current, false));

        alerts.AddRange(current.AcquisitionsBySourceAndRarity
            .Where(metric => metric.ConcentrationAnomaly)
            .Select(metric => Alert(
                "PET_SOURCE_CONCENTRATION", "CRITICAL", "TRUST_AND_SAFETY",
                metric.SourceModule, current, true)));

        return new PetEconomyAlertEvaluationDto
        {
            ContractVersion = ContractVersion,
            PolicyVersion = PolicyVersion,
            EvaluatedAtUtc = current.WindowToUtc,
            Alerts = alerts.OrderBy(alert => alert.Code).ThenBy(alert => alert.SourceModule).ToList()
        };
    }

    private static PetEconomyAlertDto Alert(
        string code,
        string severity,
        string owner,
        string? source,
        PetCollectionMetricsDto current,
        bool mayPause) => new()
        {
            Code = code,
            Severity = severity,
            Owner = owner,
            SourceModule = source,
            WindowFromUtc = current.WindowFromUtc,
            WindowToUtc = current.WindowToUtc,
            RecommendedAction = mayPause ? "PAUSE_REWARD_SOURCE" : "INVESTIGATE",
            MayPauseRewardSource = mayPause,
            MayMutateUserAssets = false
        };
}

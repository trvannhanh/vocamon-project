using FluentAssertions;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Policies;

namespace WordSoul.Tests.Policies;

[Trait("Suite", "M06CrossFunctional")]
public sealed class PetEconomyAlertPolicyTests
{
    private static readonly DateTime From = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Evaluate_InflationDuplicateAndConcentration_HaveOwnerWindowAndNoAssetMutation()
    {
        var current = Metrics(40, 0.6m, [new PetAcquisitionSourceMetricDto
        {
            SourceModule = "M03",
            Rarity = "RARE",
            AcquisitionReceipts = 30,
            ReceiptShare = 0.75m,
            ConcentrationAnomaly = true
        }]);
        var previous = Metrics(10, 0.1m, []);

        var result = PetEconomyAlertPolicy.Evaluate(current, previous);

        result.Alerts.Select(alert => alert.Code).Should().BeEquivalentTo([
            "PET_ACQUISITION_INFLATION",
            "PET_DUPLICATE_RATE_SPIKE",
            "PET_SOURCE_CONCENTRATION"
        ]);
        result.Alerts.Should().OnlyContain(alert =>
            alert.WindowFromUtc == From && alert.WindowToUtc == From.AddDays(1) &&
            !alert.MayMutateUserAssets && !string.IsNullOrWhiteSpace(alert.Owner));
        result.Alerts.Single(alert => alert.Code == "PET_DUPLICATE_RATE_SPIKE")
            .RecommendedAction.Should().Be("INVESTIGATE");
        result.Alerts.Where(alert => alert.MayPauseRewardSource)
            .Should().OnlyContain(alert => alert.RecommendedAction == "PAUSE_REWARD_SOURCE");
    }

    [Fact]
    public void Evaluate_SmallSample_DoesNotAlert()
    {
        PetEconomyAlertPolicy.Evaluate(Metrics(19, 0.8m, []), Metrics(0, 0m, []))
            .Alerts.Should().BeEmpty();
    }

    private static PetCollectionMetricsDto Metrics(
        int receipts,
        decimal duplicateRate,
        IReadOnlyList<PetAcquisitionSourceMetricDto> sources) => new()
        {
            WindowFromUtc = From,
            WindowToUtc = From.AddDays(1),
            AcquisitionReceipts = receipts,
            DuplicateRate = duplicateRate,
            AcquisitionsBySourceAndRarity = sources
        };
}

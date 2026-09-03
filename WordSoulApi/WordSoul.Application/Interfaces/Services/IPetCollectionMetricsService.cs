using WordSoul.Application.DTOs.Pet;

namespace WordSoul.Application.Interfaces.Services;

public interface IPetCollectionMetricsService
{
    Task<PetCollectionMetricsDto> GetMetricsAsync(
        DateTime windowFromUtc,
        DateTime windowToUtc,
        CancellationToken ct = default);
    Task<PetEconomyAlertEvaluationDto> GetAlertsAsync(
        DateTime windowFromUtc,
        DateTime windowToUtc,
        CancellationToken ct = default);
}

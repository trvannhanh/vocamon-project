using WordSoul.Application.DTOs.Admin;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Interfaces.Services;

public interface IUserUsageBudgetService
{
    Task<UserBudgetReservation> ReserveAsync(
        int userId,
        UserUsageCapability capability,
        string operationId,
        string providerCode,
        string modelVersion,
        int estimatedUnits,
        long estimatedMicroUsd,
        CancellationToken cancellationToken = default);

    Task CompleteAsync(
        Guid ledgerId,
        int actualUnits,
        long actualMicroUsd,
        bool cacheHit = false,
        CancellationToken cancellationToken = default);

    Task ReleaseAsync(
        Guid ledgerId,
        CancellationToken cancellationToken = default);

    Task<UserBudgetSnapshotDto> GetUserSnapshotAsync(
        int userId,
        string? periodMonth = null,
        CancellationToken cancellationToken = default);

    Task<UserBudgetSnapshotDto> UpsertUserPolicyAsync(
        int userId,
        int adminUserId,
        UpdateUserBudgetPolicyRequestDto request,
        CancellationToken cancellationToken = default);

    Task<int> ReleaseExpiredReservationsAsync(
        CancellationToken cancellationToken = default);
}

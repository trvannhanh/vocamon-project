using WordSoul.Application.DTOs.Admin;

namespace WordSoul.Application.Interfaces.Services;

public interface IUserBudgetAdminService
{
    Task<UserBudgetOverviewDto> GetOverviewAsync(
        string? periodMonth = null,
        int top = 10,
        CancellationToken cancellationToken = default);

    Task<PagedUserBudgetListDto> GetUsersAsync(
        string? search = null,
        string? tier = null,
        bool onlyBlocked = false,
        decimal? minUtilization = null,
        string? periodMonth = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    Task<UserBudgetDetailDto> GetUserDetailAsync(
        int userId,
        string? periodMonth = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    Task<UserBudgetSnapshotDto> GrantBonusAsync(
        int userId,
        int adminUserId,
        GrantUserBudgetBonusRequestDto request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserBudgetTierConfigDto>> GetTiersAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserBudgetTierConfigDto>> UpdateTiersAsync(
        int adminUserId,
        UpdateUserBudgetTiersRequestDto request,
        CancellationToken cancellationToken = default);
}

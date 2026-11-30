using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Admin;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Api.Controllers;

[ApiController]
[Route("api/admin/user-budgets")]
[EnableCors("AllowFrontend")]
[Authorize(Roles = "Admin,SuperAdmin")]
public sealed class AdminUserBudgetController(
    IUserBudgetAdminService adminService,
    IUserUsageBudgetService userUsageBudgetService,
    IActivityLogService activityLogService) : ControllerBase
{
    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview(
        [FromQuery] string? periodMonth = null,
        [FromQuery] int top = 10,
        CancellationToken cancellationToken = default)
    {
        var overview = await adminService.GetOverviewAsync(periodMonth, top, cancellationToken);
        return Ok(overview);
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(
        [FromQuery] string? search = null,
        [FromQuery] string? tier = null,
        [FromQuery] bool onlyBlocked = false,
        [FromQuery] decimal? minUtilization = null,
        [FromQuery] string? periodMonth = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var list = await adminService.GetUsersAsync(
            search, tier, onlyBlocked, minUtilization, periodMonth, page, pageSize, cancellationToken);
        return Ok(list);
    }

    [HttpGet("users/{userId:int}")]
    public async Task<IActionResult> GetUserDetail(
        int userId,
        [FromQuery] string? periodMonth = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var detail = await adminService.GetUserDetailAsync(
                userId, periodMonth, page, pageSize, cancellationToken);
            return Ok(detail);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Message = ex.Message });
        }
    }

    [HttpPut("users/{userId:int}/policy")]
    public async Task<IActionResult> UpdateUserPolicy(
        int userId,
        [FromBody] UpdateUserBudgetPolicyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var adminUserId = User.GetUserId();
        if (adminUserId == 0) return Unauthorized();

        try
        {
            var updated = await userUsageBudgetService.UpsertUserPolicyAsync(
                userId, adminUserId, request, cancellationToken);
            await activityLogService.CreateActivityLogAsync(
                adminUserId,
                "USER_BUDGET_POLICY_UPDATED",
                $"TargetUserId={userId}; Tier={updated.TierCode}; BudgetMicroUsd={updated.EffectiveMonthlyBudgetMicroUsd}; Blocked={updated.IsAiBlocked}",
                cancellationToken);
            return Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }

    [HttpPost("users/{userId:int}/grant-bonus")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> GrantBonus(
        int userId,
        [FromBody] GrantUserBudgetBonusRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var adminUserId = User.GetUserId();
        if (adminUserId == 0) return Unauthorized();

        try
        {
            var updated = await adminService.GrantBonusAsync(
                userId, adminUserId, request, cancellationToken);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }

    [HttpGet("tiers")]
    public async Task<IActionResult> GetTiers(CancellationToken cancellationToken = default) =>
        Ok(await adminService.GetTiersAsync(cancellationToken));

    [HttpPut("tiers")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> UpdateTiers(
        [FromBody] UpdateUserBudgetTiersRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var adminUserId = User.GetUserId();
        if (adminUserId == 0) return Unauthorized();

        try
        {
            var updated = await adminService.UpdateTiersAsync(adminUserId, request, cancellationToken);
            return Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }
}

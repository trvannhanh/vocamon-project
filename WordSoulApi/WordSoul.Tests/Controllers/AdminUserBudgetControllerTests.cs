using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using WordSoul.Api.Controllers;
using WordSoul.Application.DTOs.Admin;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Tests.Controllers;

[Trait("Suite", "M12CrossFunctional")]
public sealed class AdminUserBudgetControllerTests
{
    [Fact]
    public async Task UpdateUserPolicy_LogsAuditAndReturnsSnapshot()
    {
        var adminService = new Mock<IUserBudgetAdminService>();
        var budgetService = new Mock<IUserUsageBudgetService>();
        var activityLog = new Mock<IActivityLogService>();
        var snapshot = SampleSnapshot(userId: 5, tier: "ProLearner", budget: 600_000);

        budgetService.Setup(x => x.UpsertUserPolicyAsync(
                5, 99, It.IsAny<UpdateUserBudgetPolicyRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot);

        var controller = CreateController(adminService.Object, budgetService.Object, activityLog.Object, adminUserId: 99);

        var result = await controller.UpdateUserPolicy(5, new UpdateUserBudgetPolicyRequestDto
        {
            TierCode = "ProLearner"
        });

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(snapshot);
        activityLog.Verify(x => x.CreateActivityLogAsync(
            99, "USER_BUDGET_POLICY_UPDATED", It.Is<string>(s => s.Contains("TargetUserId=5")), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetUserDetail_NotFound_Returns404()
    {
        var adminService = new Mock<IUserBudgetAdminService>();
        adminService.Setup(x => x.GetUserDetailAsync(404, null, 1, 20, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeyNotFoundException("User 404 not found."));

        var controller = CreateController(
            adminService.Object,
            Mock.Of<IUserUsageBudgetService>(),
            Mock.Of<IActivityLogService>(),
            adminUserId: 99);

        var result = await controller.GetUserDetail(404);
        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task UserController_GetMyUsage_ReturnsAuthenticatedUserSnapshot()
    {
        var budgetService = new Mock<IUserUsageBudgetService>();
        var snapshot = SampleSnapshot(userId: 12, tier: "Free", budget: 150_000);
        budgetService.Setup(x => x.GetUserSnapshotAsync(12, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot);

        var controller = new UserController(
            Mock.Of<IUserService>(),
            Mock.Of<IUserVocabularySetService>(),
            Mock.Of<IActivityLogService>(),
            Mock.Of<IPetService>(),
            Mock.Of<IUserOwnedPetService>(),
            Mock.Of<IUserVocabularyProgressService>(),
            Mock.Of<IUploadAssetsService>(),
            srsService: null,
            userUsageBudgetService: budgetService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, "12"),
                        new Claim(ClaimTypes.Role, "User")
                    ], "test"))
                }
            }
        };

        var result = await controller.GetMyUsage();
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(snapshot);
    }

    private static AdminUserBudgetController CreateController(
        IUserBudgetAdminService adminService,
        IUserUsageBudgetService budgetService,
        IActivityLogService activityLog,
        int adminUserId) => new(adminService, budgetService, activityLog)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, adminUserId.ToString()),
                        new Claim(ClaimTypes.Role, "SuperAdmin")
                    ], "test"))
                }
            }
        };

    private static UserBudgetSnapshotDto SampleSnapshot(int userId, string tier, long budget) => new(
        userId,
        "2026-11",
        tier,
        budget,
        0,
        0m,
        false,
        null,
        null,
        null,
        null,
        null,
        null,
        new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
        []);
}

using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Interfaces.Services;
using WordSoulApi.Controllers;

namespace WordSoul.Tests.Controllers;

public sealed class PronunciationSupportControllersTests
{
    [Fact]
    public void Support_history_requires_explicit_permission_policy_not_admin_role()
    {
        var authorize = typeof(PronunciationSupportHistoryController)
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorize);
        Assert.Equal(PronunciationHistoryAccessPolicy.PolicyName, authorize.Policy);
        Assert.Null(authorize.Roles);
    }

    [Fact]
    public async Task Support_history_uses_authenticated_actor_and_case_scope()
    {
        var service = new Mock<IPronunciationHistoryAccessService>();
        var grantId = Guid.NewGuid();
        var expected = new PronunciationSupportHistoryDto { GrantId = grantId, SubjectUserId = 7 };
        service.Setup(x => x.GetForSupportAsync(42, 7, 9, grantId, "CASE-123",
                PronunciationHistoryKind.TechnicalFailure, 2, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var controller = WithUser(new PronunciationSupportHistoryController(service.Object), 42);

        var result = await controller.Get(7, 9, grantId, "CASE-123",
            PronunciationHistoryKind.TechnicalFailure, 2, 5, CancellationToken.None);

        Assert.Same(expected, Assert.IsType<OkObjectResult>(result.Result).Value);
        service.VerifyAll();
    }

    [Fact]
    public async Task Grant_uses_learner_identity_instead_of_request_subject()
    {
        var service = new Mock<IPronunciationHistoryAccessService>();
        service.Setup(x => x.GrantAsync(7, 9, "CASE-123", PronunciationSupportPurpose.Troubleshooting,
                60, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PronunciationSupportAccessGrantDto { VocabularyId = 9 });
        var controller = WithUser(new PronunciationSupportAccessController(service.Object), 7);

        var result = await controller.Grant(new CreatePronunciationSupportAccessGrantRequest
        {
            VocabularyId = 9, CaseReference = "CASE-123",
            Purpose = PronunciationSupportPurpose.Troubleshooting, DurationMinutes = 60
        }, CancellationToken.None);

        var created = Assert.IsType<CreatedResult>(result.Result);
        Assert.IsType<PronunciationSupportAccessGrantDto>(created.Value);
        service.VerifyAll();
    }

    private static T WithUser<T>(T controller, int userId) where T : ControllerBase
    {
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString())
                ], "test"))
            }
        };
        return controller;
    }
}

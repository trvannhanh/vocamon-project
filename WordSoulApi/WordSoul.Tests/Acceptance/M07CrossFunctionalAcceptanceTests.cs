using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using WordSoul.Api.Controllers;

namespace WordSoul.Tests.Acceptance;

[Trait("Suite", "M07CrossFunctional")]
public sealed class M07CrossFunctionalAcceptanceTests
{
    [Fact]
    public void LearnerAchievementListAndClaimRequireUserRole()
    {
        var methods = new[]
        {
            nameof(AchievementController.GetMyAchievements),
            nameof(AchievementController.ClaimAchievementReward)
        };

        foreach (var methodName in methods)
        {
            var attribute = typeof(AchievementController).GetMethod(methodName)!
                .GetCustomAttributes(typeof(AuthorizeAttribute), true)
                .Cast<AuthorizeAttribute>()
                .Single();
            attribute.Roles.Should().Be("User");
        }
    }

    [Fact]
    public void QuestAndAchievementAdministrationRequiresPrivilegedRole()
    {
        var attribute = typeof(AdminQuestAchievementController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>()
            .Single();

        attribute.Roles.Should().Be("Admin,SuperAdmin");
    }
}

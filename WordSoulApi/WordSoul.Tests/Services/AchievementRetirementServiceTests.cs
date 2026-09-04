using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using WordSoul.Application.Common;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M07CrossFunctional")]
public class AchievementRetirementServiceTests
{
    [Fact]
    public async Task DeleteAchievement_SoftRetiresDefinitionAndReplayIsIdempotent()
    {
        var now = new DateTime(2026, 9, 4, 12, 0, 0, DateTimeKind.Utc);
        var achievement = new Achievement { Id = 3, Name = "Historical" };
        var uow = new Mock<IUnitOfWork>();
        var repository = new Mock<IAchievementRepository>();
        var time = new Mock<ITimeProvider>();
        uow.SetupGet(x => x.Achievement).Returns(repository.Object);
        uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        repository.Setup(x => x.GetAchievementByIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(achievement);
        repository.Setup(x => x.UpdateAchievementAsync(achievement, It.IsAny<CancellationToken>()))
            .ReturnsAsync(achievement);
        time.SetupGet(x => x.UtcNow).Returns(now);
        var service = new AchievementService(
            uow.Object,
            new Mock<ILogger<AchievementService>>().Object,
            time.Object);

        (await service.DeleteAchievementAsync(3)).Should().BeTrue();
        (await service.DeleteAchievementAsync(3)).Should().BeTrue();

        achievement.RetiredAtUtc.Should().Be(now);
        achievement.RetirementReason.Should().Be("ADMIN_RETIRED");
        repository.Verify(x => x.UpdateAchievementAsync(
            achievement, It.IsAny<CancellationToken>()), Times.Once);
        uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}

using FluentAssertions;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using WordSoul.Application.Common;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services
{
    [Trait("Suite", "M07CrossFunctional")]
    public class UserAchievementServiceTests
    {
        private UserAchievementService CreateService(
            Mock<IUnitOfWork> uowMock,
            Mock<IUserAchievementRepository> userAchievementRepoMock,
            Mock<IAchievementRepository> achievementRepoMock,
            Mock<IUserInventoryService>? inventoryMock = null)
        {
            uowMock.SetupGet(x => x.UserAchievement)
                .Returns(userAchievementRepoMock.Object);

            uowMock.SetupGet(x => x.Achievement)
                .Returns(achievementRepoMock.Object);

            uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var txMock = new Mock<IDbContextTransaction>();
            txMock.Setup(t => t.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            txMock.Setup(t => t.RollbackAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            txMock.Setup(t => t.DisposeAsync()).Returns(ValueTask.CompletedTask);
            uowMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).ReturnsAsync(txMock.Object);

            var timeProviderMock = new Mock<ITimeProvider>();
            timeProviderMock.SetupGet(x => x.UtcNow)
                .Returns(new DateTime(2026, 9, 4, 8, 0, 0, DateTimeKind.Utc));

            return new UserAchievementService(
                uowMock.Object,
                inventoryMock?.Object ?? new Mock<IUserInventoryService>().Object,
                timeProviderMock.Object
            );
        }

        [Fact]
        public async Task UpdateAchievementProgress_ShouldComplete_WhenReachTarget()
        {
            var achievement = new Achievement
            {
                Id = 1,
                Name = "Master 10 Words",
                ConditionType = ConditionType.MasterWords,
                ConditionValue = 10
            };

            var userAchievement = new UserAchievement
            {
                AchievementId = 1,
                Achievement = achievement,
                UserId = 1,
                ProgressValue = 5,
                IsCompleted = false
            };

            var uowMock = new Mock<IUnitOfWork>();
            var userAchievementRepoMock = new Mock<IUserAchievementRepository>();
            var achievementRepoMock = new Mock<IAchievementRepository>();
            var inventoryMock = new Mock<IUserInventoryService>();

            achievementRepoMock
                .Setup(x => x.GetAchievementsAsync(
                    ConditionType.MasterWords, 1, int.MaxValue, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Achievement> { achievement });

            userAchievementRepoMock
                .Setup(x => x.GetUserAchievementAsync(1, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(userAchievement);

            userAchievementRepoMock
                .Setup(x => x.GetUserAchievementByUserAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<UserAchievement> { userAchievement });

            var service = CreateService(
                uowMock,
                userAchievementRepoMock,
                achievementRepoMock,
                inventoryMock);

            await service.UpdateAchievementProgressAsync(1, ConditionType.MasterWords, 5);

            userAchievement.ProgressValue.Should().Be(10);
            userAchievement.IsCompleted.Should().BeTrue();
            userAchievement.UnlockRecords.Should().ContainSingle();
            userAchievement.UnlockRecords[0].PolicyVersion.Should()
                .Be(UserAchievementService.UnlockPolicyVersion);
        }

        [Fact]
        public async Task UpdateAchievementProgress_ShouldNotExceedTarget()
        {
            var achievement = new Achievement
            {
                Id = 1,
                Name = "Master 10 Words",
                ConditionType = ConditionType.MasterWords,
                ConditionValue = 10
            };

            var userAchievement = new UserAchievement
            {
                AchievementId = 1,
                Achievement = achievement,
                UserId = 1,
                ProgressValue = 9
            };

            var uowMock = new Mock<IUnitOfWork>();
            var userAchievementRepoMock = new Mock<IUserAchievementRepository>();
            var achievementRepoMock = new Mock<IAchievementRepository>();

            achievementRepoMock
                .Setup(x => x.GetAchievementsAsync(
                    ConditionType.MasterWords, 1, int.MaxValue, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<Achievement> { achievement });

            userAchievementRepoMock
                .Setup(x => x.GetUserAchievementAsync(1, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(userAchievement);

            userAchievementRepoMock
                .Setup(x => x.GetUserAchievementByUserAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<UserAchievement> { userAchievement });

            var service = CreateService(
                uowMock,
                userAchievementRepoMock,
                achievementRepoMock);

            await service.UpdateAchievementProgressAsync(1, ConditionType.MasterWords, 5);

            userAchievement.ProgressValue.Should().Be(10);
        }

        [Fact]
        public async Task ClaimAchievementReward_ShouldGrantItem()
        {
            var achievement = new Achievement
            {
                Id = 1,
                Name = "Master 10 Words",
                RewardItemId = 200
            };

            var ua = new UserAchievement
            {
                UserId = 1,
                AchievementId = 1,
                Achievement = achievement,
                IsCompleted = true,
                IsClaimed = false
            };

            var uowMock = new Mock<IUnitOfWork>();
            var userAchievementRepoMock = new Mock<IUserAchievementRepository>();
            var achievementRepoMock = new Mock<IAchievementRepository>();
            var inventoryMock = new Mock<IUserInventoryService>();

            userAchievementRepoMock
                .Setup(x => x.GetUserAchievementAsync(1, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(ua);

            var service = CreateService(
                uowMock,
                userAchievementRepoMock,
                achievementRepoMock,
                inventoryMock);

            await service.ClaimAchievementRewardAsync(1, 1);

            inventoryMock.Verify(x =>
                x.AddItemToUserAsync(1, 200, 1, It.IsAny<CancellationToken>()),
                Times.Once);

            ua.IsClaimed.Should().BeTrue();
        }

        [Fact]
        public async Task ClaimAchievementReward_ShouldThrow_WhenNotCompleted()
        {
            var ua = new UserAchievement
            {
                UserId = 1,
                AchievementId = 1,
                IsCompleted = false
            };

            var uowMock = new Mock<IUnitOfWork>();
            var userAchievementRepoMock = new Mock<IUserAchievementRepository>();
            var achievementRepoMock = new Mock<IAchievementRepository>();

            userAchievementRepoMock
                .Setup(x => x.GetUserAchievementAsync(1, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(ua);

            var service = CreateService(
                uowMock,
                userAchievementRepoMock,
                achievementRepoMock);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.ClaimAchievementRewardAsync(1, 1));
        }

        [Fact]
        public async Task ClaimAchievementReward_ShouldThrow_WhenAlreadyClaimed()
        {
            var ua = new UserAchievement
            {
                UserId = 1,
                AchievementId = 1,
                IsCompleted = true,
                IsClaimed = true
            };

            var uowMock = new Mock<IUnitOfWork>();
            var userAchievementRepoMock = new Mock<IUserAchievementRepository>();
            var achievementRepoMock = new Mock<IAchievementRepository>();

            userAchievementRepoMock
                .Setup(x => x.GetUserAchievementAsync(1, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(ua);

            var service = CreateService(
                uowMock,
                userAchievementRepoMock,
                achievementRepoMock);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.ClaimAchievementRewardAsync(1, 1));
        }

        [Fact]
        public async Task UpdateAchievementProgress_ShouldUnlockOrderedTiersExactlyOnce()
        {
            var achievements = new[]
            {
                CreateTier(1, 1, 5),
                CreateTier(2, 2, 10),
                CreateTier(3, 3, 20)
            };
            var states = achievements.ToDictionary(
                achievement => achievement.Id,
                achievement => new UserAchievement
                {
                    Id = achievement.Id + 100,
                    UserId = 7,
                    AchievementId = achievement.Id,
                    Achievement = achievement,
                    ProgressValue = 4
                });
            var updateOrder = new List<int>();
            var uowMock = new Mock<IUnitOfWork>();
            var stateRepo = new Mock<IUserAchievementRepository>();
            var achievementRepo = new Mock<IAchievementRepository>();
            achievementRepo.Setup(x => x.GetAchievementsAsync(
                    ConditionType.MasterWords, 1, int.MaxValue, It.IsAny<CancellationToken>()))
                .ReturnsAsync(achievements.ToList());
            stateRepo.Setup(x => x.GetUserAchievementAsync(7, It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((int _, int achievementId, CancellationToken _) => states[achievementId]);
            stateRepo.Setup(x => x.UpdateUserAchievementAsync(It.IsAny<UserAchievement>(), It.IsAny<CancellationToken>()))
                .Callback<UserAchievement, CancellationToken>((state, _) => updateOrder.Add(state.AchievementId))
                .Returns(Task.CompletedTask);

            var service = CreateService(uowMock, stateRepo, achievementRepo);
            await service.UpdateAchievementProgressAsync(7, ConditionType.MasterWords, 20);
            await service.UpdateAchievementProgressAsync(7, ConditionType.MasterWords, 1);

            updateOrder.Take(3).Should().Equal(1, 2, 3);
            states.Values.Should().OnlyContain(state => state.IsCompleted);
            states.Values.Should().OnlyContain(state => state.UnlockRecords.Count == 1);
            states[1].CompletedAt.Should().Be(states[2].CompletedAt).And.Be(states[3].CompletedAt);
        }

        [Fact]
        public async Task UpdateAchievementProgress_ShouldFailBeforeMutation_WhenTierThresholdsAreInvalid()
        {
            var achievements = new[] { CreateTier(1, 1, 10), CreateTier(2, 2, 5) };
            var uowMock = new Mock<IUnitOfWork>();
            var stateRepo = new Mock<IUserAchievementRepository>();
            var achievementRepo = new Mock<IAchievementRepository>();
            achievementRepo.Setup(x => x.GetAchievementsAsync(
                    ConditionType.MasterWords, 1, int.MaxValue, It.IsAny<CancellationToken>()))
                .ReturnsAsync(achievements.ToList());
            var service = CreateService(uowMock, stateRepo, achievementRepo);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.UpdateAchievementProgressAsync(7, ConditionType.MasterWords, 1));

            stateRepo.Verify(x => x.UpdateUserAchievementAsync(
                It.IsAny<UserAchievement>(), It.IsAny<CancellationToken>()), Times.Never);
            uowMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateAchievementProgress_ShouldIgnoreDefinitionOutsideEffectiveWindow()
        {
            var achievement = CreateTier(1, 1, 5);
            achievement.EffectiveFromUtc = new DateTime(2026, 9, 5, 0, 0, 0, DateTimeKind.Utc);
            var uowMock = new Mock<IUnitOfWork>();
            var stateRepo = new Mock<IUserAchievementRepository>();
            var achievementRepo = new Mock<IAchievementRepository>();
            achievementRepo.Setup(x => x.GetAchievementsAsync(
                    ConditionType.MasterWords, 1, int.MaxValue, It.IsAny<CancellationToken>()))
                .ReturnsAsync([achievement]);
            var service = CreateService(uowMock, stateRepo, achievementRepo);

            await service.UpdateAchievementProgressAsync(7, ConditionType.MasterWords, 5);

            stateRepo.Verify(x => x.UpdateUserAchievementAsync(
                It.IsAny<UserAchievement>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetUserAchievements_HiddenLockedDefinitionRedactsConditionAndProgress()
        {
            var achievement = CreateTier(1, 1, 10);
            achievement.Visibility = AchievementVisibility.TeaserUntilUnlocked;
            achievement.HiddenHint = "Khám phá một thói quen học tập mới";
            var state = new UserAchievement
            {
                UserId = 7,
                AchievementId = 1,
                Achievement = achievement,
                ProgressValue = 9
            };
            var uow = new Mock<IUnitOfWork>();
            var stateRepo = new Mock<IUserAchievementRepository>();
            stateRepo.Setup(x => x.GetUserAchievementByUserAsync(7, It.IsAny<CancellationToken>()))
                .ReturnsAsync([state]);
            var service = CreateService(uow, stateRepo, new Mock<IAchievementRepository>());

            var result = (await service.GetUserAchievementsAsync(7)).Single();

            result.IsRevealed.Should().BeFalse();
            result.Name.Should().Be("Thành tựu bí mật");
            result.Description.Should().Be(achievement.HiddenHint);
            result.ProgressValue.Should().Be(0);
            result.TargetValue.Should().Be(0);
            result.TierGroupCode.Should().BeNull();
            result.ProgressStatus.Should().Be("Hidden");
            result.PolicyVersion.Should().Be("M07-HIDDEN-SEASONAL-ACHIEVEMENT-1.0");
        }

        [Fact]
        public async Task GetUserAchievements_RetiredCompletedDefinitionRemainsVisibleWithStableStatus()
        {
            var achievement = CreateTier(1, 1, 10);
            achievement.RetiredAtUtc = new DateTime(2026, 9, 3, 0, 0, 0, DateTimeKind.Utc);
            var state = new UserAchievement
            {
                UserId = 7,
                AchievementId = 1,
                Achievement = achievement,
                ProgressValue = 12,
                IsCompleted = true,
                CompletedAt = new DateTime(2026, 9, 2, 0, 0, 0, DateTimeKind.Utc)
            };
            var uow = new Mock<IUnitOfWork>();
            var stateRepo = new Mock<IUserAchievementRepository>();
            stateRepo.Setup(x => x.GetUserAchievementByUserAsync(7, It.IsAny<CancellationToken>()))
                .ReturnsAsync([state]);
            var service = CreateService(uow, stateRepo, new Mock<IAchievementRepository>());

            var result = (await service.GetUserAchievementsAsync(7)).Single();

            result.Name.Should().Be(achievement.Name);
            result.LifecycleStatus.Should().Be("Retired");
            result.ProgressStatus.Should().Be("Completed");
            result.ProgressPercent.Should().Be(100);
            result.CompletedAt.Should().Be(state.CompletedAt);
        }

        [Fact]
        public async Task CheckAndUnlock_ExpiredSeasonPreservesProgressButDoesNotUnlock()
        {
            var achievement = CreateTier(1, 1, 10);
            achievement.SeasonCode = "AUTUMN_2026";
            achievement.EffectiveFromUtc = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc);
            achievement.EffectiveUntilUtc = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
            var state = new UserAchievement
            {
                UserId = 7,
                AchievementId = 1,
                Achievement = achievement,
                ProgressValue = 10
            };
            var uow = new Mock<IUnitOfWork>();
            var stateRepo = new Mock<IUserAchievementRepository>();
            stateRepo.Setup(x => x.GetUserAchievementByUserAsync(7, It.IsAny<CancellationToken>()))
                .ReturnsAsync([state]);
            var service = CreateService(uow, stateRepo, new Mock<IAchievementRepository>());

            await service.CheckAndUnlockAchievementsAsync(7);

            state.ProgressValue.Should().Be(10);
            state.IsCompleted.Should().BeFalse();
            state.UnlockRecords.Should().BeEmpty();
        }

        [Fact]
        public async Task UpdateProgress_RetiredDefinitionIsIgnored()
        {
            var achievement = CreateTier(1, 1, 10);
            achievement.RetiredAtUtc = new DateTime(2026, 9, 3, 0, 0, 0, DateTimeKind.Utc);
            var uow = new Mock<IUnitOfWork>();
            var stateRepo = new Mock<IUserAchievementRepository>();
            var achievementRepo = new Mock<IAchievementRepository>();
            achievementRepo.Setup(x => x.GetAchievementsAsync(
                    ConditionType.MasterWords, 1, int.MaxValue, It.IsAny<CancellationToken>()))
                .ReturnsAsync([achievement]);
            var service = CreateService(uow, stateRepo, achievementRepo);

            await service.UpdateAchievementProgressAsync(7, ConditionType.MasterWords, 1);

            stateRepo.Verify(x => x.UpdateUserAchievementAsync(
                It.IsAny<UserAchievement>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task ClaimRewardPackage_KeepsEntitlementPendingForM06()
        {
            var achievement = new Achievement { Name = "Seasonal", RewardPackageCode = "ACH_SEASON_1" };
            var state = new UserAchievement
            {
                UserId = 7,
                AchievementId = 1,
                Achievement = achievement,
                IsCompleted = true
            };
            var uow = new Mock<IUnitOfWork>();
            var stateRepo = new Mock<IUserAchievementRepository>();
            stateRepo.Setup(x => x.GetUserAchievementAsync(7, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(state);
            var service = CreateService(uow, stateRepo, new Mock<IAchievementRepository>());

            var action = () => service.ClaimAchievementRewardAsync(7, 1);

            await action.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*pending through the M06 reward ledger*");
            state.IsClaimed.Should().BeFalse();
            uow.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        private static Achievement CreateTier(int id, int tierOrder, int threshold) => new()
        {
            Id = id,
            Name = $"Master words tier {tierOrder}",
            ConditionType = ConditionType.MasterWords,
            ConditionValue = threshold,
            TierGroupCode = "MASTER_WORDS",
            TierOrder = tierOrder
        };
    }
}

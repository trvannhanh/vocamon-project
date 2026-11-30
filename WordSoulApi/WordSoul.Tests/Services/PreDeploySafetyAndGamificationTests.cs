using FluentAssertions;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Moq;
using System.Data;
using WordSoul.Application.Common;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Learning.QuestionFlow;
using WordSoul.Application.Policies;
using WordSoul.Application.Services;
using WordSoul.Application.Services.SRS;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services
{
    public class PreDeploySafetyAndGamificationTests
    {
        private sealed class FixedTimeProvider(DateTime utcNow) : ITimeProvider
        {
            public DateTime UtcNow { get; set; } = utcNow;
        }

        [Fact]
        public void ContextSentenceResolver_PrefersDescriptionOverExampleSentence_AndFallsBackWhenNeeded()
        {
            var both = new Vocabulary
            {
                Word = "lantern",
                Description = "The paper lantern glowed softly.",
                ExampleSentence = "Carry a lantern in the dark."
            };
            ContextSentenceResolver.ResolvePromptSource(both)
                .Should().Be("The paper lantern glowed softly.");

            var starterPackOnly = new Vocabulary
            {
                Word = "serene",
                Description = null,
                ExampleSentence = "The lake is serene at dawn."
            };
            ContextSentenceResolver.ResolvePromptSource(starterPackOnly)
                .Should().Be("The lake is serene at dawn.");

            var unrelatedSentences = new Vocabulary
            {
                Word = "ephemeral",
                Description = "Something that lasts a short time.",
                ExampleSentence = "Blossoms fade quickly."
            };
            ContextSentenceResolver.ResolvePromptSource(unrelatedSentences)
                .Should().BeNull();
        }

        [Fact]
        public void ReviewModalitySelector_UsesExampleSentenceFallback_AndStepsDownFromSpeakingAfterLapse()
        {
            var selector = new ReviewModalitySelector();
            var vocab = new Vocabulary
            {
                Id = 42,
                Word = "vivid",
                Meaning = "song dong",
                ExampleSentence = "She told a vivid story.",
                PronunciationUrl = "https://cdn.example/vivid.mp3"
            };

            var earlyProgress = new UserVocabularyProgress
            {
                VocabularyId = 42,
                Repetition = 1,
                Interval = 1,
                MemoryState = "Learning"
            };

            var earlyChoice = selector.SelectInitialRecallModality(
                earlyProgress,
                vocab,
                speakingAvailable: true,
                listeningAvailable: true);
            earlyChoice.Should().Be((QuestionType.FillInBlank, QuestionVariant.FillInContext));

            var masteredAfterSpeakingFail = new UserVocabularyProgress
            {
                VocabularyId = 42,
                Repetition = 4,
                Interval = 30,
                MemoryState = "Mastered",
                LastGrade = 2,
                InitialRecallCount = 1
            };

            var steppedDown = selector.SelectInitialRecallModality(
                masteredAfterSpeakingFail,
                vocab,
                speakingAvailable: true,
                listeningAvailable: true);
            steppedDown.Should().Be((QuestionType.Listening, QuestionVariant.ListenAndType));
        }

        [Fact]
        public void SrsSpeakingChannelGuardPolicy_ProtectsMasteredLexicalMemory_OnlyForSpeakingFailures()
        {
            var policy = new SrsSpeakingChannelGuardPolicy();
            var now = new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc);
            var settings = SrsAlgorithmSettings.Default;

            var mastered = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = 10,
                EasinessFactor = 2.6,
                Interval = 30,
                Repetition = 5,
                MemoryState = "Mastered",
                NextReviewTime = now.AddDays(-1)
            };

            var guarded = policy.Evaluate(mastered, grade: 2, QuestionType.Speaking, now, settings);
            guarded.Applied.Should().BeTrue();
            guarded.EffectiveMemoryState.Should().Be("Mastered");
            guarded.EffectiveIntervalDays.Should().Be(30);
            guarded.EffectiveRepetition.Should().Be(5);
            guarded.EffectiveEaseFactor.Should().Be(2.55);
            guarded.NextReviewUtc.Should().Be(now.AddDays(7));

            var listeningFail = policy.Evaluate(mastered, grade: 1, QuestionType.Listening, now, settings);
            listeningFail.Applied.Should().BeFalse();

            var learning = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = 11,
                EasinessFactor = 2.4,
                Interval = 1,
                Repetition = 1,
                MemoryState = "Learning",
                NextReviewTime = now.AddDays(-1)
            };
            policy.Evaluate(learning, grade: 1, QuestionType.Speaking, now, settings)
                .Applied.Should().BeFalse();
        }

        [Fact]
        public async Task SRSService_UpdateAfterReviewAsync_GuardedSpeakingFailPreservesMasteredAndNudgesEf()
        {
            var now = new DateTime(2026, 11, 30, 9, 0, 0, DateTimeKind.Utc);
            var timeProvider = new FixedTimeProvider(now);

            var progress = new UserVocabularyProgress
            {
                UserId = 1,
                VocabularyId = 99,
                EasinessFactor = 2.6,
                Interval = 8,
                Repetition = 3,
                MemoryState = "Mastered",
                Difficulty = 4.2,
                Stability = 18.0,
                FirstLearnedAt = now.AddDays(-40),
                LastReviewedAt = now.AddDays(-10),
                NextReviewTime = now.AddDays(-2)
            };

            var progressRepo = new Mock<IUserVocabularyProgressRepository>();
            progressRepo
                .Setup(x => x.GetUserVocabularyProgressAsync(1, 99, It.IsAny<CancellationToken>()))
                .ReturnsAsync(progress);
            progressRepo
                .Setup(x => x.UpdateSrsParametersAsync(It.IsAny<UserVocabularyProgress>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((UserVocabularyProgress p, CancellationToken _) => p);

            var historyRepo = new Mock<IVocabularyReviewHistoryRepository>();

            var uowMock = new Mock<IUnitOfWork>();
            uowMock.SetupGet(x => x.UserVocabularyProgress).Returns(progressRepo.Object);
            uowMock.SetupGet(x => x.VocabularyReviewHistory).Returns(historyRepo.Object);
            uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var settingsProvider = new Mock<ISrsAlgorithmSettingsProvider>();
            settingsProvider
                .Setup(x => x.GetSettingsAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(SrsAlgorithmSettings.Default);

            var srsService = new SRSService(
                uowMock.Object,
                new SRSAlgorithm(),
                new Mock<ILogger<SRSService>>().Object,
                timeProvider,
                settingsProvider.Object,
                fsrsAlgorithm: new FsrsAlgorithm());

            var result = await srsService.UpdateAfterReviewAsync(
                1,
                99,
                grade: 2,
                recallQuestionType: QuestionType.Speaking);

            result.MemoryState.Should().Be("Mastered");
            result.NewInterval.Should().Be(8);
            result.NewEaseFactor.Should().Be(2.55);
            result.NextReviewDate.Should().Be(now.AddDays(4));
            progress.MemoryState.Should().Be("Mastered");
            progress.Repetition.Should().Be(3);
            progress.Interval.Should().Be(8);
            progress.EasinessFactor.Should().Be(2.55);
            result.FsrsShadow.Should().NotBeNull();
            result.FsrsShadow!.Rating.Should().Be(1);
        }

        [Fact]
        public async Task UserOwnedPetService_GrantEffortCompensationAsync_IsIdempotent_AndCapsDailyLimit()
        {
            var policy = new PetEffortCompensationPolicy();
            policy.GetCompensationMaterialAmount(PetRarity.Common).Should().Be(5);
            policy.GetCompensationMaterialAmount(PetRarity.Uncommon).Should().Be(8);
            policy.GetCompensationMaterialAmount(PetRarity.Rare).Should().Be(12);
            policy.GetCompensationMaterialAmount(PetRarity.Epic).Should().Be(15);
            policy.GetCompensationMaterialAmount(PetRarity.Legendary).Should().Be(20);
            policy.CalculatePityBonus(2).Should().Be(0.20);
            policy.CalculatePityBonus(8).Should().Be(0.50);

            var balance = new PetGrowthMaterialBalance { UserId = 5, Quantity = 10, UpdatedAtUtc = DateTime.UtcNow };
            var ledger = new Dictionary<string, PetGrowthMaterialLedgerEntry>(StringComparer.Ordinal);
            var dupDailyIssued = 0;

            var ownedPetRepo = new Mock<IUserOwnedPetRepository>();
            ownedPetRepo
                .Setup(x => x.GetGrowthMaterialLedgerAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((string src, string evt, CancellationToken _) =>
                    ledger.TryGetValue($"{src}:{evt}", out var entry) ? entry : null);
            ownedPetRepo
                .Setup(x => x.AddGrowthMaterialLedgerAsync(It.IsAny<PetGrowthMaterialLedgerEntry>(), It.IsAny<CancellationToken>()))
                .Callback<PetGrowthMaterialLedgerEntry, CancellationToken>((e, _) =>
                    ledger[$"{e.SourceModule}:{e.ReferenceEventId}"] = e)
                .Returns(Task.CompletedTask);
            ownedPetRepo
                .Setup(x => x.GetGrowthMaterialBalanceAsync(5, It.IsAny<CancellationToken>()))
                .ReturnsAsync(balance);
            ownedPetRepo
                .Setup(x => x.GetDailyGrowthMaterialIssuedAsync(5, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => dupDailyIssued);
            ownedPetRepo
                .Setup(x => x.GetDailyPositiveGrowthMaterialLedgerAsync(5, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => ledger.Values.Where(x => x.DeltaAmount > 0).Sum(x => x.DeltaAmount));
            ownedPetRepo
                .Setup(x => x.GetConsecutiveFailedCatchCountAsync(5, 77, It.IsAny<CancellationToken>()))
                .ReturnsAsync(3);

            var uowMock = new Mock<IUnitOfWork>();
            uowMock.SetupGet(x => x.UserOwnedPet).Returns(ownedPetRepo.Object);
            uowMock.Setup(x => x.BeginTransactionAsync(It.IsAny<IsolationLevel>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Mock<IDbContextTransaction>().Object);
            uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var petService = new UserOwnedPetService(
                uowMock.Object,
                new Mock<IActivityLogService>().Object,
                new Mock<ILogger<UserOwnedPetService>>().Object,
                policy);

            var first = await petService.GrantEffortCompensationAsync(
                5, 77, PetRarity.Epic, "M03", "session:101:comp");
            first.MaterialEarned.Should().Be(15);
            first.CurrentMaterialBalance.Should().Be(25);
            first.NextPityCatchBonus.Should().Be(0.30);
            first.CappedByDailyLimit.Should().BeFalse();

            var replay = await petService.GrantEffortCompensationAsync(
                5, 77, PetRarity.Epic, "M03", "session:101:comp");
            replay.MaterialEarned.Should().Be(15);
            balance.Quantity.Should().Be(25);

            // Simulate daily duplicate issuance exhausting the 1000 cap
            dupDailyIssued = 985;
            var capped = await petService.GrantEffortCompensationAsync(
                5, 77, PetRarity.Legendary, "M03", "session:102:comp");
            capped.MaterialEarned.Should().Be(0);
            capped.CappedByDailyLimit.Should().BeTrue();
        }

        [Fact]
        public async Task UserService_AutoConsumesSingleStreakFreezeOnce_AndPurchasesWithGrowthMaterial()
        {
            // 2026-11-30 09:00 UTC+7 == 2026-11-30 02:00 UTC
            var nowUtc = new DateTime(2026, 11, 30, 2, 0, 0, DateTimeKind.Utc);
            var timeProvider = new FixedTimeProvider(nowUtc);

            var user = new User
            {
                Id = 1,
                Username = "freezer",
                Email = "freezer@test.com",
                PasswordHash = "hash",
                StreakFreezeCount = 1,
                HintBalance = 0
            };

            var frozenDates = new List<UserStreakFreezeHistory>();
            var balance = new PetGrowthMaterialBalance { UserId = 1, Quantity = 40, UpdatedAtUtc = nowUtc };

            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(x => x.GetUserWithRelationsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(user);
            userRepo.Setup(x => x.GetTrackedUserByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(user);
            // Studied 2 days ago (2026-11-28 10:00 UTC+7), missed yesterday (2026-11-29)
            userRepo.Setup(x => x.GetLearningSessionDatesAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync([new DateTime(2026, 11, 28, 3, 0, 0, DateTimeKind.Utc)]);
            userRepo.Setup(x => x.GetStreakFreezeHistoriesAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => frozenDates);
            userRepo.Setup(x => x.AddStreakFreezeHistoryAsync(It.IsAny<UserStreakFreezeHistory>(), It.IsAny<CancellationToken>()))
                .Callback<UserStreakFreezeHistory, CancellationToken>((h, _) => frozenDates.Add(h))
                .Returns(Task.CompletedTask);

            var ownedPetRepo = new Mock<IUserOwnedPetRepository>();
            ownedPetRepo.Setup(x => x.GetGrowthMaterialBalanceAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(balance);
            ownedPetRepo.Setup(x => x.AddGrowthMaterialLedgerAsync(It.IsAny<PetGrowthMaterialLedgerEntry>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var uowMock = new Mock<IUnitOfWork>();
            uowMock.SetupGet(x => x.User).Returns(userRepo.Object);
            uowMock.SetupGet(x => x.UserOwnedPet).Returns(ownedPetRepo.Object);
            uowMock.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Mock<IDbContextTransaction>().Object);
            uowMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var service = new UserService(
                uowMock.Object,
                new Mock<IActivityLogService>().Object,
                new Mock<ILogger<UserService>>().Object,
                timeProvider);

            var profile = await service.GetUserByIdAsync(1);
            profile.StreakDays.Should().Be(2);
            profile.IsStreakAtRiskToday.Should().BeTrue();
            profile.WasStreakProtectedYesterday.Should().BeTrue();
            profile.StreakFreezeCount.Should().Be(0);
            frozenDates.Should().HaveCount(1);

            // Second GET must not consume another freeze
            user.StreakFreezeCount = 1;
            var secondProfile = await service.GetUserByIdAsync(1);
            secondProfile.StreakFreezeCount.Should().Be(1);
            frozenDates.Should().HaveCount(1);

            // Purchase 1 Streak Freeze with 30 GrowthMaterial (balance 40 -> 10)
            var purchased = await service.PurchaseStreakFreezeAsync(1);
            purchased.StreakFreezeCount.Should().Be(2);
            purchased.GrowthMaterialBalance.Should().Be(10);
            purchased.CostGrowthMaterial.Should().Be(30);

            // Max capacity guard (2/2)
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.PurchaseStreakFreezeAsync(1));

            // Insufficient balance guard (10/30)
            user.StreakFreezeCount = 0;
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.PurchaseStreakFreezeAsync(1));
        }
    }
}

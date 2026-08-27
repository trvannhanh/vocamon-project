using FluentAssertions;
using Moq;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.Tests.Services;

public sealed class PronunciationSkillProfileServiceTests
{
    [Fact]
    public void Released_result_key_is_consumer_neutral_for_safe_fan_out()
    {
        var attemptId = Guid.Parse("7cd27286-0958-4be9-90d7-77b337b87b49");

        PronunciationSkillProfileService.ExpectedDeduplicationKey(attemptId).Should().Be(
            "m05:pronunciation-result:7cd27286-0958-4be9-90d7-77b337b87b49:v1");
    }

    [Fact]
    public async Task Valid_released_result_is_mapped_to_profile_only_evidence()
    {
        var uow = new Mock<IUnitOfWork>();
        var repository = new Mock<IPronunciationSkillProfileRepository>();
        PronunciationSkillEvidence? captured = null;
        repository.Setup(x => x.ApplyAsync(It.IsAny<PronunciationSkillEvidence>(),
                It.IsAny<PronunciationSkillInboxClaim>(),
                It.IsAny<CancellationToken>()))
            .Callback<PronunciationSkillEvidence, PronunciationSkillInboxClaim, CancellationToken>(
                (evidence, _, _) => captured = evidence)
            .ReturnsAsync((PronunciationSkillEvidence evidence,
                PronunciationSkillInboxClaim _, CancellationToken _) =>
                new PronunciationSkillApplyData(Profile(evidence), false));
        uow.SetupGet(x => x.PronunciationSkillProfile).Returns(repository.Object);
        var service = new PronunciationSkillProfileService(
            uow.Object, new PronunciationMemoryImpactPolicy());

        var result = await service.ApplyAsync(Message());

        captured.Should().NotBeNull();
        captured!.ImpactDisposition.Should().Be("PROFILE_ONLY");
        captured.ImpactReasonCode.Should().Be("PRONUNCIATION_EVIDENCE_RECORDED");
        captured.ImpactPolicyVersion.Should().Be("m04-pronunciation-memory-impact-v1");
        result.MemoryMutationAllowed.Should().BeFalse();
        result.MaxIntervalDeltaDays.Should().Be(0);
        result.MaxEasinessFactorDelta.Should().Be(0);
        result.MemoryImpactReasonCode.Should().Be("PRONUNCIATION_SEPARATE_SKILL");
        captured.PayloadDigest.Should().HaveLength(64);
        result.Replayed.Should().BeFalse();
        typeof(PronunciationSkillEvidence).GetProperty("Audio").Should().BeNull();
        typeof(PronunciationSkillEvidence).GetProperty("ReferenceTextSnapshot").Should().BeNull();
        typeof(PronunciationSkillEvidence).GetProperty("ProviderPayload").Should().BeNull();
    }

    [Theory]
    [InlineData("TechnicalFailure", "Perfect")]
    [InlineData("MASTERED", "Wrong")]
    public async Task Invalid_or_inconsistent_result_is_rejected_before_repository(
        string classification, string resultCode)
    {
        var uow = new Mock<IUnitOfWork>();
        var repository = new Mock<IPronunciationSkillProfileRepository>();
        uow.SetupGet(x => x.PronunciationSkillProfile).Returns(repository.Object);
        var service = new PronunciationSkillProfileService(
            uow.Object, new PronunciationMemoryImpactPolicy());
        var message = Message(classification, resultCode);

        await Assert.ThrowsAsync<BadRequestException>(() => service.ApplyAsync(message));

        repository.Verify(x => x.ApplyAsync(It.IsAny<PronunciationSkillEvidence>(),
            It.IsAny<PronunciationSkillInboxClaim>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    private static PronunciationResultReleasedV1 Message(
        string classification = "MASTERED", string resultCode = "Perfect")
    {
        var attemptId = Guid.NewGuid();
        return new()
        {
            EventId = Guid.NewGuid(), AudioAttemptId = attemptId,
            DeduplicationKey = PronunciationSkillProfileService.ExpectedDeduplicationKey(attemptId),
            OccurredAtUtc = DateTime.UtcNow, UserId = 7, VocabularyId = 9,
            TargetAccent = "en-US", AccuracyScore = 91, FluencyScore = 92,
            CompletenessScore = 93, PronunciationScore = 92,
            Classification = classification, ResultCode = resultCode,
            AssessmentPolicyVersion = "pronunciation-score-v1",
            PublicationPolicyVersion = "pronunciation-release-v1",
            Provider = "fake", ProviderVersion = "2"
        };
    }

    private static PronunciationSkillProfile Profile(PronunciationSkillEvidence evidence) => new()
    {
        Id = 10, UserId = evidence.UserId, VocabularyId = evidence.VocabularyId,
        TargetAccent = evidence.TargetAccent,
        AssessmentPolicyVersion = evidence.AssessmentPolicyVersion,
        Provider = evidence.Provider, ProviderVersion = evidence.ProviderVersion,
        ImpactPolicyVersion = evidence.ImpactPolicyVersion,
        TotalEvidenceCount = 1, MasteredCount = 1,
        LastPronunciationScore = evidence.PronunciationScore,
        LastClassification = evidence.Classification,
        LastEvidenceAtUtc = evidence.OccurredAtUtc
    };
}

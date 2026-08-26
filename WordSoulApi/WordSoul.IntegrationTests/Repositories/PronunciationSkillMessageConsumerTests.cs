using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.IntegrationTests.Repositories;

[Trait("Suite", "M04CrossFunctional")]
public sealed class PronunciationSkillMessageConsumerTests : IntegrationTestBase
{
    [Fact]
    public async Task Exact_redelivery_acks_existing_result_and_keeps_one_claim_and_evidence()
    {
        SeedOwnerAndVocabulary();
        var consumer = Consumer();
        var message = Message();

        var first = await consumer.ConsumeAsync(message);
        var second = await consumer.ConsumeAsync(message);
        var third = await consumer.ConsumeAsync(message);

        first.Status.Should().Be("APPLIED");
        second.Status.Should().Be("REPLAYED");
        third.Acknowledge.Should().BeTrue();
        (await _context.PronunciationSkillInboxClaims.SingleAsync()).DeliveryCount.Should().Be(3);
        (await _context.PronunciationSkillEvidences.CountAsync()).Should().Be(1);
        (await _context.PronunciationSkillProfiles.CountAsync()).Should().Be(1);
        (await consumer.ReconcileAsync(message.EventId, message.AudioAttemptId,
            PronunciationSkillProfileService.ComputeDigest(message))).Outcome.Should().Be("APPLIED");
    }

    [Fact]
    public async Task Same_attempt_with_different_event_is_quarantined_and_reconciles_as_conflict()
    {
        SeedOwnerAndVocabulary();
        var consumer = Consumer();
        var original = Message();
        await consumer.ConsumeAsync(original);
        var conflict = CopyWithNewEventId(original);

        var result = await consumer.ConsumeAsync(conflict);
        var reconciled = await consumer.ReconcileAsync(conflict.EventId, conflict.AudioAttemptId,
            PronunciationSkillProfileService.ComputeDigest(conflict));

        result.Should().Match<PronunciationSkillConsumeResult>(x =>
            x.Status == "QUARANTINED" && !x.Acknowledge &&
            x.ReasonCode == "IDEMPOTENCY_CONFLICT" && x.QuarantineId != null);
        reconciled.Outcome.Should().Be("CONFLICT");
        reconciled.Acknowledge.Should().BeFalse();
        (await _context.PronunciationSkillQuarantineRecords.SingleAsync()).Status
            .Should().Be("CONFIRMED_CONFLICT");
        (await _context.PronunciationSkillEvidences.CountAsync()).Should().Be(1);
        (await _context.PronunciationSkillProfiles.SingleAsync()).TotalEvidenceCount.Should().Be(1);
    }

    [Fact]
    public async Task Same_event_with_changed_score_is_quarantined_without_overwriting_result()
    {
        SeedOwnerAndVocabulary();
        var consumer = Consumer();
        var original = Message();
        await consumer.ConsumeAsync(original);

        var conflict = CopyWithScore(original, 81);
        var result = await consumer.ConsumeAsync(conflict);

        result.ReasonCode.Should().Be("IDEMPOTENCY_CONFLICT");
        result.Acknowledge.Should().BeFalse();
        (await _context.PronunciationSkillEvidences.SingleAsync()).PronunciationScore.Should().Be(92);
        (await _context.PronunciationSkillProfiles.SingleAsync()).LastPronunciationScore.Should().Be(92);
    }

    [Fact]
    public async Task Spoofed_deduplication_key_is_rejected_before_claim()
    {
        SeedOwnerAndVocabulary();
        var consumer = Consumer();
        var invalid = CopyWithDeduplicationKey(Message(), "m05:spoofed");

        var result = await consumer.ConsumeAsync(invalid);

        result.ReasonCode.Should().Be("DEDUPLICATION_KEY_INVALID");
        result.Acknowledge.Should().BeFalse();
        (await _context.PronunciationSkillInboxClaims.CountAsync()).Should().Be(0);
        (await _context.PronunciationSkillEvidences.CountAsync()).Should().Be(0);
    }

    [Theory]
    [InlineData("2.0", "MASTERED", "Perfect", "SCHEMA_UNSUPPORTED")]
    [InlineData("1.0", "TechnicalFailure", "Wrong", "PAYLOAD_INVALID")]
    public async Task Unsupported_or_technical_message_is_rejected_without_progress_mutation(
        string schemaVersion, string classification, string resultCode, string expectedReason)
    {
        SeedOwnerAndVocabulary();
        var consumer = Consumer();
        var message = Message(schemaVersion, classification, resultCode);

        var first = await consumer.ConsumeAsync(message);
        var replay = await consumer.ConsumeAsync(message);

        first.Status.Should().Be("REJECTED");
        first.Acknowledge.Should().BeFalse();
        first.ReasonCode.Should().Be(expectedReason);
        replay.QuarantineId.Should().Be(first.QuarantineId);
        (await _context.PronunciationSkillQuarantineRecords.SingleAsync()).DeliveryCount.Should().Be(2);
        (await _context.PronunciationSkillInboxClaims.CountAsync()).Should().Be(0);
        (await _context.PronunciationSkillEvidences.CountAsync()).Should().Be(0);
        (await _context.PronunciationSkillProfiles.CountAsync()).Should().Be(0);
    }

    private PronunciationSkillMessageConsumer Consumer() => new(
        new PronunciationSkillProfileService(
            _unitOfWork, new PronunciationMemoryImpactPolicy()), _unitOfWork);

    private void SeedOwnerAndVocabulary()
    {
        _context.Users.Add(new User { Id = 1, Email = "pronunciation-inbox@wordsoul.local" });
        _context.Vocabularies.Add(new Vocabulary { Id = 1, Word = "hello" });
        _context.SaveChanges();
    }

    private static PronunciationResultReleasedV1 Message(
        string schemaVersion = "1.0",
        string classification = "MASTERED",
        string resultCode = "Perfect")
    {
        var attemptId = Guid.NewGuid();
        return new()
        {
            EventId = Guid.NewGuid(), SchemaVersion = schemaVersion,
            AudioAttemptId = attemptId,
            DeduplicationKey = PronunciationSkillProfileService.ExpectedDeduplicationKey(attemptId),
            OccurredAtUtc = DateTime.UtcNow,
            UserId = 1, VocabularyId = 1, TargetAccent = "en-US",
            AccuracyScore = 92, FluencyScore = 92,
            CompletenessScore = 92, PronunciationScore = 92,
            Classification = classification, ResultCode = resultCode,
            AssessmentPolicyVersion = "pronunciation-score-v1",
            PublicationPolicyVersion = "pronunciation-release-v1",
            Provider = "fake", ProviderVersion = "2"
        };
    }

    private static PronunciationResultReleasedV1 CopyWithNewEventId(
        PronunciationResultReleasedV1 source) => new()
        {
            EventId = Guid.NewGuid(), EventType = source.EventType,
            SchemaVersion = source.SchemaVersion, OccurredAtUtc = source.OccurredAtUtc,
            Source = source.Source, AudioAttemptId = source.AudioAttemptId,
            DeduplicationKey = source.DeduplicationKey,
            UserId = source.UserId, VocabularyId = source.VocabularyId,
            TargetAccent = source.TargetAccent,
            AccuracyScore = source.AccuracyScore, FluencyScore = source.FluencyScore,
            CompletenessScore = source.CompletenessScore,
            PronunciationScore = source.PronunciationScore,
            Classification = source.Classification, ResultCode = source.ResultCode,
            ScoreCapReason = source.ScoreCapReason,
            AssessmentPolicyVersion = source.AssessmentPolicyVersion,
            PublicationPolicyVersion = source.PublicationPolicyVersion,
            Provider = source.Provider, ProviderVersion = source.ProviderVersion,
            EligibilityReasonCode = source.EligibilityReasonCode
        };

    private static PronunciationResultReleasedV1 CopyWithScore(
        PronunciationResultReleasedV1 source, double score) => new()
        {
            EventId = source.EventId, EventType = source.EventType,
            SchemaVersion = source.SchemaVersion, OccurredAtUtc = source.OccurredAtUtc,
            Source = source.Source, AudioAttemptId = source.AudioAttemptId,
            DeduplicationKey = source.DeduplicationKey,
            UserId = source.UserId, VocabularyId = source.VocabularyId,
            TargetAccent = source.TargetAccent,
            AccuracyScore = score, FluencyScore = score,
            CompletenessScore = score, PronunciationScore = score,
            Classification = source.Classification, ResultCode = source.ResultCode,
            ScoreCapReason = source.ScoreCapReason,
            AssessmentPolicyVersion = source.AssessmentPolicyVersion,
            PublicationPolicyVersion = source.PublicationPolicyVersion,
            Provider = source.Provider, ProviderVersion = source.ProviderVersion,
            EligibilityReasonCode = source.EligibilityReasonCode
        };

    private static PronunciationResultReleasedV1 CopyWithDeduplicationKey(
        PronunciationResultReleasedV1 source, string deduplicationKey) => new()
        {
            EventId = source.EventId, EventType = source.EventType,
            SchemaVersion = source.SchemaVersion, OccurredAtUtc = source.OccurredAtUtc,
            Source = source.Source, AudioAttemptId = source.AudioAttemptId,
            DeduplicationKey = deduplicationKey,
            UserId = source.UserId, VocabularyId = source.VocabularyId,
            TargetAccent = source.TargetAccent,
            AccuracyScore = source.AccuracyScore, FluencyScore = source.FluencyScore,
            CompletenessScore = source.CompletenessScore,
            PronunciationScore = source.PronunciationScore,
            Classification = source.Classification, ResultCode = source.ResultCode,
            ScoreCapReason = source.ScoreCapReason,
            AssessmentPolicyVersion = source.AssessmentPolicyVersion,
            PublicationPolicyVersion = source.PublicationPolicyVersion,
            Provider = source.Provider, ProviderVersion = source.ProviderVersion,
            EligibilityReasonCode = source.EligibilityReasonCode
        };
}

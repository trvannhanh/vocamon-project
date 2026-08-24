using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using WordSoul.Application.Configuration;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services;

public sealed class PronunciationPracticeServiceTests
{
    [Theory]
    [InlineData(true, VoiceConsentDecision.Granted)]
    [InlineData(false, VoiceConsentDecision.Withdrawn)]
    public async Task Consent_decisions_are_appended(bool granted, VoiceConsentDecision expected)
    {
        var fixture = CreateFixture();
        await fixture.Service.RecordConsentAsync(7, granted);
        fixture.Consent.Verify(x => x.AddAsync(It.Is<VoiceConsentRecord>(r =>
            r.UserId == 7 && r.PolicyVersion == "voice-v1" && r.Decision == expected),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Assess_requires_current_consent_before_reading_provider()
    {
        var fixture = CreateFixture(consented: false);
        await Assert.ThrowsAsync<VoiceConsentRequiredException>(() => fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null));
        fixture.Provider.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Same_attempt_and_fingerprint_returns_saved_result_without_second_provider_call()
    {
        var fixture = CreateFixture();
        var id = Guid.NewGuid();
        var first = await fixture.Service.AssessPronunciationAsync(7, id, 9, "en-US", 1000, Wav(), "audio/wav", null);
        var second = await fixture.Service.AssessPronunciationAsync(7, id, 9, "en-US", 1000, Wav(), "audio/wav", null);
        first.Status.Should().Be("Completed");
        second.AudioAttemptId.Should().Be(id);
        fixture.Provider.Verify(x => x.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), "audio/wav", "hello", "en-US", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Same_attempt_with_different_payload_is_conflict()
    {
        var fixture = CreateFixture(); var id = Guid.NewGuid();
        await fixture.Service.AssessPronunciationAsync(7, id, 9, "en-US", 1000, Wav(), "audio/wav", null);
        await Assert.ThrowsAsync<IdempotencyConflictException>(() => fixture.Service.AssessPronunciationAsync(
            7, id, 9, "en-US", 1200, Wav(), "audio/wav", null));
    }

    [Fact]
    public async Task Concurrent_same_attempt_calls_provider_once()
    {
        var fixture = CreateFixture(); var id = Guid.NewGuid();
        var calls = new[]
        {
            fixture.Service.AssessPronunciationAsync(7, id, 9, "en-US", 1000, Wav(), "audio/wav", null),
            fixture.Service.AssessPronunciationAsync(7, id, 9, "en-US", 1000, Wav(), "audio/wav", null)
        };
        await Task.WhenAll(calls);
        fixture.Provider.Verify(x => x.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Provider_failure_is_technical_and_has_no_score()
    {
        var fixture = CreateFixture(providerFailure: true);
        var result = await fixture.Service.AssessPronunciationAsync(7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), "audio/wav", null);
        result.Status.Should().Be("TechnicalFailure");
        result.PronunciationScore.Should().BeNull();
        result.Result.Should().BeNull();
    }

    [Theory]
    [InlineData("audio/ogg")]
    [InlineData("audio/webm")]
    public async Task Spoofed_mime_is_rejected(string mime)
    {
        var fixture = CreateFixture();
        await Assert.ThrowsAsync<BadRequestException>(() => fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", 1000, Wav(), mime, null));
    }

    [Theory]
    [InlineData(499)]
    [InlineData(6001)]
    public async Task Invalid_word_duration_is_rejected(int durationMs)
    {
        var fixture = CreateFixture();
        await Assert.ThrowsAsync<BadRequestException>(() => fixture.Service.AssessPronunciationAsync(
            7, Guid.NewGuid(), 9, "en-US", durationMs, Wav(), "audio/wav", null));
    }

    private static Fixture CreateFixture(bool consented = true, bool providerFailure = false)
    {
        var uow = new Mock<IUnitOfWork>();
        var consentRepo = new Mock<IVoiceConsentRepository>();
        consentRepo.Setup(x => x.GetLatestAsync(7, "voice-v1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(consented ? new VoiceConsentRecord { UserId = 7, PolicyVersion = "voice-v1", Decision = VoiceConsentDecision.Granted } : null);
        consentRepo.Setup(x => x.AddAsync(It.IsAny<VoiceConsentRecord>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        uow.SetupGet(x => x.VoiceConsent).Returns(consentRepo.Object);
        var progressRepo = new Mock<IUserVocabularyProgressRepository>();
        progressRepo.Setup(x => x.GetUserVocabularyProgressAsync(7, 9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserVocabularyProgress { UserId = 7, VocabularyId = 9, MemoryState = "Learning" });
        uow.SetupGet(x => x.UserVocabularyProgress).Returns(progressRepo.Object);
        var vocabRepo = new Mock<IVocabularyRepository>();
        vocabRepo.Setup(x => x.GetVocabularyByIdAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Vocabulary { Id = 9, Word = "hello" });
        uow.SetupGet(x => x.Vocabulary).Returns(vocabRepo.Object);
        PronunciationAttempt? stored = null;
        var attempts = new Mock<IPronunciationAttemptRepository>();
        attempts.Setup(x => x.GetByAudioAttemptIdAsync(7, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => stored);
        attempts.Setup(x => x.AddAsync(It.IsAny<PronunciationAttempt>(), It.IsAny<CancellationToken>()))
            .Callback<PronunciationAttempt, CancellationToken>((a, _) => stored = a).Returns(Task.CompletedTask);
        uow.SetupGet(x => x.PronunciationAttempt).Returns(attempts.Object);
        uow.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var provider = new Mock<IPronunciationAssessmentProvider>();
        provider.SetupGet(x => x.Name).Returns("test"); provider.SetupGet(x => x.Version).Returns("1");
        var call = provider.Setup(x => x.AssessAsync(It.IsAny<ReadOnlyMemory<byte>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()));
        if (providerFailure) call.ThrowsAsync(new TimeoutException());
        else call.ReturnsAsync(new PronunciationAssessmentOutput { AccuracyScore = 90, FluencyScore = 88,
            CompletenessScore = 100, PronunciationScore = 91, Confidence = .9 });
        var service = new PronunciationPracticeService(provider.Object, uow.Object,
            Options.Create(new PronunciationOptions()), NullLogger<PronunciationPracticeService>.Instance);
        return new Fixture(service, provider, consentRepo);
    }

    private static MemoryStream Wav()
    {
        var bytes = new byte[44]; "RIFF"u8.CopyTo(bytes); "WAVE"u8.CopyTo(bytes.AsSpan(8));
        return new MemoryStream(bytes);
    }
    private sealed record Fixture(PronunciationPracticeService Service, Mock<IPronunciationAssessmentProvider> Provider,
        Mock<IVoiceConsentRepository> Consent);
}

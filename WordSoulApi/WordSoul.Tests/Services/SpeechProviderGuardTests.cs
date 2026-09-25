using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using WordSoul.Application.Configuration;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Services;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M12CrossFunctional")]
public sealed class SpeechProviderGuardTests
{
    [Fact]
    public async Task Warning_threshold_allows_call_and_reserves_estimated_cost()
    {
        var store = new FakeBudgetStore(new SpeechBudgetReservation(
            SpeechBudgetReservationStatus.WarningThresholdReached, 240_000_000, 300_000_000));
        var logger = new Moq.Mock<Microsoft.Extensions.Logging.ILogger<SpeechProviderGuard>>();
        var guard = CreateGuard(store, logger.Object);

        var admission = await guard.TryAcquireAsync(SpeechCapability.Tts, 10);

        admission.Allowed.Should().BeTrue();
        store.LastEstimatedCostMicroUsd.Should().Be(160);
        logger.Verify(x => x.Log(
            Microsoft.Extensions.Logging.LogLevel.Warning,
            It.IsAny<Microsoft.Extensions.Logging.EventId>(),
            It.Is<It.IsAnyType>((state, _) =>
                state.ToString()!.Contains("WARN_SPEECH_QUOTA_80_PERCENT")),
            It.IsAny<Exception?>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Fact]
    public async Task Exhausted_or_unavailable_budget_fails_closed()
    {
        var exhausted = CreateGuard(new FakeBudgetStore(new SpeechBudgetReservation(
            SpeechBudgetReservationStatus.Exhausted, 300_000_000, 300_000_000)));
        var unavailable = CreateGuard(new FakeBudgetStore(new InvalidOperationException("redis unavailable")));

        var exhaustedAdmission = await exhausted.TryAcquireAsync(SpeechCapability.Pronunciation, 2);
        var unavailableAdmission = await unavailable.TryAcquireAsync(SpeechCapability.Tts, 4);

        exhaustedAdmission.Should().Be(new SpeechAdmission(false, "SPEECH_MONTHLY_BUDGET_EXHAUSTED"));
        unavailableAdmission.Should().Be(new SpeechAdmission(false, "SPEECH_BUDGET_UNAVAILABLE"));
    }

    [Fact]
    public async Task Three_consecutive_provider_failures_open_circuit_before_budget_store()
    {
        var store = new FakeBudgetStore(new SpeechBudgetReservation(
            SpeechBudgetReservationStatus.Allowed, 1, 300_000_000));
        var guard = CreateGuard(store);
        guard.ReportFailure(SpeechCapability.Pronunciation);
        guard.ReportFailure(SpeechCapability.Pronunciation);
        guard.ReportFailure(SpeechCapability.Pronunciation);

        var admission = await guard.TryAcquireAsync(SpeechCapability.Pronunciation, 1);

        admission.Should().Be(new SpeechAdmission(false, "SPEECH_CIRCUIT_OPEN"));
        store.CallCount.Should().Be(0);
    }

    private static SpeechProviderGuard CreateGuard(
        ISpeechMonthlyBudgetStore store,
        Microsoft.Extensions.Logging.ILogger<SpeechProviderGuard>? logger = null) => new(
        store,
        Options.Create(new SpeechDegradationOptions()),
        logger ?? NullLogger<SpeechProviderGuard>.Instance);

    private sealed class FakeBudgetStore : ISpeechMonthlyBudgetStore
    {
        private readonly SpeechBudgetReservation? _result;
        private readonly Exception? _exception;

        public FakeBudgetStore(SpeechBudgetReservation result) => _result = result;
        public FakeBudgetStore(Exception exception) => _exception = exception;

        public int CallCount { get; private set; }
        public long LastEstimatedCostMicroUsd { get; private set; }

        public Task<SpeechBudgetReservation> TryReserveAsync(
            SpeechCapability capability,
            long estimatedCostMicroUsd,
            long monthlyBudgetMicroUsd,
            int warningThresholdPercent,
            DateTime utcNow,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            LastEstimatedCostMicroUsd = estimatedCostMicroUsd;
            return _exception is not null
                ? Task.FromException<SpeechBudgetReservation>(_exception)
                : Task.FromResult(_result!);
        }
    }
}

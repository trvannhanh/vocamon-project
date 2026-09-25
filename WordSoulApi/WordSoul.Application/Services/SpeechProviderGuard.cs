using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WordSoul.Application.Configuration;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Application.Services;

public sealed class NoOpSpeechProviderGuard : ISpeechProviderGuard
{
    public Task<SpeechAdmission> TryAcquireAsync(
        SpeechCapability capability,
        long billableUnits,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new SpeechAdmission(true));

    public void ReportSuccess(SpeechCapability capability) { }
    public void ReportFailure(SpeechCapability capability) { }
}

public sealed class SpeechProviderGuard(
    ISpeechMonthlyBudgetStore budgetStore,
    IOptions<SpeechDegradationOptions> options,
    ILogger<SpeechProviderGuard> logger) : ISpeechProviderGuard
{
    private sealed class CircuitState
    {
        public int ConsecutiveFailures { get; set; }
        public DateTime? OpenUntilUtc { get; set; }
    }

    private readonly object _sync = new();
    private readonly Dictionary<SpeechCapability, CircuitState> _circuits = [];
    private readonly SpeechDegradationOptions _options = Validate(options.Value);

    public async Task<SpeechAdmission> TryAcquireAsync(
        SpeechCapability capability,
        long billableUnits,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        lock (_sync)
        {
            var circuit = GetCircuit(capability);
            if (circuit.OpenUntilUtc > now)
                return new SpeechAdmission(false, "SPEECH_CIRCUIT_OPEN");
            if (circuit.OpenUntilUtc is not null)
            {
                circuit.OpenUntilUtc = null;
                circuit.ConsecutiveFailures = 0;
            }
        }

        SpeechBudgetReservation reservation;
        try
        {
            var unitPrice = capability == SpeechCapability.Tts
                ? _options.TtsMicroUsdPerCharacter
                : _options.PronunciationMicroUsdPerSecond;
            var estimatedCostMicroUsd = checked(Math.Max(1, billableUnits) * unitPrice);
            reservation = await budgetStore.TryReserveAsync(
                capability,
                Math.Max(1, estimatedCostMicroUsd),
                _options.MonthlyBudgetMicroUsd,
                _options.WarningThresholdPercent,
                now,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception,
                "Speech budget state unavailable for {Capability}; provider egress denied by fail-closed policy {PolicyVersion}",
                capability, _options.PolicyVersion);
            return new SpeechAdmission(false, "SPEECH_BUDGET_UNAVAILABLE");
        }

        if (reservation.Status == SpeechBudgetReservationStatus.Exhausted)
            return new SpeechAdmission(false, "SPEECH_MONTHLY_BUDGET_EXHAUSTED");

        if (reservation.Status == SpeechBudgetReservationStatus.WarningThresholdReached)
            logger.LogWarning(
                "WARN_SPEECH_QUOTA_80_PERCENT: {Capability} estimated usage is {UsedMicroUsd}/{BudgetMicroUsd} micro-USD under pricing {PricingVersion}",
                capability, reservation.UsedMicroUsd, reservation.MonthlyBudgetMicroUsd, _options.PricingVersion);

        return new SpeechAdmission(true);
    }

    public void ReportSuccess(SpeechCapability capability)
    {
        lock (_sync)
        {
            var circuit = GetCircuit(capability);
            circuit.ConsecutiveFailures = 0;
            circuit.OpenUntilUtc = null;
        }
    }

    public void ReportFailure(SpeechCapability capability)
    {
        lock (_sync)
        {
            var circuit = GetCircuit(capability);
            circuit.ConsecutiveFailures++;
            if (circuit.ConsecutiveFailures < _options.CircuitFailureThreshold)
                return;

            circuit.OpenUntilUtc = DateTime.UtcNow.AddSeconds(_options.CircuitOpenSeconds);
            logger.LogWarning(
                "Speech circuit opened for {Capability} until {OpenUntilUtc} after {FailureCount} consecutive failures",
                capability, circuit.OpenUntilUtc, circuit.ConsecutiveFailures);
        }
    }

    private CircuitState GetCircuit(SpeechCapability capability)
    {
        if (_circuits.TryGetValue(capability, out var state))
            return state;
        state = new CircuitState();
        _circuits.Add(capability, state);
        return state;
    }

    private static SpeechDegradationOptions Validate(SpeechDegradationOptions value)
    {
        if (string.IsNullOrWhiteSpace(value.PolicyVersion) ||
            string.IsNullOrWhiteSpace(value.PricingVersion) ||
            value.MonthlyBudgetMicroUsd <= 0 ||
            value.WarningThresholdPercent is <= 0 or >= 100 ||
            value.TtsMicroUsdPerCharacter <= 0 ||
            value.PronunciationMicroUsdPerSecond <= 0 ||
            value.CircuitFailureThreshold <= 0 ||
            value.CircuitOpenSeconds <= 0)
            throw new InvalidOperationException("Speech degradation configuration is invalid.");
        return value;
    }
}

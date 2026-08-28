namespace WordSoul.Application.Interfaces.Services;

public interface IPronunciationOperationalMetrics
{
    void RecordProviderCall(string provider, string providerVersion, double elapsedMilliseconds,
        double submittedAudioSeconds, string outcome);

    void RecordAttemptOutcome(string provider, string providerVersion, string policyVersion,
        string outcome, string causeClass);
}

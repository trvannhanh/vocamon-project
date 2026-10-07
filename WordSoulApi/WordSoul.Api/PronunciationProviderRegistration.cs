using WordSoul.Application.Configuration;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Infrastructure.ExternalServices;

namespace WordSoul.Api;

public static class PronunciationProviderRegistration
{
    public static void AddGatedPronunciationProvider(this IServiceCollection services,
        string environmentName, bool liveEnabled, bool releaseGateSatisfied)
    {
        var local = environmentName is "Development" or "Test" or "Testing";
        var live = !local && liveEnabled && releaseGateSatisfied;
        services.PostConfigure<PronunciationOptions>(options =>
        {
            if (!local && !live) options.Enabled = false;
        });
        services.AddSingleton<IPronunciationAssessmentProvider>(sp => live
            ? ActivatorUtilities.CreateInstance<AzurePronunciationService>(sp)
            : local
                ? new FakePronunciationAssessmentProvider()
                : new DisabledPronunciationAssessmentProvider());
    }
}

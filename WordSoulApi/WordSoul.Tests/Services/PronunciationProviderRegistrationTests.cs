using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WordSoul.Api;
using WordSoul.Application.Configuration;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Infrastructure.ExternalServices;

namespace WordSoul.Tests.Services;

public sealed class PronunciationProviderRegistrationTests
{
    [Theory]
    [InlineData("Production", false, false)]
    [InlineData("Production", true, false)]
    [InlineData("Production", false, true)]
    [InlineData("Staging", false, false)]
    [InlineData("Staging", true, false)]
    [InlineData("Staging", false, true)]
    [InlineData("unknown", false, false)]
    public void NonLocalEnvironmentFailsClosedUntilBothFlagsAreEnabled(string environment, bool live, bool gate)
    {
        var services = new ServiceCollection();
        services.Configure<PronunciationOptions>(options => options.Enabled = true);
        services.AddGatedPronunciationProvider(environment, live, gate);
        using var provider = services.BuildServiceProvider();

        Assert.False(provider.GetRequiredService<IOptions<PronunciationOptions>>().Value.Enabled);
        Assert.IsType<DisabledPronunciationAssessmentProvider>(provider.GetRequiredService<IPronunciationAssessmentProvider>());
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Test")]
    [InlineData("Testing")]
    public void LocalEnvironmentUsesDeterministicNoEgressFake(string environment)
    {
        var services = new ServiceCollection();
        services.AddOptions<PronunciationOptions>();
        services.AddGatedPronunciationProvider(environment, true, true);
        using var provider = services.BuildServiceProvider();
        Assert.True(provider.GetRequiredService<IOptions<PronunciationOptions>>().Value.Enabled);
        var assessment = provider.GetRequiredService<IPronunciationAssessmentProvider>();
        Assert.IsType<FakePronunciationAssessmentProvider>(assessment);
        Assert.False(assessment.RequiresEgressGuard);
    }
}

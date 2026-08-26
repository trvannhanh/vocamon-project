using FluentAssertions;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Services;

namespace WordSoul.Tests.Services;

public sealed class PronunciationMemoryImpactPolicyTests
{
    [Theory]
    [InlineData("MASTERED")]
    [InlineData("GOOD")]
    [InlineData("NEEDS_PRACTICE")]
    [InlineData("SUBSTANDARD")]
    public void Every_releasable_classification_is_profile_only(string classification)
    {
        var decision = new PronunciationMemoryImpactPolicy().Evaluate(classification);

        decision.PolicyVersion.Should().Be("m04-pronunciation-memory-impact-v1");
        decision.ImpactDisposition.Should().Be("PROFILE_ONLY");
        decision.ImpactReasonCode.Should().Be("PRONUNCIATION_EVIDENCE_RECORDED");
        decision.MemoryImpactReasonCode.Should().Be("PRONUNCIATION_SEPARATE_SKILL");
        decision.MemoryMutationAllowed.Should().BeFalse();
        decision.MaxIntervalDeltaDays.Should().Be(0);
        decision.MaxEasinessFactorDelta.Should().Be(0);
    }

    [Fact]
    public void Technical_failure_cannot_be_converted_to_memory_impact()
    {
        var act = () => new PronunciationMemoryImpactPolicy().Evaluate("TechnicalFailure");

        act.Should().Throw<BadRequestException>();
    }
}

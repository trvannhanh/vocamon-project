using FluentAssertions;
using WordSoul.Application.Services;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services;

public sealed class PronunciationPriorityCalculatorTests
{
    private static readonly DateTime Now = new(2026, 8, 26, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Formula_is_weighted_explainable_and_bounded()
    {
        var decision = PronunciationPriorityCalculator.Calculate(
            averagePronunciationScore: 40,
            firstLearnedAtUtc: Now.AddDays(-1),
            ipa: "/θɪŋk/",
            cefrLevel: CEFRLevel.A1,
            lastPronunciationAtUtc: null,
            nowUtc: Now);

        decision.Score.Should().Be(69.5);
        decision.ErrorScore.Should().Be(60);
        decision.SrsRecencyScore.Should().Be(100);
        decision.HardPhonemeScore.Should().BeApproximately(16.67, .01);
        decision.CooldownApplied.Should().BeFalse();
    }

    [Fact]
    public void Recent_practice_applies_twelve_hour_penalty()
    {
        var withoutCooldown = PronunciationPriorityCalculator.Calculate(
            40, Now.AddDays(-1), "/θɪŋk/", CEFRLevel.A1, null, Now);
        var withCooldown = PronunciationPriorityCalculator.Calculate(
            40, Now.AddDays(-1), "/θɪŋk/", CEFRLevel.A1, Now.AddHours(-11), Now);

        withCooldown.CooldownApplied.Should().BeTrue();
        withCooldown.Score.Should().Be(Math.Max(0, withoutCooldown.Score - 50));
    }

    [Fact]
    public void Twelve_hour_boundary_is_outside_cooldown()
    {
        var decision = PronunciationPriorityCalculator.Calculate(
            40, Now.AddDays(-1), "/θɪŋk/", CEFRLevel.A1, Now.AddHours(-12), Now);

        decision.CooldownApplied.Should().BeFalse();
    }

    [Fact]
    public void Missing_optional_signals_use_stable_defaults()
    {
        var first = PronunciationPriorityCalculator.Calculate(null, null, null, null, null, Now);
        var second = PronunciationPriorityCalculator.Calculate(null, null, null, null, null, Now);

        first.Should().BeEquivalentTo(second);
        first.ErrorScore.Should().Be(50);
        first.SrsRecencyScore.Should().Be(50);
        first.HardPhonemeScore.Should().Be(0);
        first.CefrScore.Should().Be(50);
        first.Score.Should().BeInRange(0, 100);
    }
}

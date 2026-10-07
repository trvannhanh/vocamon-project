using FluentAssertions;
using WordSoul.Application.Exceptions;
using WordSoul.Infrastructure.ExternalServices;

namespace WordSoul.Tests.Services;

public class AzurePronunciationResultMapperTests
{
    private const string Response = """
        {"NBest":[{"Confidence":0.72,"Lexical":"hello","PronunciationAssessment":{
        "AccuracyScore":90,"FluencyScore":80,"CompletenessScore":100,"PronScore":85},
        "Words":[{"Word":"hello","Phonemes":[{"Phoneme":"h","PronunciationAssessment":{"AccuracyScore":75}}]}]}]}
        """;

    [Fact]
    public void ExtractsRealConfidenceAndPhonemesWithoutInventingCharacterAlignment()
    {
        var result = AzurePronunciationResultMapper.Map(Response, "Hello!");
        result.Confidence.Should().Be(.72);
        result.PronunciationScore.Should().Be(85);
        result.Phonemes.Should().ContainSingle().Which.CharStartIndex.Should().BeNull();
        result.Phonemes[0].AccuracyScore.Should().Be(75);
        result.QualityFlags.Should().BeEmpty();
    }

    [Fact]
    public void DifferentRecognizedWord_IsMarkedUnreliable()
    {
        AzurePronunciationResultMapper.Map(Response, "water").QualityFlags
            .Should().Contain("RECOGNIZED_TEXT_MISMATCH");
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"NBest\":[]}")]
    [InlineData("not-json")]
    public void MissingRequiredProviderEvidence_FailsClosed(string response)
    {
        var act = () => AzurePronunciationResultMapper.Map(response, "hello");
        act.Should().Throw<PronunciationUnavailableException>();
    }

    [Fact]
    public void OutOfRangeConfidence_FailsClosed()
    {
        var act = () => AzurePronunciationResultMapper.Map(Response.Replace("0.72", "1.2"), "hello");
        act.Should().Throw<PronunciationUnavailableException>();
    }
}

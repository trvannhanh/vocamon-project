using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Infrastructure.ExternalServices;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M12CrossFunctional")]
public sealed class GeminiAiServiceTests
{
    [Fact]
    public async Task Generate_StrictSuccess_ReturnsVersionedProvenanceAndSchemaRequest()
    {
        var handler = new StubHandler(_ => JsonResponse(ProviderResponse("""
            {"items":[{"requestItemId":"item-001","headword":"resilience","meaning":"khả năng phục hồi","pronunciation":"/rɪˈzɪliəns/","partOfSpeech":"noun","cefrLevel":"B2","description":"The ability to recover quickly.","exampleSentence":"Her resilience inspired everyone.","confidence":0.94}]}
            """)));
        var service = CreateService(handler);

        var result = await service.GenerateVocabularyMetadataAsync(
            [new("item-001", "resilience")]);

        result.Status.Should().Be(AiVocabularyContentContract.Succeeded);
        result.ContractVersion.Should().Be(AiVocabularyContentContract.Version);
        result.ProviderCode.Should().Be("GOOGLE_GEMINI");
        result.ModelVersion.Should().Be("test-model");
        result.PromptVersion.Should().Be(AiVocabularyContentContract.PromptVersion);
        result.Items.Single().Content!.Word.Should().Be("resilience");
        handler.LastRequest!.RequestUri!.Query.Should().BeEmpty();
        handler.LastRequest.Headers.GetValues("x-goog-api-key").Should().ContainSingle("test-key");
        handler.LastBody.Should().Contain("responseSchema").And.Contain("application/json");
    }

    [Fact]
    public async Task Generate_MissingUnexpectedAndLowConfidence_AreExplicitPartialResults()
    {
        var handler = new StubHandler(_ => JsonResponse(ProviderResponse("""
            {"items":[
              {"requestItemId":"item-001","headword":"resilience","meaning":"khả năng phục hồi","pronunciation":"/rɪˈzɪliəns/","partOfSpeech":"noun","cefrLevel":"B2","description":"The ability to recover quickly.","exampleSentence":"Her resilience inspired everyone.","confidence":0.94},
              {"requestItemId":"item-002","headword":"adaptability","meaning":"khả năng thích nghi","pronunciation":"/əˌdæptəˈbɪləti/","partOfSpeech":"noun","cefrLevel":"C1","description":"The ability to change for new conditions.","exampleSentence":"Adaptability helps teams thrive.","confidence":0.42},
              {"requestItemId":"unexpected","headword":"extra","meaning":"thêm","pronunciation":"/ˈekstrə/","partOfSpeech":"adjective","cefrLevel":"A2","description":"More than expected.","exampleSentence":"We need extra time.","confidence":0.90}
            ]}
            """)));
        var service = CreateService(handler);

        var result = await service.GenerateVocabularyMetadataAsync([
            new("item-001", "resilience"),
            new("item-002", "adaptability"),
            new("item-003", "durability")
        ]);

        result.Status.Should().Be(AiVocabularyContentContract.PartialSuccess);
        result.UnexpectedItemCount.Should().Be(1);
        result.IssueCodes.Should().Contain("AI_UNEXPECTED_ITEM");
        result.Items[0].Status.Should().Be(AiVocabularyContentContract.Succeeded);
        result.Items[1].Status.Should().Be(AiVocabularyContentContract.Uncertain);
        result.Items[1].ReasonCode.Should().Be("AI_ITEM_LOW_CONFIDENCE");
        result.Items[2].Status.Should().Be(AiVocabularyContentContract.Missing);
        result.Items[2].ReasonCode.Should().Be("AI_ITEM_MISSING");
    }

    [Fact]
    public async Task Generate_MarkdownOrTruncatedPayload_FailsWithoutTreatingItAsNoData()
    {
        var markdown = CreateService(new StubHandler(_ => JsonResponse(ProviderResponse("```json\n{}\n```"))));
        var truncated = CreateService(new StubHandler(_ => JsonResponse(JsonSerializer.Serialize(new
        {
            candidates = new[] { new { finishReason = "MAX_TOKENS", content = new { parts = new[] { new { text = "{" } } } } }
        }))));
        var request = new[] { new AiVocabularyGenerationItemDto("item-001", "resilience") };

        var malformedResult = await markdown.GenerateVocabularyMetadataAsync(request);
        var truncatedResult = await truncated.GenerateVocabularyMetadataAsync(request);

        malformedResult.Items.Single().ReasonCode.Should().Be("AI_RESPONSE_MALFORMED");
        truncatedResult.Items.Single().ReasonCode.Should().Be("AI_PAYLOAD_TRUNCATED");
        malformedResult.Status.Should().Be(AiVocabularyContentContract.Failed);
        truncatedResult.Status.Should().Be(AiVocabularyContentContract.Failed);
    }

    [Fact]
    public async Task Generate_PiiShapedInput_IsRejectedBeforeNetworkCall()
    {
        var handler = new StubHandler(_ => throw new InvalidOperationException("Network must not be called."));
        var service = CreateService(handler);

        var result = await service.GenerateVocabularyMetadataAsync([
            new("item-001", "learner@example.com")
        ]);

        handler.CallCount.Should().Be(0);
        result.Items.Single().Status.Should().Be(AiVocabularyContentContract.Rejected);
        result.Items.Single().ReasonCode.Should().Be("AI_INPUT_NOT_SAFE");
    }

    private static GeminiAiService CreateService(StubHandler handler)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["GeminiApi:ApiKey"] = "test-key",
            ["GeminiApi:Model"] = "test-model",
            ["GeminiApi:BatchSize"] = "10",
            ["GeminiApi:DelayBetweenBatchesMs"] = "0"
        }).Build();
        return new GeminiAiService(
            new HttpClient(handler),
            configuration,
            NullLogger<GeminiAiService>.Instance);
    }

    private static HttpResponseMessage JsonResponse(string json) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
    };

    private static string ProviderResponse(string innerJson) => JsonSerializer.Serialize(new
    {
        candidates = new[]
        {
            new { finishReason = "STOP", content = new { parts = new[] { new { text = innerJson } } } }
        }
    });

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> response) : HttpMessageHandler
    {
        public int CallCount { get; private set; }
        public HttpRequestMessage? LastRequest { get; private set; }
        public string LastBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            LastRequest = request;
            LastBody = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);
            return response(request);
        }
    }
}

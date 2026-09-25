using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using StackExchange.Redis;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Infrastructure.ExternalServices;

namespace WordSoul.Tests.Services;

public sealed class VocabularyAiCacheServiceTests
{
    [Fact]
    public void BuildCacheKey_HashesHeadwordAndPinsSemanticVersions()
    {
        var request = Request("ubiquitous");

        var key = VocabularyAiCacheService.BuildCacheKey(request);
        var anotherPartOfSpeech = VocabularyAiCacheService.BuildCacheKey(
            request with { PartOfSpeech = "adjective" });
        var anotherModel = VocabularyAiCacheService.BuildCacheKey(
            request with { GenerationProfile = request.GenerationProfile with { ModelVersion = "model-v2" } });

        key.Should().MatchRegex("^ai:vocab:vi-vn:any:[a-f0-9]{64}$");
        key.Should().NotContain("ubiquitous");
        anotherPartOfSpeech.Should().NotBe(key);
        anotherModel.Should().NotBe(key);
    }

    [Fact]
    public async Task SetThenGet_ReturnsAllowlistedHitWithThirtyDayTtl()
    {
        var store = new RecordingDistributedCache();
        var service = CreateService(store);
        var request = Request("ubiquitous");
        var moderationId = Guid.NewGuid();
        var preview = WithPrivateFields(Preview("ubiquitous"), moderationId);

        var stored = await service.SetAsync(request, preview);
        var result = await service.GetAsync(request);

        stored.Should().BeTrue();
        result.Status.Should().Be(AiVocabularySemanticCacheContract.Hit);
        result.Preview.Should().NotBeNull();
        result.Preview!.Id.Should().BeNull();
        result.Preview.AiContentRecordId.Should().BeNull();
        store.LastOptions!.AbsoluteExpirationRelativeToNow.Should().Be(TimeSpan.FromDays(30));
        store.LastPayload.ToLowerInvariant().Should().NotContain(moderationId.ToString().ToLowerInvariant());
        store.LastPayload.ToLowerInvariant().Should().NotContain("aicontentrecordid");
    }

    [Fact]
    public async Task Get_WhenEnvelopeIsMalformed_ReturnsStaleAndRemovesEntry()
    {
        var store = new RecordingDistributedCache();
        var request = Request("ubiquitous");
        var key = VocabularyAiCacheService.BuildCacheKey(request);
        store.Seed(key, "{not-json");
        var service = CreateService(store);

        var result = await service.GetAsync(request);

        result.Status.Should().Be(AiVocabularySemanticCacheContract.Stale);
        result.ReasonCode.Should().Be("AI_CACHE_ENVELOPE_STALE");
        store.Contains(key).Should().BeFalse();
    }

    [Fact]
    public async Task Get_WhenRedisFails_ReturnsDegradedInsteadOfMiss()
    {
        var store = new RecordingDistributedCache { ThrowOnRead = true };
        var service = CreateService(store);

        var result = await service.GetAsync(Request("ubiquitous"));

        result.Status.Should().Be(AiVocabularySemanticCacheContract.Degraded);
        result.ReasonCode.Should().Be("AI_CACHE_UNAVAILABLE");
    }

    [Fact]
    public async Task Set_RejectsPreviewWhoseProviderVersionDoesNotMatchRequest()
    {
        var store = new RecordingDistributedCache();
        var service = CreateService(store);
        var preview = Preview("ubiquitous");
        preview.AiModelVersion = "other-model";

        var stored = await service.SetAsync(Request("ubiquitous"), preview);

        stored.Should().BeFalse();
        store.Count.Should().Be(0);
    }

    [Fact]
    public async Task Set_RejectsPreviewWhosePartOfSpeechDoesNotMatchSenseIdentity()
    {
        var store = new RecordingDistributedCache();
        var service = CreateService(store);
        var request = Request("record") with { PartOfSpeech = "verb", SenseKey = "pos:verb" };
        var preview = Preview("record");
        preview.PartOfSpeech = "noun";

        var stored = await service.SetAsync(request, preview);

        stored.Should().BeFalse();
        store.Count.Should().Be(0);
    }

    [Fact]
    public async Task Get_RemovesEnvelopeWhosePartOfSpeechDoesNotMatchSenseIdentity()
    {
        var store = new RecordingDistributedCache();
        var service = CreateService(store);
        var request = Request("record") with { PartOfSpeech = "adjective", SenseKey = "pos:adjective" };
        var preview = Preview("record");
        (await service.SetAsync(request, preview)).Should().BeTrue();
        var key = VocabularyAiCacheService.BuildCacheKey(request);
        store.Seed(key, store.LastPayload.Replace(
            "\"partOfSpeech\":\"adjective\"",
            "\"partOfSpeech\":\"noun\"",
            StringComparison.Ordinal));

        var result = await service.GetAsync(request);

        result.Status.Should().Be(AiVocabularySemanticCacheContract.Stale);
        store.Contains(key).Should().BeFalse();
    }

    [Fact]
    public async Task Invalidate_RemovesEntryAndPublishesHashOnlyKey()
    {
        var store = new RecordingDistributedCache();
        var request = Request("ubiquitous");
        var key = VocabularyAiCacheService.BuildCacheKey(request);
        store.Seed(key, "cached");
        var subscriber = new Mock<ISubscriber>();
        subscriber.Setup(item => item.PublishAsync(
                It.IsAny<RedisChannel>(), It.IsAny<RedisValue>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(1L);
        var redis = new Mock<IConnectionMultiplexer>();
        redis.Setup(item => item.GetSubscriber(It.IsAny<object>())).Returns(subscriber.Object);
        var service = new VocabularyAiCacheService(
            store, redis.Object, NullLogger<VocabularyAiCacheService>.Instance);

        await service.InvalidateAsync(request);

        store.Contains(key).Should().BeFalse();
        key.Should().NotContain("ubiquitous");
        subscriber.Verify(item => item.PublishAsync(
            RedisChannel.Literal("wordsoul:ai:vocab:invalidate"),
            It.Is<RedisValue>(value => value.ToString() == key),
            CommandFlags.None), Times.Once);
    }

    private static VocabularyAiCacheService CreateService(IDistributedCache cache) => new(
        cache,
        new Mock<IConnectionMultiplexer>().Object,
        NullLogger<VocabularyAiCacheService>.Instance);

    private static AiVocabularySemanticCacheRequest Request(string headword) => new(
        headword,
        "vi-vn",
        "any",
        "primary",
        new AiVocabularyGenerationProfile(
            "FAKE",
            "model-v1",
            AiVocabularyContentContract.PromptVersion,
            AiVocabularyContentContract.Version,
            AiVocabularyQualityPolicy.Version));

    private static VocabularyPreviewDto Preview(string word) => new()
    {
        IsAiGenerated = true,
        Word = word,
        Meaning = "phổ biến khắp nơi",
        Pronunciation = "/juːˈbɪkwɪtəs/",
        PartOfSpeech = "adjective",
        CefrLevel = "C1",
        Description = "Present everywhere.",
        ExampleSentence = "Mobile devices are ubiquitous.",
        AiStatus = AiVocabularyContentContract.Succeeded,
        AiConfidence = 0.98m,
        AiContractVersion = AiVocabularyContentContract.Version,
        AiProviderCode = "FAKE",
        AiModelVersion = "model-v1",
        AiPromptVersion = AiVocabularyContentContract.PromptVersion,
        AiQualityPolicyVersion = AiVocabularyQualityPolicy.Version,
        AiGeneratedAtUtc = DateTime.UtcNow,
        AiGenerationCostTokens = 50
    };

    private static VocabularyPreviewDto WithPrivateFields(VocabularyPreviewDto preview, Guid moderationId)
    {
        preview.Id = 42;
        preview.AiContentRecordId = moderationId;
        preview.AiModerationStatus = "PENDING_REVIEW";
        return preview;
    }

    private sealed class RecordingDistributedCache : IDistributedCache
    {
        private readonly Dictionary<string, byte[]> _values = new(StringComparer.Ordinal);
        public bool ThrowOnRead { get; init; }
        public DistributedCacheEntryOptions? LastOptions { get; private set; }
        public string LastPayload { get; private set; } = string.Empty;
        public int Count => _values.Count;

        public byte[]? Get(string key) => GetAsync(key).GetAwaiter().GetResult();

        public Task<byte[]?> GetAsync(string key, CancellationToken token = default)
        {
            if (ThrowOnRead)
                throw new InvalidOperationException("Redis unavailable");
            return Task.FromResult(_values.TryGetValue(key, out var value) ? value : null);
        }

        public void Refresh(string key) { }
        public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;
        public void Remove(string key) => _values.Remove(key);

        public Task RemoveAsync(string key, CancellationToken token = default)
        {
            _values.Remove(key);
            return Task.CompletedTask;
        }

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) =>
            SetAsync(key, value, options).GetAwaiter().GetResult();

        public Task SetAsync(
            string key,
            byte[] value,
            DistributedCacheEntryOptions options,
            CancellationToken token = default)
        {
            _values[key] = value;
            LastOptions = options;
            LastPayload = Encoding.UTF8.GetString(value);
            return Task.CompletedTask;
        }

        public void Seed(string key, string value) => _values[key] = Encoding.UTF8.GetBytes(value);
        public bool Contains(string key) => _values.ContainsKey(key);
    }
}

namespace WordSoul.Application.Configuration;

/// <summary>
/// Multi-model Gemini API configuration supporting vocabulary batching,
/// Gemini 4 Neon reasoning, Nano Banana 2.1 image generation, and Lyria 3.5 music generation.
/// </summary>
public sealed class GeminiOptions
{
    public const string SectionName = "GeminiApi";

    public string ApiKey { get; init; } = string.Empty;
    public string Model { get; init; } = "gemini-3.5-flash-lite";
    public string ReasoningModel { get; init; } = "gemini-4-neon";
    public string ReasoningThinkingLevel { get; init; } = "LOW";
    public string ImageModel { get; init; } = "gemini-nano-banana-2.1";
    public string MusicModel { get; init; } = "lyria-3.5";
    public string MusicClipModel { get; init; } = "lyria-3-clip-preview";
    public int BatchSize { get; init; } = 10;
    public int DelayBetweenBatchesMs { get; init; } = 5000;
    public string SafetyThreshold { get; init; } = "BLOCK_LOW_AND_ABOVE";
}

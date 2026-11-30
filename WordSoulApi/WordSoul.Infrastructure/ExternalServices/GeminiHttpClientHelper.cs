using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using WordSoul.Application.Configuration;

namespace WordSoul.Infrastructure.ExternalServices;

internal static class GeminiHttpClientHelper
{
    internal const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta";
    internal const string ProviderCode = "GOOGLE_GEMINI";

    private static readonly string[] SafetyCategories =
    [
        "HARM_CATEGORY_HARASSMENT",
        "HARM_CATEGORY_HATE_SPEECH",
        "HARM_CATEGORY_SEXUALLY_EXPLICIT",
        "HARM_CATEGORY_DANGEROUS_CONTENT"
    ];

    internal static void ValidateKeyAndSafety(GeminiOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey))
            throw new InvalidOperationException("GeminiApi:ApiKey is not configured.");
        if (!string.Equals(options.SafetyThreshold, "BLOCK_LOW_AND_ABOVE", StringComparison.Ordinal))
            throw new InvalidOperationException("GeminiApi:SafetyThreshold must be BLOCK_LOW_AND_ABOVE.");
    }

    internal static object[] BuildSafetySettings(string safetyThreshold) =>
        SafetyCategories.Select(category => new
        {
            category,
            threshold = safetyThreshold
        }).ToArray();

    internal static async Task<(bool Ok, int StatusCode, string Body)> PostJsonAsync(
        HttpClient httpClient,
        string relativeOrAbsoluteUrl,
        string apiKey,
        object payload,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, relativeOrAbsoluteUrl);
        request.Headers.Add("x-goog-api-key", apiKey);
        request.Content = JsonContent.Create(payload);

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Gemini API returned non-success status {StatusCode}", (int)response.StatusCode);
                return (false, (int)response.StatusCode, string.Empty);
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            return (true, (int)response.StatusCode, body);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning("Gemini API request failed with {FailureType}", exception.GetType().Name);
            return (false, 0, string.Empty);
        }
    }

    internal static int ReadTotalTokens(JsonElement root) =>
        root.TryGetProperty("usageMetadata", out var usage) &&
        usage.TryGetProperty("totalTokenCount", out var totalTokens) &&
        totalTokens.TryGetInt32(out var count)
            ? Math.Max(0, count)
            : 0;

    internal static bool IsPromptBlocked(JsonElement root) =>
        root.TryGetProperty("promptFeedback", out var promptFeedback) &&
        promptFeedback.TryGetProperty("blockReason", out var blockReason) &&
        !string.IsNullOrWhiteSpace(blockReason.GetString());

    internal static bool IsSafetyRejectedCandidate(JsonElement candidate)
    {
        if (candidate.TryGetProperty("finishReason", out var finishReason) &&
            string.Equals(finishReason.GetString(), "SAFETY", StringComparison.OrdinalIgnoreCase))
            return true;

        if (!candidate.TryGetProperty("safetyRatings", out var ratings) ||
            ratings.ValueKind != JsonValueKind.Array)
            return false;

        foreach (var rating in ratings.EnumerateArray())
        {
            if (rating.TryGetProperty("blocked", out var blocked) &&
                blocked.ValueKind == JsonValueKind.True)
                return true;

            if (rating.TryGetProperty("probability", out var probability))
            {
                var prob = probability.GetString();
                if (prob is "LOW" or "MEDIUM" or "HIGH")
                    return true;
            }
        }

        return false;
    }
}

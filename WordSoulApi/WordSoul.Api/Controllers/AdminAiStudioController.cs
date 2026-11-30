using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Api.Controllers;

[ApiController]
[Route("api/admin/ai-studio")]
[Authorize(Roles = "Admin,SuperAdmin")]
[EnableRateLimiting(RateLimitingExtensions.AiVocabulary)]
public sealed class AdminAiStudioController(
    IAiImageGenerationService imageService,
    IAiMusicGenerationService musicService,
    IAiLanguageCoachService coachService,
    IUploadAssetsService uploadAssetsService) : ControllerBase
{
    public sealed record GenerateImageEndpointRequest(
        string Prompt,
        string AspectRatio = "1:1",
        string ImageSize = "1K",
        IReadOnlyList<AiImageReferenceDto>? ReferenceImages = null,
        bool UploadToCloud = false,
        string Folder = "wordsoul/ai-generated");

    public sealed record GenerateMusicEndpointRequest(
        string Prompt,
        bool UseClipPreview = false,
        bool UploadToCloud = false,
        string Folder = "wordsoul/ai-music");

    [HttpPost("images/generate")]
    public async Task<IActionResult> GenerateImage(
        [FromBody] GenerateImageEndpointRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await imageService.GenerateImageAsync(
                new AiImageGenerationRequestDto(
                    request.Prompt,
                    request.AspectRatio,
                    request.ImageSize,
                    request.ReferenceImages),
                cancellationToken);

            if (result.Status != AiMediaContract.Succeeded)
                return MapMediaFailure(result.Status, result);

            string? hostedUrl = null;
            string? publicId = null;
            if (request.UploadToCloud && result.ImageBytes is { Length: > 0 })
            {
                var ext = result.MimeType?.Contains("jpeg", StringComparison.OrdinalIgnoreCase) == true
                    ? ".jpg"
                    : ".png";
                var uploaded = await uploadAssetsService.UploadGeneratedMediaAsync(
                    result.ImageBytes,
                    $"ai-img-{Guid.NewGuid():N}{ext}",
                    string.IsNullOrWhiteSpace(request.Folder) ? "wordsoul/ai-generated" : request.Folder,
                    isAudio: false,
                    cancellationToken);
                hostedUrl = uploaded.Url;
                publicId = uploaded.PublicId;
            }

            return Ok(new
            {
                result.ContractVersion,
                result.ProviderCode,
                result.ModelVersion,
                result.Status,
                result.MimeType,
                HostedUrl = hostedUrl,
                PublicId = publicId,
                Base64Data = request.UploadToCloud || result.ImageBytes is null
                    ? null
                    : Convert.ToBase64String(result.ImageBytes),
                result.EstimatedCostMicroUsd
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Code = "AI_IMAGE_REQUEST_INVALID", Detail = ex.Message });
        }
    }

    [HttpPost("music/generate")]
    public async Task<IActionResult> GenerateMusic(
        [FromBody] GenerateMusicEndpointRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await musicService.GenerateMusicAsync(
                new AiMusicGenerationRequestDto(request.Prompt, request.UseClipPreview),
                cancellationToken);

            if (result.Status != AiMediaContract.Succeeded)
                return MapMediaFailure(result.Status, result);

            string? hostedUrl = null;
            string? publicId = null;
            if (request.UploadToCloud && result.AudioBytes is { Length: > 0 })
            {
                var uploaded = await uploadAssetsService.UploadGeneratedMediaAsync(
                    result.AudioBytes,
                    $"ai-bgm-{Guid.NewGuid():N}.mp3",
                    string.IsNullOrWhiteSpace(request.Folder) ? "wordsoul/ai-music" : request.Folder,
                    isAudio: true,
                    cancellationToken);
                hostedUrl = uploaded.Url;
                publicId = uploaded.PublicId;
            }

            return Ok(new
            {
                result.ContractVersion,
                result.ProviderCode,
                result.ModelVersion,
                result.Status,
                result.MimeType,
                result.LyricsText,
                HostedUrl = hostedUrl,
                PublicId = publicId,
                Base64Data = request.UploadToCloud || result.AudioBytes is null
                    ? null
                    : Convert.ToBase64String(result.AudioBytes),
                result.EstimatedCostMicroUsd
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Code = "AI_MUSIC_REQUEST_INVALID", Detail = ex.Message });
        }
    }

    [HttpPost("coach/evaluate-sentence")]
    public async Task<IActionResult> EvaluateSentence(
        [FromBody] AiSentenceEvaluationRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await coachService.EvaluateSentenceAsync(request, cancellationToken);
        return result.Status switch
        {
            AiLanguageCoachContract.Succeeded => Ok(result),
            AiLanguageCoachContract.Rejected => BadRequest(result),
            AiLanguageCoachContract.Disabled => StatusCode(StatusCodes.Status503ServiceUnavailable, result),
            _ => StatusCode(StatusCodes.Status502BadGateway, result)
        };
    }

    [HttpPost("coach/explain-confusion")]
    public async Task<IActionResult> ExplainConfusion(
        [FromBody] AiConfusionExplanationRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await coachService.ExplainConfusionAsync(request, cancellationToken);
        return result.Status switch
        {
            AiLanguageCoachContract.Succeeded => Ok(result),
            AiLanguageCoachContract.Rejected => BadRequest(result),
            AiLanguageCoachContract.Disabled => StatusCode(StatusCodes.Status503ServiceUnavailable, result),
            _ => StatusCode(StatusCodes.Status502BadGateway, result)
        };
    }

    private IActionResult MapMediaFailure(string status, object payload) => status switch
    {
        AiMediaContract.SafetyRejected => BadRequest(payload),
        AiMediaContract.MalformedResponse => StatusCode(StatusCodes.Status502BadGateway, payload),
        _ => StatusCode(StatusCodes.Status503ServiceUnavailable, payload)
    };
}

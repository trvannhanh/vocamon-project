using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Api.Controllers;

[ApiController]
[Route("api/admin/ai-content")]
[Authorize(Roles = "Admin,SuperAdmin")]
public sealed class AiContentModerationController(
    IAiContentModerationService service,
    IVocabularyAiCacheService aiCache,
    IAiVocabularyContentService aiContent) : ControllerBase
{
    [HttpGet("pending")]
    public async Task<IActionResult> GetPending(CancellationToken cancellationToken)
    {
        var actorUserId = User.GetUserId();
        if (actorUserId == 0) return Unauthorized();
        return Ok(await service.GetPendingAsync(actorUserId, cancellationToken));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Edit(
        Guid id,
        EditAiContentRequestDto request,
        CancellationToken cancellationToken) => await ExecuteAsync(actorUserId =>
            service.EditAsync(id, actorUserId, request.ExpectedRevision!.Value, request.Content, cancellationToken));

    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> Approve(
        Guid id,
        ApproveAiContentRequestDto request,
        CancellationToken cancellationToken) => await ExecuteAsync(actorUserId =>
            service.ApproveAsync(id, actorUserId, request.ExpectedRevision!.Value, request.RightsCleared,
                request.ApprovalNotes, cancellationToken));

    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> Reject(
        Guid id,
        RejectAiContentRequestDto request,
        CancellationToken cancellationToken) => await ExecuteAsync(actorUserId =>
            service.RejectAsync(id, actorUserId, request.ExpectedRevision!.Value, request.Reason, cancellationToken));

    [HttpPost("{id:guid}/refresh")]
    public async Task<IActionResult> Refresh(
        Guid id,
        RefreshAiContentRequestDto request,
        CancellationToken cancellationToken) => await ExecuteAsync(actorUserId =>
            service.RefreshAsync(id, actorUserId, request.ExpectedRevision!.Value, cancellationToken));

    [HttpDelete("cache")]
    public async Task<IActionResult> InvalidateSemanticCache(
        [FromBody] AiSemanticCacheInvalidationRequestDto request,
        CancellationToken cancellationToken)
    {
        if (User.GetUserId() == 0) return Unauthorized();
        try
        {
            await aiCache.InvalidateAsync(new AiVocabularySemanticCacheRequest(
                request.Headword,
                request.TargetCulture,
                request.PartOfSpeech,
                request.SenseKey,
                aiContent.GenerationProfile), cancellationToken);
            return NoContent();
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { Code = "AI_CACHE_IDENTITY_INVALID", Detail = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { Code = exception.Message });
        }
    }

    private async Task<IActionResult> ExecuteAsync(Func<int, Task<AiContentModerationDto>> action)
    {
        var actorUserId = User.GetUserId();
        if (actorUserId == 0) return Unauthorized();
        try
        {
            return Ok(await action(actorUserId));
        }
        catch (UnauthorizedAccessException exception)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { Code = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { Code = exception.Message });
        }
        catch (InvalidOperationException exception) when (exception.Message == "AI_CONTENT_REVISION_CONFLICT")
        {
            return Conflict(new { Code = exception.Message });
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { Code = "AI_CONTENT_REVISION_CONFLICT" });
        }
        catch (InvalidOperationException exception)
        {
            return UnprocessableEntity(new { Code = exception.Message });
        }
    }
}

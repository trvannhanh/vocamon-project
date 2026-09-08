using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Api.Controllers;

[ApiController]
[Route("api/admin/ai-content")]
[Authorize(Roles = "Admin,SuperAdmin")]
public sealed class AiContentModerationController(IAiContentModerationService service) : ControllerBase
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
            service.EditAsync(id, actorUserId, request.ExpectedRevision, request.Content, cancellationToken));

    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> Approve(
        Guid id,
        ApproveAiContentRequestDto request,
        CancellationToken cancellationToken) => await ExecuteAsync(actorUserId =>
            service.ApproveAsync(id, actorUserId, request.ExpectedRevision, request.RightsCleared, cancellationToken));

    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> Reject(
        Guid id,
        RejectAiContentRequestDto request,
        CancellationToken cancellationToken) => await ExecuteAsync(actorUserId =>
            service.RejectAsync(id, actorUserId, request.ExpectedRevision, cancellationToken));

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
        catch (InvalidOperationException exception)
        {
            return UnprocessableEntity(new { Code = exception.Message });
        }
    }
}

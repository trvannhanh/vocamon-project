using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/ai-content")]
public sealed class ContentDecisionAppealController(
    IContentDecisionAppealService service) : ControllerBase
{
    [HttpGet("appeals")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> GetQueue(CancellationToken cancellationToken)
    {
        var actorUserId = User.GetUserId();
        if (actorUserId == 0) return Unauthorized();
        return Ok(await service.GetQueueAsync(actorUserId, cancellationToken));
    }

    [HttpGet("appeals/{appealId:guid}")]
    public Task<IActionResult> Get(
        Guid appealId, CancellationToken cancellationToken) => ExecuteAsync(actorUserId =>
            service.GetAsync(appealId, actorUserId, cancellationToken));

    [HttpPost("{contentRecordId:guid}/appeals")]
    public Task<IActionResult> Submit(
        Guid contentRecordId,
        SubmitContentDecisionAppealRequestDto request,
        CancellationToken cancellationToken) => ExecuteAsync(actorUserId =>
            service.SubmitAsync(contentRecordId, actorUserId, request, cancellationToken));

    [HttpPost("appeals/{appealId:guid}/assign")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public Task<IActionResult> Assign(
        Guid appealId,
        AssignContentDecisionAppealRequestDto request,
        CancellationToken cancellationToken) => ExecuteAsync(actorUserId =>
            service.AssignAsync(appealId, actorUserId, request, cancellationToken));

    [HttpPost("appeals/{appealId:guid}/decision")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public Task<IActionResult> Decide(
        Guid appealId,
        DecideContentDecisionAppealRequestDto request,
        CancellationToken cancellationToken) => ExecuteAsync(actorUserId =>
            service.DecideAsync(appealId, actorUserId, request, cancellationToken));

    [HttpPost("appeals/{appealId:guid}/evidence")]
    public Task<IActionResult> ProvideEvidence(
        Guid appealId,
        ProvideContentDecisionAppealEvidenceRequestDto request,
        CancellationToken cancellationToken) => ExecuteAsync(actorUserId =>
            service.ProvideEvidenceAsync(appealId, actorUserId, request, cancellationToken));

    private async Task<IActionResult> ExecuteAsync(
        Func<int, Task<ContentDecisionAppealDto>> action)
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
        catch (InvalidOperationException exception)
        {
            if (exception.Message is "CONTENT_APPEAL_VERSION_CONFLICT" or
                "APPEAL_ALREADY_EXISTS_FOR_VERSION")
                return Conflict(new { Code = exception.Message });
            return UnprocessableEntity(new { Code = exception.Message });
        }
    }
}

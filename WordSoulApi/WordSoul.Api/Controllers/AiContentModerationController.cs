using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using WordSoul.Api.Extensions;
using WordSoul.Api.Hubs;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Api.Controllers;

[ApiController]
[Route("api/admin/ai-content")]
[Authorize(Roles = "Admin,SuperAdmin")]
public sealed class AiContentModerationController(
    IAiContentModerationService service,
    IVocabularyAiCacheService aiCache,
    IAiVocabularyContentService aiContent,
    IAiContentCollaborationService collaboration,
    IHubContext<AiContentCollaborationHub> collaborationHub,
    ILogger<AiContentModerationController> logger) : ControllerBase
{
    [HttpGet("pending")]
    public async Task<IActionResult> GetPending(CancellationToken cancellationToken)
    {
        var actorUserId = User.GetUserId();
        if (actorUserId == 0) return Unauthorized();
        return Ok(await service.GetPendingAsync(actorUserId, cancellationToken));
    }

    [HttpPut("{id:guid}")]
    public Task<IActionResult> Edit(
        Guid id,
        EditAiContentRequestDto request,
        CancellationToken cancellationToken) => ExecuteAsync(actorUserId =>
            service.EditAsync(id, actorUserId, Mutation(
                    request.ExpectedRevision!.Value, request.ExpectedVersionDigest, request.EditLeaseToken,
                    request.RebaseConflictId, request.RebaseFromVersionDigest),
                request.Content, cancellationToken), id, cancellationToken);

    [HttpPost("{id:guid}/approve")]
    public Task<IActionResult> Approve(
        Guid id,
        ApproveAiContentRequestDto request,
        CancellationToken cancellationToken) => ExecuteAsync(actorUserId =>
            service.ApproveAsync(id, actorUserId, Mutation(
                    request.ExpectedRevision!.Value, request.ExpectedVersionDigest, request.EditLeaseToken),
                request.RightsCleared, request.ApprovalNotes, cancellationToken), id, cancellationToken);

    [HttpPost("{id:guid}/reject")]
    public Task<IActionResult> Reject(
        Guid id,
        RejectAiContentRequestDto request,
        CancellationToken cancellationToken) => ExecuteAsync(actorUserId =>
            service.RejectAsync(id, actorUserId, Mutation(
                    request.ExpectedRevision!.Value, request.ExpectedVersionDigest, request.EditLeaseToken),
                request.Reason, request.DecisionCategory, cancellationToken), id, cancellationToken);

    [HttpPost("{id:guid}/refresh")]
    public Task<IActionResult> Refresh(
        Guid id,
        RefreshAiContentRequestDto request,
        CancellationToken cancellationToken) => ExecuteAsync(actorUserId =>
            service.RefreshAsync(id, actorUserId, Mutation(
                request.ExpectedRevision!.Value, request.ExpectedVersionDigest, request.EditLeaseToken),
                cancellationToken), id, cancellationToken);

    [HttpGet("{id:guid}/collaboration")]
    public Task<IActionResult> GetCollaboration(
        Guid id,
        [FromHeader(Name = "X-Edit-Lease-Token")] string? leaseToken,
        CancellationToken cancellationToken) =>
        ExecuteCollaborationAsync(id, actorUserId => collaboration.GetAsync(
                id, actorUserId, leaseToken, cancellationToken),
            cancellationToken, broadcast: false);

    [HttpPost("{id:guid}/collaboration/acquire")]
    public Task<IActionResult> AcquireLease(
        Guid id, AiContentLeaseRequestDto request, CancellationToken cancellationToken) =>
        ExecuteCollaborationAsync(id, actorUserId => collaboration.AcquireAsync(
                id, actorUserId, request.LeaseToken, cancellationToken),
            cancellationToken);

    [HttpPost("{id:guid}/collaboration/heartbeat")]
    public Task<IActionResult> HeartbeatLease(
        Guid id, AiContentLeaseRequestDto request, CancellationToken cancellationToken) =>
        ExecuteCollaborationAsync(id, actorUserId => collaboration.HeartbeatAsync(
            id, actorUserId, request.LeaseToken, cancellationToken), cancellationToken);

    [HttpPost("{id:guid}/collaboration/release")]
    public Task<IActionResult> ReleaseLease(
        Guid id, AiContentLeaseRequestDto request, CancellationToken cancellationToken) =>
        ExecuteCollaborationAsync(id, actorUserId => collaboration.ReleaseAsync(
            id, actorUserId, request.LeaseToken, cancellationToken), cancellationToken);

    [HttpPost("{id:guid}/collaboration/force-release")]
    [Authorize(Roles = "SuperAdmin")]
    public Task<IActionResult> ForceReleaseLease(
        Guid id, ForceReleaseAiContentLeaseRequestDto request, CancellationToken cancellationToken) =>
        ExecuteCollaborationAsync(id, actorUserId => collaboration.ForceReleaseAsync(
            id, actorUserId, request.Reason, cancellationToken), cancellationToken);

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

    private async Task<IActionResult> ExecuteAsync(
        Func<int, Task<AiContentModerationDto>> action,
        Guid recordId,
        CancellationToken cancellationToken)
    {
        var actorUserId = User.GetUserId();
        if (actorUserId == 0) return Unauthorized();
        try
        {
            var result = await action(actorUserId);
            await TryBroadcastPresenceAsync(recordId, actorUserId);
            return Ok(result);
        }
        catch (UnauthorizedAccessException exception)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { Code = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { Code = exception.Message });
        }
        catch (AiContentConcurrencyConflictException exception)
        {
            return Conflict(new { Code = exception.Message, Conflict = exception.Conflict });
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { Code = "AI_CONTENT_VERSION_CONFLICT" });
        }
        catch (InvalidOperationException exception)
        {
            if (exception.Message is "AI_EDIT_LEASE_REQUIRED" or "AI_EDIT_LEASE_INVALID" or
                "AI_EDIT_LEASE_HELD_BY_ANOTHER_EDITOR")
                return Conflict(new { Code = exception.Message });
            return UnprocessableEntity(new { Code = exception.Message });
        }
    }

    private async Task<IActionResult> ExecuteCollaborationAsync(
        Guid recordId,
        Func<int, Task<AiContentCollaborationSnapshotDto>> action,
        CancellationToken cancellationToken,
        bool broadcast = true)
    {
        var actorUserId = User.GetUserId();
        if (actorUserId == 0) return Unauthorized();
        try
        {
            var result = await action(actorUserId);
            if (broadcast)
                await TryBroadcastSnapshotAsync(recordId, result);
            return Ok(result);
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
            return Conflict(new { Code = exception.Message });
        }
    }

    private async Task TryBroadcastPresenceAsync(Guid recordId, int actorUserId)
    {
        try
        {
            var snapshot = await collaboration.GetAsync(recordId, actorUserId, null, CancellationToken.None);
            await TryBroadcastSnapshotAsync(recordId, snapshot);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception,
                "AI content mutation completed, but presence refresh failed for record {RecordId}", recordId);
        }
    }

    private async Task TryBroadcastSnapshotAsync(
        Guid recordId, AiContentCollaborationSnapshotDto snapshot)
    {
        try
        {
            await collaborationHub.Clients.Group(AiContentCollaborationHub.GroupName(recordId))
                .SendAsync("AiContentPresenceChanged", PublicSnapshot(snapshot), CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception,
                "AI content collaboration changed, but presence broadcast failed for record {RecordId}", recordId);
        }
    }

    private static AiContentMutationContext Mutation(
        int expectedRevision,
        string expectedVersionDigest,
        string? leaseToken,
        Guid? rebaseConflictId = null,
        string? rebaseFromVersionDigest = null) => new(
        expectedRevision, expectedVersionDigest, leaseToken, rebaseConflictId, rebaseFromVersionDigest);

    private static AiContentCollaborationSnapshotDto PublicSnapshot(AiContentCollaborationSnapshotDto source) => new()
    {
        RecordId = source.RecordId,
        CollaborationAvailable = source.CollaborationAvailable,
        CanEdit = false,
        IsLeaseOwner = false,
        EditorUserId = source.EditorUserId,
        EditorDisplayName = source.EditorDisplayName,
        IssuedAtUtc = source.IssuedAtUtc,
        ExpiresAtUtc = source.ExpiresAtUtc,
        WarningCode = source.WarningCode
    };
}

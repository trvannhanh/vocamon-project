using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Interfaces.Services;

namespace WordSoulApi.Controllers;

[ApiController]
[Route("api/pronunciation-attempts/support-access-grants")]
[Authorize(Roles = "User")]
public sealed class PronunciationSupportAccessController(IPronunciationHistoryAccessService service)
    : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<PronunciationSupportAccessGrantDto>> Grant(
        [FromBody] CreatePronunciationSupportAccessGrantRequest request, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId == 0) return Unauthorized();
        var created = await service.GrantAsync(userId, request.VocabularyId, request.CaseReference,
            request.Purpose, request.DurationMinutes, ct);
        return Created($"/api/pronunciation-attempts/support-access-grants/{created.GrantId}", created);
    }

    [HttpDelete("{grantId:guid}")]
    public async Task<ActionResult<PronunciationSupportAccessGrantDto>> Revoke(
        Guid grantId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId == 0) return Unauthorized();
        return Ok(await service.RevokeAsync(userId, grantId, ct));
    }
}

public sealed class CreatePronunciationSupportAccessGrantRequest
{
    [Range(1, int.MaxValue)]
    public int VocabularyId { get; set; }

    [Required, StringLength(50, MinimumLength = 6)]
    [RegularExpression("^[A-Za-z0-9][A-Za-z0-9-]{5,49}$")]
    public string CaseReference { get; set; } = "";

    public PronunciationSupportPurpose Purpose { get; set; }

    [Range(5, 1440)]
    public int DurationMinutes { get; set; } = 60;
}

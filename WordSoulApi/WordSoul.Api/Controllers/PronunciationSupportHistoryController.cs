using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Interfaces.Services;

namespace WordSoulApi.Controllers;

[ApiController]
[Route("api/support/pronunciation-history")]
[Authorize(Policy = PronunciationHistoryAccessPolicy.PolicyName)]
public sealed class PronunciationSupportHistoryController(IPronunciationHistoryAccessService service)
    : ControllerBase
{
    [HttpGet("users/{subjectUserId:int}/vocabularies/{vocabularyId:int}")]
    public async Task<ActionResult<PronunciationSupportHistoryDto>> Get(
        [Range(1, int.MaxValue)] int subjectUserId,
        [Range(1, int.MaxValue)] int vocabularyId,
        [FromQuery] Guid grantId,
        [FromQuery] [Required, StringLength(50, MinimumLength = 6)] string caseReference,
        [FromQuery] PronunciationHistoryKind kind = PronunciationHistoryKind.All,
        [FromQuery] [Range(1, 100000)] int page = 1,
        [FromQuery] [Range(1, 50)] int pageSize = 20,
        CancellationToken ct = default)
    {
        var actorUserId = User.GetUserId();
        if (actorUserId == 0) return Unauthorized();
        return Ok(await service.GetForSupportAsync(actorUserId, subjectUserId, vocabularyId,
            grantId, caseReference, kind, page, pageSize, ct));
    }
}

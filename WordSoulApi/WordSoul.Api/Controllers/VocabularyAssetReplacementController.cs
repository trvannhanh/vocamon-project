using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,SuperAdmin")]
[Route("api/admin/vocabularies/{vocabularyId:int}/assets")]
public sealed class VocabularyAssetReplacementController(
    IVocabularyAssetReplacementService service) : ControllerBase
{
    [HttpPost("replace")]
    public async Task<IActionResult> Replace(
        int vocabularyId,
        ReplaceVocabularyAssetDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await service.ReplaceAsync(
                vocabularyId, User.GetUserId(), request, cancellationToken));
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
            var status = exception.Message is "IDEMPOTENCY_CONFLICT" or
                "VOCABULARY_ASSET_VERSION_CONFLICT" or
                "VOCABULARY_ASSET_CONCURRENT_WRITE_CONFLICT"
                ? StatusCodes.Status409Conflict
                : exception.Message is "ASSET_RIGHTS_NOT_CLEARED" or
                    "ASSET_MIME_TYPE_MISMATCH" or "INVALID_ASSET_KIND" or
                    "INVALID_ASSET_URI" or "INVALID_ASSET_SHA256" or
                    "ASSET_ID_REQUIRED" or "OPERATION_ID_REQUIRED"
                    ? StatusCodes.Status400BadRequest
                    : StatusCodes.Status422UnprocessableEntity;
            return StatusCode(status, new { Code = exception.Message });
        }
    }
}

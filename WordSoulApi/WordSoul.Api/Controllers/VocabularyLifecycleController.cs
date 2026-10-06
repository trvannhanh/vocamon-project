using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,SuperAdmin")]
[Route("api/admin/vocabularies/lifecycle")]
public sealed class VocabularyLifecycleController(IVocabularyLifecycleService service) : ControllerBase
{
    [HttpGet("{sourceVocabularyId:int}/impact")]
    public Task<IActionResult> ScanImpact(int sourceVocabularyId, CancellationToken cancellationToken) =>
        ExecuteAsync(() => service.ScanImpactAsync(sourceVocabularyId, cancellationToken));

    [HttpPost("{sourceVocabularyId:int}/deprecate")]
    public Task<IActionResult> Deprecate(int sourceVocabularyId, VocabularyLifecycleMutationDto request, CancellationToken cancellationToken) =>
        ExecuteMutationAsync(() => service.DeprecateAsync(sourceVocabularyId, User.GetUserId(), request, cancellationToken));

    [HttpPost("{sourceVocabularyId:int}/merge")]
    public Task<IActionResult> Merge(int sourceVocabularyId, VocabularyLifecycleMutationDto request, CancellationToken cancellationToken) =>
        ExecuteMutationAsync(() => service.MergeAsync(sourceVocabularyId, User.GetUserId(), request, cancellationToken));

    [HttpPost("{sourceVocabularyId:int}/sets/{vocabularySetId:int}/replace")]
    public Task<IActionResult> ReplaceInSet(int sourceVocabularyId, int vocabularySetId, ReplaceVocabularyInSetDto request, CancellationToken cancellationToken) =>
        ExecuteMutationAsync(() => service.ReplaceInSetAsync(sourceVocabularyId, vocabularySetId, User.GetUserId(), request, cancellationToken));

    [HttpPost("{sourceVocabularyId:int}/restore")]
    public Task<IActionResult> Restore(int sourceVocabularyId, VocabularyLifecycleMutationDto request, CancellationToken cancellationToken) =>
        ExecuteMutationAsync(() => service.RestoreAsync(sourceVocabularyId, User.GetUserId(), request, cancellationToken));

    private static async Task<IActionResult> ExecuteMutationAsync(Func<Task<VocabularyLifecycleResultDto>> action)
    {
        try { return new OkObjectResult(await action()); }
        catch (UnauthorizedAccessException exception)
        { return new ObjectResult(new { Code = exception.Message }) { StatusCode = StatusCodes.Status403Forbidden }; }
        catch (KeyNotFoundException exception)
        { return new NotFoundObjectResult(new { Code = exception.Message }); }
        catch (InvalidOperationException exception)
        {
            var status = exception.Message is "IDEMPOTENCY_CONFLICT" or
                "VOCABULARY_LIFECYCLE_VERSION_CONFLICT" or
                "VOCABULARY_LIFECYCLE_CONCURRENT_WRITE_CONFLICT"
                ? StatusCodes.Status409Conflict : StatusCodes.Status422UnprocessableEntity;
            return new ObjectResult(new { Code = exception.Message }) { StatusCode = status };
        }
    }

    private static async Task<IActionResult> ExecuteAsync<T>(Func<Task<T>> action)
    {
        try { return new OkObjectResult(await action()); }
        catch (KeyNotFoundException exception)
        { return new NotFoundObjectResult(new { Code = exception.Message }); }
    }
}

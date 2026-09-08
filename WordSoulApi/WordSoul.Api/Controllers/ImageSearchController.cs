using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Api.Controllers;

[ApiController]
[Route("api/image-search")]
[Authorize(Roles = "Admin,SuperAdmin,User")]
[EnableRateLimiting(RateLimitingExtensions.AiVocabulary)]
public sealed class ImageSearchController(IImageSearchService imageSearch) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] string query,
        [FromQuery] int limit = 5,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await imageSearch.SearchAsync(query, limit, cancellationToken);
            return result.Status switch
            {
                ImageSearchContract.Succeeded or ImageSearchContract.NoResults => Ok(result),
                ImageSearchContract.MalformedResponse => StatusCode(StatusCodes.Status502BadGateway, result),
                _ => StatusCode(StatusCodes.Status503ServiceUnavailable, result)
            };
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { Code = "IMAGE_SEARCH_QUERY_INVALID", Detail = exception.Message });
        }
    }
}

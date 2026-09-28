using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Api.Controllers;

[ApiController]
[Route("api/admin/ai-content/metrics")]
[Authorize(Roles = "Admin,SuperAdmin")]
public sealed class AiMetricsController(IAiMetricsService metricsService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] DateTime? periodStartUtc,
        [FromQuery] DateTime? periodEndUtc,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var start = periodStartUtc ?? new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = periodEndUtc ?? start.AddMonths(1);
        return Ok(await metricsService.GetAsync(
            NormalizeUtc(start), NormalizeUtc(end), cancellationToken));
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}

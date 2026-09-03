using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Api.Controllers;

[ApiController]
[Route("api/admin/pet-collection-metrics")]
[Authorize(Roles = "Admin,SuperAdmin")]
public sealed class PetCollectionMetricsController(IPetCollectionMetricsService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] DateTime windowFromUtc,
        [FromQuery] DateTime windowToUtc,
        CancellationToken ct) =>
        Ok(await service.GetMetricsAsync(windowFromUtc, windowToUtc, ct));

    [HttpGet("alerts")]
    public async Task<IActionResult> GetAlerts(
        [FromQuery] DateTime windowFromUtc,
        [FromQuery] DateTime windowToUtc,
        CancellationToken ct) =>
        Ok(await service.GetAlertsAsync(windowFromUtc, windowToUtc, ct));
}

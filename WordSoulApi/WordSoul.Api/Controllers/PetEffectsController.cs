using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Api.Controllers;

[ApiController]
[Route("api/pet-effects")]
[Authorize]
public sealed class PetEffectsController(IPetEffectCatalogService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetCatalog(CancellationToken ct) =>
        Ok(await service.GetCatalogAsync(ct));

    [HttpGet("{code}")]
    public async Task<IActionResult> GetByCode(string code, CancellationToken ct) =>
        Ok(await service.GetByCodeAsync(code, ct));

    [HttpGet("releases/{version}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> GetRelease(string version, CancellationToken ct) =>
        Ok(await service.GetReleaseAsync(version, ct));

    [HttpPost("releases")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> CreateRelease(CreatePetEffectReleaseRequestDto request, CancellationToken ct)
    {
        var actorUserId = User.GetUserId();
        if (actorUserId <= 0) return Unauthorized();
        var created = await service.CreateReleaseAsync(request, actorUserId, ct);
        return CreatedAtAction(nameof(GetRelease), new { version = created.Version }, created);
    }

    [HttpPost("releases/{version}/emergency-disable")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> EmergencyDisable(
        string version, EmergencyDisablePetEffectReleaseRequestDto request, CancellationToken ct)
    {
        var actorUserId = User.GetUserId();
        if (actorUserId <= 0) return Unauthorized();
        return Ok(await service.EmergencyDisableAsync(version, request, actorUserId, ct));
    }

    [HttpPost("compose-preview")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> ComposePreview(ComposePetEffectsRequestDto request, CancellationToken ct) =>
        Ok(await service.ComposeAsync(request, ct));

    [HttpPost("balance-simulation")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> SimulateBalance(
        PetEffectBalanceSimulationRequestDto request,
        CancellationToken ct) =>
        Ok(await service.SimulateBalanceAsync(request, ct));
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

    [HttpPost]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> Create(UpsertPetEffectDefinitionDto request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetByCode), new { code = created.Code }, created);
    }

    [HttpPost("compose-preview")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> ComposePreview(ComposePetEffectsRequestDto request, CancellationToken ct) =>
        Ok(await service.ComposeAsync(request, ct));
}

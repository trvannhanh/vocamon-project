using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Api.Extensions;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/vocabulary-sets/{setId:int}/mutation-state")]
public sealed class SetMutationStateController(ISetMutationStateService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(int setId, CancellationToken ct) => Ok(await service.GetAsync(
        setId, User.GetUserId(), User.IsInRole("Admin") || User.IsInRole("SuperAdmin"), ct));
}

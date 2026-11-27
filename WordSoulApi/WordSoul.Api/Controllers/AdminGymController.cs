using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.DTOs.Gym;
using WordSoul.Application.Interfaces;
using WordSoul.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace WordSoul.Api.Controllers
{
    [Route("api/admin/gyms")]
    [ApiController]
    [EnableCors("AllowFrontend")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public class AdminGymController : ControllerBase
    {
        private readonly IGymLeaderService _gymService;

        public AdminGymController(IGymLeaderService gymService)
        {
            _gymService = gymService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllGyms()
        {
            var gyms = await _gymService.AdminGetAllGymsAsync();
            return Ok(gyms);
        }

        [HttpPost]
        public async Task<IActionResult> CreateGym([FromBody] AdminCreateGymDto dto, CancellationToken ct = default)
        {
            if (dto == null) return BadRequest("Gym data is required.");
            try
            {
                var created = await _gymService.AdminCreateGymAsync(dto, ct);
                return CreatedAtAction(nameof(GetAllGyms), new { id = created.Id }, created);
            }
            catch (KeyNotFoundException ex) { return NotFound(new { Message = ex.Message }); }
            catch (ArgumentException ex) { return BadRequest(new { Message = ex.Message }); }
            catch (WordSoul.Domain.Policies.RoomDependencyGraphValidationException ex) { return Conflict(new { ex.Code, ex.Message, ex.RoomIds }); }
            catch (InvalidOperationException ex) { return UnprocessableEntity(new { Code = ex.Message }); }
        }

        [HttpPost("bulk")]
        public async Task<IActionResult> CreateGymsBulk([FromBody] BulkCreateGymsRequestDto request, CancellationToken ct = default)
        {
            if (request == null || request.Gyms.Count == 0)
                return BadRequest("Gyms list is required.");

            var result = await _gymService.AdminCreateGymsBulkAsync(request, ct);
            if (!request.DryRun && result.FailedCount > 0)
                return UnprocessableEntity(result);
            return Ok(result);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateGym(int id, [FromBody] GymUpdateDto dto, CancellationToken ct = default)
        {
            try
            {
                var gym = await _gymService.AdminUpdateGymAsync(id, dto, ct);
                return Ok(gym);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return UnprocessableEntity(new { Code = ex.Message });
            }
        }

        [HttpPut("{id}/pets")]
        public async Task<IActionResult> SetGymPets(int id, [FromBody] UpdateGymPetsDto dto, CancellationToken ct = default)
        {
            if (dto == null) return BadRequest("Pets payload is required.");
            try
            {
                var gym = await _gymService.AdminSetGymPetsAsync(id, dto, ct);
                return Ok(gym);
            }
            catch (KeyNotFoundException ex) { return NotFound(new { Message = ex.Message }); }
            catch (ArgumentException ex) { return BadRequest(new { Message = ex.Message }); }
            catch (InvalidOperationException ex) { return UnprocessableEntity(new { Code = ex.Message }); }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOrDeactivateGym(int id, CancellationToken ct = default)
        {
            try
            {
                var (deleted, deactivated) = await _gymService.AdminDeleteOrDeactivateGymAsync(id, ct);
                return Ok(new { id, deleted, deactivated });
            }
            catch (KeyNotFoundException ex) { return NotFound(new { Message = ex.Message }); }
            catch (InvalidOperationException ex) { return Conflict(new { Message = ex.Message }); }
        }

        [HttpPut("{id}/dependency")]
        public async Task<IActionResult> UpdateRoomDependency(
            int id,
            [FromBody] RoomDependencyUpdateDto dto)
        {
            try
            {
                return Ok(await _gymService.AdminUpdateRoomDependencyAsync(id, dto));
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (WordSoul.Domain.Policies.RoomDependencyGraphValidationException ex)
            {
                return Conflict(new { ex.Code, ex.Message, ex.RoomIds });
            }
        }
    }
}

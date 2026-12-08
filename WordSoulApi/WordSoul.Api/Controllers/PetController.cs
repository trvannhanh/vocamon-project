using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Services;
using WordSoul.Application.Exceptions;
using WordSoul.Domain.Enums;

namespace WordSoul.Api.Controllers
{
    [Route("api/pets")]
    [ApiController]
    [EnableCors("AllowFrontend")]
    public class PetController : ControllerBase
    {
        private readonly IPetService _petService;
        private readonly IUserOwnedPetService _userOwnedPetService;
        private readonly IPetBuffService _petBuffService;
        public PetController(IPetService petService, IUserOwnedPetService userOwnedPetService, IPetBuffService petBuffService)
        {
            _petService = petService;
            _userOwnedPetService = userOwnedPetService;
            _petBuffService = petBuffService;
        }


        //------------------------------ POST -----------------------------------

        // POST: api/pets : Tạo pet mới
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPost]
        public async Task<IActionResult> CreatePet([FromForm] CreatePetDto petDto)
        {
            if (petDto == null)
            {
                return BadRequest("Pet data is required.");
            }

            var createdPet = await _petService.CreatePetAsync(petDto);
            return CreatedAtAction(nameof(GetPetById), new { id = createdPet.Id }, createdPet);
        }

        // POST: api/pets/bulk : Tạo nhiều pet
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPost("bulk")]
        public async Task<IActionResult> CreatePetsBulk([FromBody] BulkCreatePetDto bulkDto)
        {
            if (bulkDto == null || !bulkDto.Pets.Any()) return BadRequest("Danh sách pet rỗng.");
            var createdPets = await _petService.CreatePetsBulkAsync(bulkDto);
            return Ok(createdPets);
        }

        // POST: api/pets/bulk-import : Nhập JSON hàng loạt hỗ trợ giải đồ thị tiến hóa nội bộ & DryRun
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPost("bulk-import")]
        public async Task<IActionResult> CreatePetsCatalogBulk(
            [FromBody] BulkCreatePetsRequestDto request,
            CancellationToken cancellationToken)
        {
            if (request == null || request.Pets.Count == 0)
                return BadRequest("Danh sách pet rỗng.");

            var result = await _petService.CreatePetsCatalogBulkAsync(request, cancellationToken);
            if (!request.DryRun && result.FailedCount > 0)
                return UnprocessableEntity(result);
            return Ok(result);
        }

        [Authorize(Roles = "User")]
        [HttpPost("duplicate-claims/{claimId:guid}/resolve")]
        public async Task<IActionResult> ResolveDuplicateClaim(
            Guid claimId,
            [FromBody] ResolvePetDuplicateDto request,
            CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            var result = await _userOwnedPetService.ResolveDuplicatePetAsync(
                userId, claimId, request, cancellationToken);
            return Ok(result);
        }


        // Compatibility endpoint: award a one-off pet XP amount; it does not evolve the pet.
        [Authorize(Roles = "User")]
        [HttpPost("{petId:int}/upgrade")]
        public async Task<IActionResult> UpgradePet(int petId)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            var result = await _userOwnedPetService.UpgradePetForUserAsync(userId, petId);
            if (result == null) return BadRequest("Upgrade failed. Check if the pet is owned or max level reached.");
            return Ok(result);
        }

        [Authorize(Roles = "User")]
        [HttpGet("owned/{userOwnedPetId:int}/evolution-preview")]
        public async Task<IActionResult> PreviewEvolution(
            int userOwnedPetId,
            CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            return Ok(await _userOwnedPetService.PreviewPetEvolutionAsync(
                userId, userOwnedPetId, cancellationToken));
        }

        [Authorize(Roles = "User")]
        [HttpPost("owned/{userOwnedPetId:int}/evolve")]
        public async Task<IActionResult> EvolvePet(
            int userOwnedPetId,
            [FromBody] EvolvePetRequestDto request,
            CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            return Ok(await _userOwnedPetService.EvolvePetAsync(
                userId, userOwnedPetId, request, cancellationToken));
        }

        ////------------------------------ GET -----------------------------------
        // GET: api/pets : Lấy tất cả pet theo người dùng
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpGet]
        public async Task<IActionResult> GetAllPets(
            string? name,
            PetRarity? rarity,
            PetType? type,
            bool? isOwned,
            int? vocabularySetId,
            int pageNumber = 1,
            int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            var pets = await _petService.GetAllPetsAsync(
                userId,
                name,
                rarity,
                type,
                isOwned,
                vocabularySetId,
                pageNumber,
                pageSize,
                cancellationToken);

            return Ok(pets);
        }

        // GET: api/pets/admin : Lấy danh sách Pet đầy đủ cho Admin (kèm Order, IsActive, ImageRights)
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpGet("admin")]
        public async Task<IActionResult> AdminGetAllPets(
            string? name = null,
            PetRarity? rarity = null,
            PetType? type = null,
            bool? isActive = null,
            int pageNumber = 1,
            int pageSize = 200,
            string? sortBy = null,
            CancellationToken cancellationToken = default)
        {
            var pets = await _petService.AdminGetAllPetsAsync(
                name, rarity, type, isActive, pageNumber, pageSize, sortBy, cancellationToken);
            return Ok(pets);
        }

        // GET: api/pets/{id} : Lấy pet theo ID
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetPetById(int id)
        {

            var pet = await _petService.GetPetByIdAsync(id);
            if (pet == null) return NotFound();
            return Ok(pet);

        }

        // GET: api/pets/{id}/detail : Lấy chi tiết pet cho người dùng
        [Authorize(Roles = "User")]
        [HttpGet("{petId}/details")]
        public async Task<IActionResult> GetPetDetail(int petId)
        {
            // Lấy userId từ token
            var userId = User.GetUserId();
            // Nếu userId không hợp lệ, trả về lỗi Unauthorized
            if (userId == 0) return Unauthorized();

            var pet = await _petService.GetPetDetailAsync(userId, petId);
            if (pet == null) return NotFound();
            return Ok(pet);

        }

        /// GET: api/pets/active-buff
        /// Trả về buff info của active pet hiện tại của user.
        [Authorize(Roles = "User")]
        [HttpGet("active-buff")]
        public async Task<IActionResult> GetActivePetBuff(CancellationToken cancellationToken = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            var buff = await _petBuffService.GetActivePetBuffAsync(userId, cancellationToken);
            if (buff == null)
                return Ok(null); // User chua có active pet ở frontend tự handle

            return Ok(buff);
        }

        [Authorize(Roles = "User")]
        [HttpGet("collection")]
        public async Task<IActionResult> GetCollection(CancellationToken cancellationToken = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            return Ok(await _userOwnedPetService.GetCollectionAsync(userId, cancellationToken));
        }


        //------------------------------ PUT -----------------------------------

        //PUT: api/pets/{id} : Cập nhật pet theo ID
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdatePet(int id, [FromForm] UpdatePetDto petDto)
        {
            if (petDto == null) return BadRequest("Pet data is required.");

            var updatedPet = await _petService.UpdatePetAsync(id, petDto);
            if (updatedPet == null) return NotFound();
            return Ok(updatedPet);
        }

        // PUT: api/pets/bulk : Cập nhật nhiều pet
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPut("bulk")]
        public async Task<IActionResult> UpdatePetsBulk([FromBody] List<UpdatePetDto> pets)
        {
            if (pets == null || !pets.Any()) return BadRequest("Danh sách pet rỗng.");
            var updatedPets = await _petService.UpdatePetsBulkAsync(pets);
            return Ok(updatedPets);
        }

        // PATCH: api/pets/catalog/order : Cập nhật nhanh Order hiển thị cho 1 hoặc nhiều Pet
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPatch("catalog/order")]
        public async Task<IActionResult> UpdatePetCatalogOrders(
            [FromBody] UpdatePetCatalogOrdersRequestDto request,
            CancellationToken cancellationToken = default)
        {
            if (request == null || request.Items.Count == 0)
                return BadRequest(new { Message = "Order items are required." });

            try
            {
                var updated = await _petService.UpdatePetCatalogOrdersAsync(request, cancellationToken);
                return Ok(updated);
            }
            catch (KeyNotFoundException ex) { return NotFound(new { Message = ex.Message }); }
            catch (ArgumentException ex) { return BadRequest(new { Message = ex.Message }); }
        }

        // PATCH: api/pets/owned/{id}/active: select an owned pet with retry-safe operation identity
        [Authorize(Roles = "User")]
        [HttpPatch("owned/{id:int}/active")]
        public async Task<IActionResult> SelectActivePet(
            int id,
            [FromBody] SelectActivePetRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();

            var result = await _userOwnedPetService.SelectActivePetAsync(
                userId, id, request, cancellationToken);
            return Ok(result);
        }

        [Authorize(Roles = "User")]
        [HttpPatch("owned/{id:int}/favorite")]
        public async Task<IActionResult> SetFavorite(
            int id,
            [FromBody] SetPetFavoriteRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            return Ok(await _userOwnedPetService.SetFavoriteAsync(
                userId, id, request, cancellationToken));
        }

        [Authorize(Roles = "User")]
        [HttpPatch("collection/order")]
        public async Task<IActionResult> ReorderCollection(
            [FromBody] ReorderPetCollectionRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var userId = User.GetUserId();
            if (userId == 0) return Unauthorized();
            return Ok(await _userOwnedPetService.ReorderCollectionAsync(
                userId, request, cancellationToken));
        }

        //------------------------------ DELETE -----------------------------------

        // GET: api/pets/{id}/assets : Active visual asset slots (Base, Avatar, IdleSprite)
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpGet("{id:int}/assets")]
        public async Task<IActionResult> GetPetVisualAssets(int id, CancellationToken cancellationToken = default)
        {
            var assets = await _petService.GetPetVisualAssetsAsync(id, cancellationToken);
            return Ok(assets);
        }

        // PUT: api/pets/{id}/assets/{slot} : Upload or rotate a specific Pet visual slot
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPut("{id:int}/assets/{slot}")]
        public async Task<IActionResult> UpsertPetImageSlot(
            int id,
            PetImageSlot slot,
            [FromForm] UpsertPetImageSlotDto dto,
            CancellationToken cancellationToken = default)
        {
            if (dto == null) return BadRequest("Asset payload is required.");
            try
            {
                var updated = await _petService.UpsertPetImageSlotAsync(id, slot, dto, cancellationToken);
                return Ok(updated);
            }
            catch (KeyNotFoundException ex) { return NotFound(new { Message = ex.Message }); }
            catch (ArgumentException ex) { return BadRequest(new { Message = ex.Message }); }
        }

        // DELETE: api/pets/{id}/assets/{slot} : Clear an optional Pet visual slot (Avatar, IdleSprite)
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpDelete("{id:int}/assets/{slot}")]
        public async Task<IActionResult> DeletePetImageSlot(
            int id,
            PetImageSlot slot,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var removed = await _petService.DeletePetImageSlotAsync(id, slot, cancellationToken);
                return removed ? NoContent() : NotFound();
            }
            catch (KeyNotFoundException ex) { return NotFound(new { Message = ex.Message }); }
            catch (ArgumentException ex) { return BadRequest(new { Message = ex.Message }); }
        }

        // DELETE: api/pets/{id} : Xóa pet theo ID
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePet(int id)
        {
            var result = await _petService.DeletePetAsync(id);
            if (!result) return NotFound();
            return NoContent();
        }

        // DELETE: api/pets/bulk : Xóa nhiều pet
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpDelete("bulk")]
        public async Task<IActionResult> DeletePetsBulk([FromBody] List<int> petIds)
        {
            if (petIds == null || !petIds.Any()) return BadRequest("Danh sách ID rỗng.");
            var result = await _petService.DeletePetsBulkAsync(petIds);
            return result ? NoContent() : BadRequest("Xóa thất bại.");
        }

    }
}

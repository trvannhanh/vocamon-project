using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Enums;

namespace WordSoul.Api.Controllers
{
    [Route("api/vocabularies")]
    [ApiController]
    [EnableCors("AllowFrontend")]
    public class VocabularyController : ControllerBase
    {
        private readonly IVocabularyService _vocabularyService;
        private readonly ISetVocabularyService _setVocabularyService;
        private readonly IUploadAssetsService _uploadAssetsService;
        private readonly ILogger<VocabularyController> _logger;
        public VocabularyController(IVocabularyService vocabularyService, IUploadAssetsService uploadAssetsService, ILogger<VocabularyController> logger, ISetVocabularyService setVocabularyService)
        {
            _vocabularyService = vocabularyService;
            _uploadAssetsService = uploadAssetsService;
            _logger = logger;
            _setVocabularyService = setVocabularyService;
        }

        //------------------------------ POST -----------------------------------------
        // POST: api/vocabularies : Tạo từ vựng mới
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPost]
        public async Task<IActionResult> CreateVocabulary([FromForm] CreateVocabularyDto vocabularyDto)
        {
            if (vocabularyDto == null)
            {
                return BadRequest("Vocabulary data is required.");
            }

            try
            {
                string? imageUrl = null;
                string? publicId = null;

                // Upload ảnh nếu có
                if (vocabularyDto.ImageFile != null && vocabularyDto.ImageFile.Length > 0)
                {
                    // public ID dùng để xóa ảnh (rollback) sau này nếu cần
                    (imageUrl, publicId) = await _uploadAssetsService.UploadImageAsync(vocabularyDto.ImageFile, "vocabularies");
                }

                // Gọi service để tạo Vocabulary
                var createdVocabularySet = await _vocabularyService.CreateVocabularyAsync(vocabularyDto, imageUrl);

                return CreatedAtAction(nameof(GetVocabularyById), new { id = createdVocabularySet.Id }, createdVocabularySet);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "An error occurred while creating the vocabulary set.", Error = ex.Message });
            }
        }

        // POST: api/vocabularies/bulk : Tạo/cập nhật hàng loạt từ vựng (JSON/CSV, hỗ trợ DryRun và AttachToSetId)
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPost("bulk")]
        public async Task<IActionResult> CreateVocabulariesBulk(
            [FromBody] BulkCreateVocabulariesRequestDto request,
            CancellationToken cancellationToken = default)
        {
            if (request == null || request.Items.Count == 0)
                return BadRequest("Vocabulary items list is required.");

            var result = await _vocabularyService.CreateVocabulariesBulkAsync(request, cancellationToken);
            if (!request.DryRun && result.FailedCount > 0)
                return UnprocessableEntity(result);
            return Ok(result);
        }

        // POST: api/vocabulary-sets/{setId}/vocabularies : Thêm từ vựng vào bộ từ vựng
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPost("{setId}/vocabularies")]
        public async Task<IActionResult> AddVocabularyToSet(int setId, [FromForm] CreateVocabularyInSetDto vocabularyDto)
        {
            if (vocabularyDto == null)
            {
                return BadRequest("Vocabulary data is required.");
            }

            try
            {
                string? imageUrl = null;
                string? publicId = null;

                if (vocabularyDto.ImageFile != null && vocabularyDto.ImageFile.Length > 0)
                {
                    (imageUrl, publicId) = await _uploadAssetsService.UploadImageAsync(vocabularyDto.ImageFile, "vocabularies");
                }

                var createdVocabulary = await _setVocabularyService.AddVocabularyToSetAsync(setId, vocabularyDto, imageUrl);
                if (createdVocabulary == null) return NotFound("Vocabulary set not found.");

                return CreatedAtAction(nameof(GetVocabularyById), new { id = createdVocabulary.Id }, createdVocabulary);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "An error occurred while adding vocabulary.", Error = ex.Message });
            }
        }

        // POST: api/vocabularies/search : Tìm kiếm từ vựng theo danh sách từ
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpPost("search")]
        public async Task<IActionResult> SearchVocabularies(SearchVocabularyDto searchDto)
        {
            if (searchDto == null || searchDto.Words == null || !searchDto.Words.Any())
                return BadRequest("Vocabulary List are required");

            var vocabularies = await _vocabularyService.GetVocabulariesByWordsAsync(searchDto);
            return Ok(vocabularies);
        }

        //------------------------------ GET -----------------------------------------

        // GET: api/vocabularies : Lấy tất cả từ vựng
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpGet]
        public async Task<IActionResult> GetAllVocabularies(string? word, string? meaning, PartOfSpeech? partOfSpeech, CEFRLevel? cEFRLevel, int pageNumber = 1, int pageSize = 10)
        {
            var vocabularies = await _vocabularyService.GetAllVocabulariesAsync(word, meaning, partOfSpeech, cEFRLevel, pageNumber, pageSize);
            return Ok(vocabularies);
        }

        // GET: api/vocabularies/{id} : Lấy từ vựng theo ID
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetVocabularyById(int id)
        {
            var vocabulary = await _vocabularyService.GetVocabularyByIdAsync(id);
            if (vocabulary == null) return NotFound();
            return Ok(vocabulary);
        }

        // GET: api/vocabulary-sets/{setId}/vocabularies : Lấy danh sách từ vựng trong bộ từ vựng
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpGet("{setId}/vocabularies")]
        public async Task<IActionResult> GetVocabulariesInSet(int setId, int pageNumber = 1, int pageSize = 10)
        {
            if (pageNumber < 1 || pageSize < 1) return BadRequest("Invalid pagination parameters.");

            var result = await _setVocabularyService.GetVocabulariesInSetAsync(setId, pageNumber, pageSize);

            return Ok(result);
        }


        //------------------------------ UPDATE -----------------------------------------

        // PUT: api/vocabularies/{id} : Cập nhật từ vựng theo ID
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateVocabulary(int id, [FromForm] CreateVocabularyDto vocabularyDto)
        {
            if (vocabularyDto == null)
            {
                return BadRequest("Vocabulary data is required.");
            }

            try
            {
                string? imageUrl = null;
                string? publicId = null;

                // Upload ảnh nếu có
                if (vocabularyDto.ImageFile != null && vocabularyDto.ImageFile.Length > 0)
                {
                    // public ID dùng để xóa ảnh (rollback) sau này nếu cần
                    (imageUrl, publicId) = await _uploadAssetsService.UploadImageAsync(vocabularyDto.ImageFile, "vocabularies");
                }

                // Gọi service để cập nhật Vocabulary
                var updatedVocabulary = await _vocabularyService.UpdateVocabularyAsync(id, vocabularyDto, imageUrl);
                if (updatedVocabulary == null) return NotFound();
                return Ok(updatedVocabulary);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "An error occurred while creating the vocabulary set.", Error = ex.Message });
            }
        }

        //------------------------------ DELETE -----------------------------------------
        // DELETE: api/vocabularies/{id} : Xóa từ vựng theo ID
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpDelete("{id}")]
        public IActionResult DeleteVocabulary(int id)
        {
            return StatusCode(StatusCodes.Status410Gone, new
            {
                Code = "PHYSICAL_DELETE_RETIRED_USE_LIFECYCLE_API",
                VocabularyId = id,
                LifecycleEndpoint = $"/api/admin/vocabularies/lifecycle/{id}/impact"
            });
        }


        // DELETE: api/vocabulary-sets/{setId}/vocabularies/{vocabId} : Xóa từ vựng khỏi bộ từ vựng
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpDelete("{setId}/vocabularies/{vocabId}")]
        public async Task<IActionResult> RemoveVocabularyFromSet(int setId, int vocabId)
        {
            var result = await _setVocabularyService.RemoveVocabularyFromSetAsync(setId, vocabId);
            if (!result) return NotFound("Vocabulary or set not found.");
            return NoContent();
        }

        

    }
}
    

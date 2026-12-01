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
        private readonly IUploadAssetsService _uploadAssetsService;
        private readonly ILogger<VocabularyController> _logger;
        public VocabularyController(IVocabularyService vocabularyService, IUploadAssetsService uploadAssetsService, ILogger<VocabularyController> logger)
        {
            _vocabularyService = vocabularyService;
            _uploadAssetsService = uploadAssetsService;
            _logger = logger;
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

            string? imageUrl = null;
            if (vocabularyDto.ImageFile != null && vocabularyDto.ImageFile.Length > 0)
            {
                (imageUrl, _) = await _uploadAssetsService.UploadImageAsync(vocabularyDto.ImageFile, "vocabularies");
            }

            var createdVocabularySet = await _vocabularyService.CreateVocabularyAsync(vocabularyDto, imageUrl);
            return CreatedAtAction(nameof(GetVocabularyById), new { id = createdVocabularySet.Id }, createdVocabularySet);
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

        // POST: api/vocabularies/lookup : Tra cứu từ vựng theo danh sách từ
        [Authorize(Roles = "Admin,SuperAdmin,User")]
        [HttpPost("lookup")]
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
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetVocabularyById(int id)
        {
            var vocabulary = await _vocabularyService.GetVocabularyByIdAsync(id);
            if (vocabulary == null) return NotFound();
            return Ok(vocabulary);
        }


        //------------------------------ UPDATE -----------------------------------------

        // PUT: api/vocabularies/{id} : Cập nhật từ vựng theo ID
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateVocabulary(int id, [FromForm] CreateVocabularyDto vocabularyDto)
        {
            if (vocabularyDto == null)
            {
                return BadRequest("Vocabulary data is required.");
            }

            string? imageUrl = null;
            if (vocabularyDto.ImageFile != null && vocabularyDto.ImageFile.Length > 0)
            {
                (imageUrl, _) = await _uploadAssetsService.UploadImageAsync(vocabularyDto.ImageFile, "vocabularies");
            }

            var updatedVocabulary = await _vocabularyService.UpdateVocabularyAsync(id, vocabularyDto, imageUrl);
            if (updatedVocabulary == null) return NotFound();
            return Ok(updatedVocabulary);
        }

        //------------------------------ DELETE -----------------------------------------
        // DELETE: api/vocabularies/{id} : Xóa từ vựng theo ID
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpDelete("{id:int}")]
        public IActionResult DeleteVocabulary(int id)
        {
            return StatusCode(StatusCodes.Status410Gone, new
            {
                Code = "PHYSICAL_DELETE_RETIRED_USE_LIFECYCLE_API",
                VocabularyId = id,
                LifecycleEndpoint = $"/api/admin/vocabularies/lifecycle/{id}/impact"
            });
        }
    }
}
    

using Microsoft.Extensions.Logging;
using WordSoul.Application.DTOs.Common;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services
{
    public class VocabularyService : IVocabularyService
    {
        private readonly IUnitOfWork _uow;
        private readonly ILogger<VocabularyService> _logger;

        public VocabularyService(
            IUnitOfWork uow,
            ILogger<VocabularyService> logger)
        {
            _uow = uow;
            _logger = logger;
        }

        // ============================================================================
        // CREATE
        // ============================================================================

        /// <summary>
        /// Tạo từ vựng mới (dùng cho admin).
        /// </summary>
        public async Task<AdminVocabularyDto> CreateVocabularyAsync(
            CreateVocabularyDto dto,
            string? imageUrl,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Word))
                throw new ArgumentException("Word is required.", nameof(dto.Word));

            _logger.LogInformation("Creating new vocabulary: {Word}", dto.Word);

            var vocabulary = new Vocabulary
            {
                Word = dto.Word.Trim(),
                Meaning = dto.Meaning?.Trim(),
                Pronunciation = dto.Pronunciation?.Trim(),
                PartOfSpeech = dto.PartOfSpeech,
                CEFRLevel = dto.CEFRLevel,
                Description = dto.Description?.Trim(),
                ExampleSentence = dto.ExampleSentence?.Trim(),
                ImageUrl = imageUrl,
                PronunciationUrl = dto.PronunciationUrl?.Trim(),
                QualityScore = dto.QualityScore,
                RightsCleared = dto.RightsCleared
            };

            await _uow.Vocabulary.CreateVocabularyAsync(vocabulary, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Vocabulary created with ID {Id}", vocabulary.Id);

            return MapToAdminDto(vocabulary);
        }

        public async Task<BulkOperationResultDto<AdminVocabularyDto>> CreateVocabulariesBulkAsync(
            BulkCreateVocabulariesRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var result = new BulkOperationResultDto<AdminVocabularyDto>
            {
                DryRun = request.DryRun,
                TotalSubmitted = request.Items.Count
            };

            if (request.Items.Count == 0)
                return result;

            if (request.AttachToSetId.HasValue)
            {
                var targetSet = await _uow.VocabularySet.GetVocabularySetByIdAsync(request.AttachToSetId.Value, cancellationToken);
                if (targetSet == null)
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = -1,
                        Key = request.AttachToSetId.Value.ToString(),
                        ErrorCode = "VOCABULARY_SET_NOT_FOUND",
                        Message = $"Target VocabularySet ID {request.AttachToSetId.Value} does not exist."
                    });
                    result.FailedCount = 1;
                    return result;
                }
            }

            var candidateWords = request.Items
                .Where(x => !string.IsNullOrWhiteSpace(x.Word))
                .Select(x => x.Word.Trim().ToLowerInvariant())
                .Distinct()
                .ToList();

            var existingVocabs = await _uow.Vocabulary.GetAllByNormalizedWordsAsync(candidateWords, cancellationToken);
            var existingByKey = existingVocabs
                .Where(v => !string.IsNullOrWhiteSpace(v.Word))
                .GroupBy(v => BuildWordKey(v.Word!, v.PartOfSpeech), StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

            var existingSetVocabIds = request.AttachToSetId.HasValue
                ? (await _uow.SetVocabulary.GetVocabularyIdsInSetAsync(request.AttachToSetId.Value, cancellationToken)).ToHashSet()
                : [];

            var seenInBatch = new HashSet<string>(StringComparer.Ordinal);
            var toCreate = new List<Vocabulary>();
            var toUpdate = new List<Vocabulary>();
            var attachCandidates = new List<Vocabulary>();

            for (var index = 0; index < request.Items.Count; index++)
            {
                var item = request.Items[index];
                if (string.IsNullOrWhiteSpace(item.Word) || string.IsNullOrWhiteSpace(item.Meaning))
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = index,
                        Key = item.Word,
                        ErrorCode = "MISSING_REQUIRED_FIELDS",
                        Message = "Word and Meaning are required."
                    });
                    continue;
                }

                var normalizedKey = BuildWordKey(item.Word, item.PartOfSpeech);
                if (!seenInBatch.Add(normalizedKey))
                {
                    result.Errors.Add(new BulkOperationRowErrorDto
                    {
                        RowIndex = index,
                        Key = item.Word,
                        ErrorCode = "DUPLICATE_IN_BATCH",
                        Message = $"Duplicate entry for '{item.Word.Trim()}' ({item.PartOfSpeech}) in batch."
                    });
                    continue;
                }

                if (existingByKey.TryGetValue(normalizedKey, out var existing))
                {
                    switch (request.DuplicateStrategy)
                    {
                        case BulkVocabularyDuplicateStrategy.Fail:
                            result.Errors.Add(new BulkOperationRowErrorDto
                            {
                                RowIndex = index,
                                Key = item.Word,
                                ErrorCode = "VOCABULARY_ALREADY_EXISTS",
                                Message = $"Vocabulary '{item.Word.Trim()}' ({item.PartOfSpeech}) already exists (ID {existing.Id})."
                            });
                            break;

                        case BulkVocabularyDuplicateStrategy.Skip:
                            result.SkippedCount++;
                            if (request.AttachToSetId.HasValue && existing.RetirementStatus == VocabularyRetirementStatus.Active)
                                attachCandidates.Add(existing);
                            break;

                        case BulkVocabularyDuplicateStrategy.Update:
                            existing.Meaning = item.Meaning.Trim();
                            existing.Pronunciation = item.Pronunciation?.Trim() ?? existing.Pronunciation;
                            existing.CEFRLevel = item.CEFRLevel;
                            existing.Description = item.Description?.Trim() ?? existing.Description;
                            existing.ExampleSentence = item.ExampleSentence?.Trim() ?? existing.ExampleSentence;
                            existing.ImageUrl = item.ImageUrl?.Trim() ?? existing.ImageUrl;
                            existing.PronunciationUrl = item.PronunciationUrl?.Trim() ?? existing.PronunciationUrl;
                            existing.QualityScore = item.QualityScore;
                            existing.RightsCleared = item.RightsCleared;
                            if (item.MarkPublished)
                                existing.PublicationStatus = VocabularyPublicationStatus.Published;
                            toUpdate.Add(existing);
                            if (existing.RetirementStatus == VocabularyRetirementStatus.Active)
                                attachCandidates.Add(existing);
                            break;
                    }
                    continue;
                }

                var created = new Vocabulary
                {
                    Word = item.Word.Trim(),
                    Meaning = item.Meaning.Trim(),
                    Pronunciation = item.Pronunciation?.Trim(),
                    PartOfSpeech = item.PartOfSpeech,
                    CEFRLevel = item.CEFRLevel,
                    Description = item.Description?.Trim(),
                    ExampleSentence = item.ExampleSentence?.Trim(),
                    ImageUrl = item.ImageUrl?.Trim(),
                    PronunciationUrl = item.PronunciationUrl?.Trim(),
                    QualityScore = item.QualityScore,
                    RightsCleared = item.RightsCleared,
                    PublicationStatus = item.MarkPublished
                        ? VocabularyPublicationStatus.Published
                        : VocabularyPublicationStatus.Draft
                };
                toCreate.Add(created);
                attachCandidates.Add(created);
            }

            result.FailedCount = result.Errors.Count;
            if (request.DryRun || result.Errors.Count > 0)
            {
                if (request.DryRun && result.Errors.Count == 0)
                {
                    result.CreatedItems = toCreate.Select(MapToAdminDto).ToList();
                    result.UpdatedItems = toUpdate.Select(MapToAdminDto).ToList();
                    result.SucceededCount = result.CreatedItems.Count + result.UpdatedItems.Count;
                }
                return result;
            }

            await using var transaction = _uow.HasActiveTransaction
                ? null
                : await _uow.BeginTransactionAsync(cancellationToken);

            foreach (var v in toCreate)
                await _uow.Vocabulary.CreateVocabularyAsync(v, cancellationToken);
            foreach (var v in toUpdate)
                await _uow.Vocabulary.UpdateVocabularyAsync(v, cancellationToken);

            if (toCreate.Count > 0 || toUpdate.Count > 0)
                await _uow.SaveChangesAsync(cancellationToken);

            if (request.AttachToSetId.HasValue && attachCandidates.Count > 0)
            {
                var maxOrder = await _uow.SetVocabulary.GetVocabularyOrderMaxAsync(request.AttachToSetId.Value, cancellationToken);
                var linkedAny = false;
                foreach (var vocab in attachCandidates)
                {
                    if (existingSetVocabIds.Contains(vocab.Id))
                        continue;

                    await _uow.SetVocabulary.CreateSetVocabularyAsync(new SetVocabulary
                    {
                        VocabularySetId = request.AttachToSetId.Value,
                        VocabularyId = vocab.Id,
                        Order = ++maxOrder
                    }, cancellationToken);
                    existingSetVocabIds.Add(vocab.Id);
                    linkedAny = true;
                }

                if (linkedAny)
                    await _uow.SaveChangesAsync(cancellationToken);
            }

            if (transaction is not null)
                await transaction.CommitAsync(cancellationToken);

            result.CreatedItems = toCreate.Select(MapToAdminDto).ToList();
            result.UpdatedItems = toUpdate.Select(MapToAdminDto).ToList();
            result.SucceededCount = result.CreatedItems.Count + result.UpdatedItems.Count;
            return result;
        }

        private static string BuildWordKey(string word, PartOfSpeech? pos) =>
            $"{word.Trim().ToLowerInvariant()}::{pos?.ToString() ?? nameof(PartOfSpeech.Noun)}";

        // ============================================================================
        // READ
        // ============================================================================

        /// <summary>
        /// Lấy danh sách từ vựng với bộ lọc và phân trang.
        /// </summary>
        public async Task<IEnumerable<VocabularyDto>> GetAllVocabulariesAsync(
            string? word = null,
            string? meaning = null,
            PartOfSpeech? partOfSpeech = null,
            CEFRLevel? cefrLevel = null,
            int pageNumber = 1,
            int pageSize = 50,
            CancellationToken cancellationToken = default)
        {

            var entities = await _uow.Vocabulary.GetAllVocabulariesAsync(
                word, meaning, partOfSpeech, cefrLevel, pageNumber, pageSize, cancellationToken);

            var dtos = entities.Select(MapToDto).ToList();
            return dtos;
        }

        /// <summary>
        /// Lấy chi tiết một từ vựng theo ID.
        /// </summary>
        public async Task<VocabularyDto?> GetVocabularyByIdAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            var entity = await _uow.Vocabulary.GetVocabularyByIdAsync(id, cancellationToken);
            if (entity == null)
                return null;

            return MapToDto(entity);
            }

        /// <summary>
        /// Lấy nhiều từ vựng theo danh sách từ (word list) – thường dùng khi tạo session học.
        /// </summary>
        public async Task<IEnumerable<VocabularyDto>> GetVocabulariesByWordsAsync(
            SearchVocabularyDto dto,
            CancellationToken cancellationToken = default)
        {
            if (dto?.Words == null || !dto.Words.Any())
                return Enumerable.Empty<VocabularyDto>();

            var orderedWords = dto.Words.OrderBy(w => w).ToList();
            var entities = await _uow.Vocabulary.GetVocabulariesByWordsAsync(orderedWords, null, cancellationToken);

            var dtos = entities.Select(MapToDto).ToList();
            return dtos;
        }

        // ============================================================================
        // UPDATE
        // ============================================================================

        /// <summary>
        /// Cập nhật từ vựng (admin only).
        /// </summary>
        public async Task<AdminVocabularyDto?> UpdateVocabularyAsync(
            int id,
            CreateVocabularyDto dto,
            string? imageUrl,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Word))
                throw new ArgumentException("Word is required.", nameof(dto.Word));

            _logger.LogInformation("Updating vocabulary ID {Id}", id);

            var entity = await _uow.Vocabulary.GetVocabularyByIdAsync(id, cancellationToken)
                ?? throw new KeyNotFoundException($"Vocabulary with ID {id} not found.");

            // Cập nhật các field
            entity.Word = dto.Word.Trim();
            entity.Meaning = dto.Meaning?.Trim();
            entity.Pronunciation = dto.Pronunciation?.Trim();
            entity.PartOfSpeech = dto.PartOfSpeech;
            entity.CEFRLevel = dto.CEFRLevel;
            entity.Description = dto.Description?.Trim();
            entity.ExampleSentence = dto.ExampleSentence?.Trim();
            entity.ImageUrl = imageUrl ?? entity.ImageUrl; // giữ lại ảnh cũ nếu không upload mới
            entity.PronunciationUrl = dto.PronunciationUrl?.Trim();
            entity.QualityScore = dto.QualityScore;
            entity.RightsCleared = dto.RightsCleared;

            await _uow.Vocabulary.UpdateVocabularyAsync(entity, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
    

            _logger.LogInformation("Vocabulary ID {Id} updated", id);

            return MapToAdminDto(entity);
        }

        // ============================================================================
        // DELETE
        // ============================================================================

        /// <summary>
        /// Xóa từ vựng (admin only).
        /// </summary>
        public async Task<bool> DeleteVocabularyAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Deleting vocabulary ID {Id}", id);

            var result = await _uow.Vocabulary.DeleteVocabularyAsync(id, cancellationToken);
            if (result)
            {
                await _uow.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Vocabulary ID {Id} deleted", id);
            }

            return result;
        }

        // ============================================================================
        // PRIVATE HELPERS
        // ============================================================================

        private static VocabularyDto MapToDto(Vocabulary v) => new()
        {
            Id = v.Id,
            Word = v.Word,
            Meaning = v.Meaning,
            PartOfSpeech = v.PartOfSpeech.ToString(),
            CEFRLevel = v.CEFRLevel.ToString(),
            Description = v.Description,
            ExampleSentence = v.ExampleSentence,
            ImageUrl = v.ImageUrl,
            Pronunciation = v.Pronunciation,
            PronunciationUrl = v.PronunciationUrl,
            RetirementStatus = v.RetirementStatus.ToString(),
            ReplacementVocabularyId = v.ReplacementVocabularyId,
            LifecycleVersion = v.LifecycleVersion
        };

        private static AdminVocabularyDto MapToAdminDto(Vocabulary v) => new()
        {
            Id = v.Id,
            Word = v.Word,
            Meaning = v.Meaning,
            Pronunciation = v.Pronunciation,
            PartOfSpeech = v.PartOfSpeech.ToString(),
            CEFRLevel = v.CEFRLevel.ToString(),
            Description = v.Description,
            ExampleSentence = v.ExampleSentence,
            ImageUrl = v.ImageUrl,
            PronunciationUrl = v.PronunciationUrl,
            QualityScore = v.QualityScore,
            RightsCleared = v.RightsCleared,
            RetirementStatus = v.RetirementStatus.ToString(),
            ReplacementVocabularyId = v.ReplacementVocabularyId,
            LifecycleVersion = v.LifecycleVersion
        };
    }
}

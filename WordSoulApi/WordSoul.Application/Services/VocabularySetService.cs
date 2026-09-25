using Microsoft.Extensions.Logging;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Policies;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services
{
    public class VocabularySetService : IVocabularySetService
    {
        private readonly IUnitOfWork _uow;
        private readonly ILogger<VocabularySetService> _logger;
        private readonly IAiVocabularyContentService _aiVocabularyContentService;
        private readonly ITtsSynthesisService _ttsSynthesisService;
        private readonly IVocabularyAiCacheService _aiCache;
        private readonly IAiContentModerationService _aiContentModerationService;

        public VocabularySetService(
            IUnitOfWork uow,
            ILogger<VocabularySetService> logger,
            IAiVocabularyContentService aiVocabularyContentService,
            ITtsSynthesisService ttsSynthesisService,
            IVocabularyAiCacheService aiCache,
            IAiContentModerationService aiContentModerationService)
        {
            _uow = uow;
            _logger = logger;
            _aiVocabularyContentService = aiVocabularyContentService;
            _ttsSynthesisService = ttsSynthesisService;
            _aiCache = aiCache;
            _aiContentModerationService = aiContentModerationService;
        }

        // ============================================================================
        // CREATE
        // ============================================================================

        /// <summary>
        /// Tạo bộ từ vựng mới (admin hoặc người dùng tạo set riêng).
        /// Tự động gán reward pet theo rarity và thêm set vào thư viện của người tạo.
        /// </summary>
        public async Task<VocabularySetDto> CreateVocabularySetAsync(
            CreateVocabularySetDto dto,
            string? imageUrl,
            int userId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                throw new ArgumentException("Title is required.", nameof(dto.Title));

            _logger.LogInformation("User {UserId} is creating vocabulary set: {Title}", userId, dto.Title);

            var user = await _uow.User.GetUserByIdAsync(userId, cancellationToken)
                ?? throw new KeyNotFoundException($"User {userId} not found.");

            var uniqueVocabIds = dto.VocabularyIds.Distinct().ToList();
            if (uniqueVocabIds.Count != dto.VocabularyIds.Count)
                throw new ArgumentException("Vocabulary IDs must be unique.");

            if (uniqueVocabIds.Count > 50)
                throw new ArgumentException("Maximum 50 vocabularies per set.");

            // Validate all vocabularies exist
            foreach (var vocabId in uniqueVocabIds)
            {
                var exists = await _uow.Vocabulary.GetVocabularyByIdAsync(vocabId, cancellationToken) ?? throw new KeyNotFoundException($"Vocabulary ID {vocabId} not found.");
            }

            var vocabularySet = new VocabularySet
            {
                Title = dto.Title.Trim(),
                Theme = dto.Theme,
                ImageUrl = imageUrl,
                Description = dto.Description != null
                    ? dto.Description.Trim().Length > 300
                        ? dto.Description.Trim()[..300]
                        : dto.Description.Trim()
                    : null,
                DifficultyLevel = dto.DifficultyLevel,
                IsActive = dto.IsActive,
                IsPublic = dto.IsPublic,
                CreatedById = userId,
                CreatedAt = DateTime.UtcNow,
                SetVocabularies = uniqueVocabIds
                    .Select((id, idx) => new SetVocabulary { VocabularyId = id, Order = idx + 1 })
                    .ToList()
            };

            // Auto-assign reward pets by rarity, ưu tiên type khớp với Theme
            var themePetTypes = ThemeToPetTypesMap.GetValueOrDefault(vocabularySet.Theme);

            var petDistribution = new Dictionary<PetRarity, (int Count, double DropRate)>
            {
                { PetRarity.Common,     (10, 0.40) },
                { PetRarity.Uncommon,   (5,  0.25) },
                { PetRarity.Rare,       (3,  0.15) },
                { PetRarity.Epic,       (2,  0.05) },
                { PetRarity.Legendary,  (1,  0.01) }
            };

            foreach (var (rarity, (count, dropRate)) in petDistribution)
            {
                var pets = await _uow.Pet.GetRandomPetsByRarityAsync(rarity, count, themePetTypes, cancellationToken);
                if (pets.Count < count)
                    throw new InvalidOperationException($"Not enough {rarity} pets. Need {count}, found {pets.Count}.");

                vocabularySet.SetRewardPets.AddRange(pets.Select(p => new SetRewardPet
                {
                    PetId = p.Id,
                    DropRate = dropRate
                }));
            }

            await _uow.VocabularySet.CreateVocabularySetAsync(vocabularySet, cancellationToken);

            await _uow.SaveChangesAsync(cancellationToken);

            
            // Auto-add to creator's library
            var userSetLink = new UserVocabularySet
            {
                UserId = userId,
                VocabularySetId = vocabularySet.Id,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };
            await _uow.UserVocabularySet.AddVocabularySetToUserAsync(userSetLink, cancellationToken);

            await _uow.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Vocabulary set created: ID {SetId} by User {UserId}", vocabularySet.Id, userId);

            return MapToDto(vocabularySet, userId);
        }

        // ============================================================================
        // AI-POWERED CREATE
        // ============================================================================

        /// <summary>
        /// Sinh dữ liệu nháp qua AI cho danh sách từ vựng.
        /// </summary>
        public async Task<List<VocabularyPreviewDto>> AiPreviewVocabularySetAsync(
            AiPreviewRequestDto dto,
            int userId,
            CancellationToken cancellationToken = default)
        {
            var normalizedItems = AiPreviewRequestPolicy.ValidateAndNormalize(dto.Words).ToList();
            var normalizedWords = normalizedItems.Distinct(StringComparer.Ordinal).ToList();

            // Lấy từ vựng hiện có (phân biệt System và Custom của chính user này)
            var existingVocabs = await _uow.Vocabulary.GetVocabulariesByWordsAsync(normalizedWords, userId, cancellationToken);
            var existingWordMap = existingVocabs
                .Where(v => v.Word != null)
                .GroupBy(v => v.Word!.Trim().ToLowerInvariant(), StringComparer.Ordinal)
                .ToDictionary(
                    group => group.Key,
                    group => group
                        .OrderBy(vocabulary => vocabulary.CreatorId.HasValue)
                        .ThenBy(vocabulary => vocabulary.Id)
                        .First(),
                    StringComparer.Ordinal);

            var missingWords = normalizedWords
                .Where(w => !existingWordMap.ContainsKey(w))
                .ToList();

            var resultsMap = new Dictionary<string, VocabularyPreviewDto>();
            var cacheStatuses = new Dictionary<string, AiVocabularySemanticCacheReadResult>();

            // 1. Thêm các từ đã có vào map
            foreach (var vocab in existingWordMap.Values)
            {
                if (vocab.Word == null) continue;
                resultsMap[vocab.Word.ToLowerInvariant()] = new VocabularyPreviewDto
                {
                    Id = vocab.Id,
                    IsExisting = true,
                    IsAiGenerated = false,
                    Word = vocab.Word,
                    Meaning = vocab.Meaning ?? "",
                    Pronunciation = vocab.Pronunciation ?? "",
                    PartOfSpeech = vocab.PartOfSpeech?.ToString() ?? "",
                    CefrLevel = vocab.CEFRLevel?.ToString() ?? "",
                    Description = vocab.Description ?? "",
                    ExampleSentence = vocab.ExampleSentence ?? "",
                    AiStatus = AiPreviewRequestPolicy.ReusedStatus,
                    AiContractVersion = AiPreviewRequestPolicy.Version,
                    AiProviderCode = AiPreviewRequestPolicy.CatalogSource
                };
            }

            // 2. Kiểm tra cache cho các từ còn thiếu
            var wordsNotCached = new List<string>();
            foreach (var word in missingWords)
            {
                var cacheRequest = BuildAiCacheRequest(word);
                var cacheRead = await _aiCache.GetAsync(cacheRequest, cancellationToken);
                if (cacheRead.Status == AiVocabularySemanticCacheContract.Hit &&
                    cacheRead.Preview is { } cached &&
                    HasCompleteAiProvenance(cached))
                {
                    var requestPreview = ClonePreview(cached);
                    requestPreview.AiCacheStatus = cacheRead.Status;
                    requestPreview.AiCacheStoredAtUtc = cacheRead.StoredAtUtc;
                    if (requestPreview.IsAiGenerated)
                    {
                        requestPreview.AiContentRecordId = await _aiContentModerationService.StageAsync(
                            userId, $"cache-{Guid.NewGuid():N}", requestPreview, cancellationToken);
                        requestPreview.AiModerationStatus = AiContentModerationStatus.PendingReview.ToString();
                    }
                    resultsMap[word] = requestPreview;
                }
                else
                {
                    cacheStatuses[word] = cacheRead;
                    wordsNotCached.Add(word);
                }
            }

            // 3. Gọi AI content boundary cho các từ thực sự chưa có (nếu UseAi = true)
            if (wordsNotCached.Count > 0)
            {
                if (dto.UseAi)
                {
                    var requestItems = wordsNotCached.Select((word, index) =>
                        new AiVocabularyGenerationItemDto($"item-{index + 1:D3}", word)).ToList();
                    var aiBatch = await _aiVocabularyContentService
                        .GenerateVocabularyMetadataAsync(requestItems, cancellationToken);
                    var successfulItemCount = aiBatch.Items.Count(item =>
                        item.Status == AiVocabularyContentContract.Succeeded && item.Content is not null);
                    var successfulItemIndex = 0;

                    foreach (var itemResult in aiBatch.Items)
                    {
                        if (itemResult.Status != AiVocabularyContentContract.Succeeded || itemResult.Content is null)
                            continue;
                        var aiResult = itemResult.Content;
                        var wordKey = aiResult.Word.ToLowerInvariant();
                        var previewDto = new VocabularyPreviewDto
                        {
                            Id = null,
                            IsExisting = false,
                            IsAiGenerated = true,
                            Word = aiResult.Word,
                            Meaning = aiResult.Meaning ?? "",
                            Pronunciation = aiResult.Pronunciation ?? "",
                            PartOfSpeech = aiResult.PartOfSpeech ?? "",
                            CefrLevel = aiResult.CefrLevel ?? "",
                            Description = aiResult.Description ?? "",
                            ExampleSentence = aiResult.ExampleSentence ?? "",
                            AiStatus = itemResult.Status,
                            AiConfidence = itemResult.Confidence,
                            AiContractVersion = aiBatch.ContractVersion,
                            AiProviderCode = aiBatch.ProviderCode,
                            AiModelVersion = aiBatch.ModelVersion,
                            AiPromptVersion = aiBatch.PromptVersion,
                            AiQualityPolicyVersion = aiBatch.QualityPolicyVersion,
                            AiSafetyRejected = itemResult.IsSafetyRejected,
                            AiQualityFlags = itemResult.QualityFlags,
                            AiGeneratedAtUtc = aiBatch.GeneratedAtUtc,
                            AiGenerationCostTokens = successfulItemCount == 0
                                ? 0
                                : aiBatch.GenerationCostTokens / successfulItemCount +
                                  (successfulItemIndex++ < aiBatch.GenerationCostTokens % successfulItemCount ? 1 : 0),
                            AiModerationStatus = AiContentModerationStatus.PendingReview.ToString(),
                            AiCacheStatus = cacheStatuses.GetValueOrDefault(wordKey)?.Status
                                ?? AiVocabularySemanticCacheContract.Miss,
                            AiCacheReasonCode = cacheStatuses.GetValueOrDefault(wordKey)?.ReasonCode
                        };
                        
                        previewDto.AiContentRecordId = await _aiContentModerationService.StageAsync(
                            userId, itemResult.RequestItemId, previewDto, cancellationToken);
                        resultsMap[wordKey] = previewDto;
                        
                        // Lưu item hợp lệ để lần sau không gọi lại AI provider.
                        await _aiCache.SetAsync(
                            BuildAiCacheRequest(wordKey),
                            ClonePreview(previewDto),
                            cancellationToken);
                    }

                    foreach (var itemResult in aiBatch.Items.Where(item =>
                        item.Status != AiVocabularyContentContract.Succeeded))
                    {
                        resultsMap[itemResult.Headword.ToLowerInvariant()] = new VocabularyPreviewDto
                        {
                            IsExisting = false,
                            IsAiGenerated = false,
                            Word = itemResult.Headword,
                            AiStatus = itemResult.Status,
                            AiReasonCode = itemResult.ReasonCode,
                            AiConfidence = itemResult.Confidence,
                            AiContractVersion = aiBatch.ContractVersion,
                            AiProviderCode = aiBatch.ProviderCode,
                            AiModelVersion = aiBatch.ModelVersion,
                            AiPromptVersion = aiBatch.PromptVersion,
                            AiQualityPolicyVersion = aiBatch.QualityPolicyVersion,
                            AiSafetyRejected = itemResult.IsSafetyRejected,
                            AiQualityFlags = itemResult.QualityFlags,
                            AiCacheStatus = cacheStatuses.GetValueOrDefault(itemResult.Headword.ToLowerInvariant())?.Status,
                            AiCacheReasonCode = cacheStatuses.GetValueOrDefault(itemResult.Headword.ToLowerInvariant())?.ReasonCode,
                            AiDegradationMode = aiBatch.DegradationMode,
                            AiManualEntryAllowed = aiBatch.ManualEntryAllowed,
                            AiUserMessageCode = aiBatch.UserMessageCode
                        };
                    }

                    foreach (var missingWord in wordsNotCached.Where(word => !resultsMap.ContainsKey(word)))
                    {
                        resultsMap[missingWord] = new VocabularyPreviewDto
                        {
                            IsExisting = false,
                            IsAiGenerated = false,
                            Word = missingWord,
                            AiStatus = AiVocabularyContentContract.Failed,
                            AiReasonCode = "AI_ITEM_RESULT_MISSING",
                            AiContractVersion = aiBatch.ContractVersion,
                            AiProviderCode = aiBatch.ProviderCode,
                            AiModelVersion = aiBatch.ModelVersion,
                            AiPromptVersion = aiBatch.PromptVersion,
                            AiQualityPolicyVersion = aiBatch.QualityPolicyVersion,
                            AiSafetyRejected = aiBatch.IsSafetyRejected,
                            AiQualityFlags = aiBatch.IssueCodes,
                            AiGeneratedAtUtc = aiBatch.GeneratedAtUtc,
                            AiCacheStatus = cacheStatuses.GetValueOrDefault(missingWord)?.Status,
                            AiCacheReasonCode = cacheStatuses.GetValueOrDefault(missingWord)?.ReasonCode,
                            AiDegradationMode = aiBatch.DegradationMode,
                            AiManualEntryAllowed = true,
                            AiUserMessageCode = aiBatch.UserMessageCode
                                ?? ExternalCapabilityDegradationContract.TemporarilyUnavailable
                        };
                    }
                }
            }

            // 4. Tổng hợp lại theo thứ tự normalizedWords ban đầu
            var previewList = new List<VocabularyPreviewDto>();
            foreach (var word in normalizedItems)
            {
                if (resultsMap.TryGetValue(word, out var res))
                {
                    previewList.Add(ClonePreviewForResponse(res));
                }
                else
                {
                    // Trường hợp AI không trả về hoặc UseAi = false
                    previewList.Add(new VocabularyPreviewDto
                    {
                        Id = null,
                        IsExisting = false,
                        IsAiGenerated = false,
                        Word = word,
                        AiStatus = AiVocabularyContentContract.Failed,
                        AiReasonCode = dto.UseAi
                            ? "AI_ITEM_RESULT_MISSING"
                            : "AI_DISABLED_BY_REQUEST",
                        AiDegradationMode = ExternalCapabilityDegradationContract.ManualEntryOnly,
                        AiManualEntryAllowed = true,
                        AiUserMessageCode = dto.UseAi
                            ? ExternalCapabilityDegradationContract.TemporarilyUnavailable
                            : "MANUAL_ENTRY_REQUESTED"
                    });
                }
            }

            return previewList;
        }

        public async Task<AiCreateVocabularySetResultDto> AiCreateVocabularySetAsync(
            AiCreateVocabularySetDto dto,
            string? imageUrl,
            int userId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                throw new ArgumentException("Title is required.", nameof(dto.Title));

            if (dto.Vocabularies == null || dto.Vocabularies.Count == 0)
                throw new ArgumentException("At least one word is required.", nameof(dto.Vocabularies));

            _logger.LogInformation("User {UserId} starting AI-create vocabulary set '{Title}' with {Count} words",
                userId, dto.Title, dto.Vocabularies.Count);

            var newlyCreatedVocabs = new List<Vocabulary>();
            var stagedContentLinks = new List<(Vocabulary Vocabulary, Guid ContentRecordId)>();
            var failedWords = new List<string>();
            var allVocabIds = new List<int>();
            int existedCount = 0;

            foreach (var vocabPreview in dto.Vocabularies)
            {
                if (string.IsNullOrWhiteSpace(vocabPreview.Word)) continue;

                var wordKey = vocabPreview.Word.ToLowerInvariant().Trim();

                if (vocabPreview.IsExisting && vocabPreview.Id.HasValue)
                {
                    // Từ đã tồn tại
                    var existingVocab = await _uow.Vocabulary.GetVocabularyByIdAsync(vocabPreview.Id.Value, cancellationToken);
                    if (existingVocab != null)
                    {
                        allVocabIds.Add(existingVocab.Id);
                        existedCount++;
                    }
                    continue;
                }

                // Từ mới -> Gọi API hình ảnh và âm thanh
                var effectivePreview = vocabPreview;
                Guid? aiContentRecordId = null;
                if (vocabPreview.IsAiGenerated)
                {
                    aiContentRecordId = vocabPreview.AiContentRecordId
                        ?? throw new UnauthorizedAccessException("UNAUTHORIZED_AI_PUBLISH");
                    var approved = await _aiContentModerationService.ResolveApprovedContentAsync(
                        aiContentRecordId.Value, userId, cancellationToken);
                    effectivePreview = FromApprovedContent(approved, aiContentRecordId.Value);
                    wordKey = approved.Word.ToLowerInvariant().Trim();
                }

                try
                {
                    // Provider-neutral TTS; missing audio must not block content creation.
                    var wordAudio = await _ttsSynthesisService.SynthesizeAsync(
                        new TtsSynthesisRequestDto(effectivePreview.Word), cancellationToken);
                    var wordAudioUrl = wordAudio.Status == TtsSynthesisContract.Succeeded
                        ? wordAudio.AssetUrl
                        : null;

                    // Azure TTS - example sentence audio
                    string? exampleAudioUrl = null;
                    if (!string.IsNullOrWhiteSpace(effectivePreview.ExampleSentence))
                    {
                        var exampleAudio = await _ttsSynthesisService.SynthesizeAsync(
                            new TtsSynthesisRequestDto(effectivePreview.ExampleSentence), cancellationToken);
                        exampleAudioUrl = exampleAudio.Status == TtsSynthesisContract.Succeeded
                            ? exampleAudio.AssetUrl
                            : null;
                    }

                    var partOfSpeech = MapPartOfSpeech(effectivePreview.PartOfSpeech);
                    var cefrLevel = MapCefrLevel(effectivePreview.CefrLevel);

                    var vocabulary = new Vocabulary
                    {
                        Word = effectivePreview.Word.Trim(),
                        Meaning = effectivePreview.Meaning?.Trim(),
                        Pronunciation = effectivePreview.Pronunciation?.Trim(),
                        PartOfSpeech = partOfSpeech,
                        CEFRLevel = cefrLevel,
                        Description = effectivePreview.Description?.Trim(),
                        ExampleSentence = effectivePreview.ExampleSentence?.Trim(),
                        // Search candidates are never hotlinked or auto-published. A managed
                        // AssetId may be attached only after the M12 ingestion/rights workflow.
                        ImageUrl = null,
                        PronunciationUrl = wordAudioUrl,
                        ExampleSentenceAudioUrl = exampleAudioUrl,
                        PublicationStatus = aiContentRecordId.HasValue
                            ? VocabularyPublicationStatus.Published
                            : VocabularyPublicationStatus.Draft,
                        IsCustom = effectivePreview.IsCustom || !effectivePreview.IsAiGenerated,
                        CreatorId = userId
                    };

                    await _uow.Vocabulary.CreateVocabularyAsync(vocabulary, cancellationToken);
                    newlyCreatedVocabs.Add(vocabulary);
                    if (aiContentRecordId.HasValue)
                        stagedContentLinks.Add((vocabulary, aiContentRecordId.Value));

                    _logger.LogDebug("Created vocabulary: '{Word}' (audio={HasAudio}, exAudio={HasExAudio})",
                        vocabPreview.Word, wordAudioUrl != null, exampleAudioUrl != null);
                }
                catch (UnauthorizedAccessException) { throw; }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to process word '{Word}' — skipping", vocabPreview.Word);
                    failedWords.Add(wordKey);
                }
            }

            if (newlyCreatedVocabs.Count > 0)
            {
                await _uow.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Created {Count} new vocabularies", newlyCreatedVocabs.Count);
                allVocabIds.AddRange(newlyCreatedVocabs.Select(v => v.Id));
                foreach (var (vocabulary, contentRecordId) in stagedContentLinks)
                    await _aiContentModerationService.LinkVocabularyAsync(
                        contentRecordId, vocabulary.Id, cancellationToken);
            }

            allVocabIds = allVocabIds.Distinct().ToList();

            if (allVocabIds.Count == 0)
                throw new InvalidOperationException("No vocabularies could be created or found. Please check the word list.");

            // ── Create VocabularySet ─────────────────────────────────────
            var createSetDto = new CreateVocabularySetDto
            {
                Title = dto.Title,
                Theme = dto.Theme,
                Description = dto.Description,
                DifficultyLevel = dto.DifficultyLevel,
                IsActive = dto.IsActive,
                IsPublic = dto.IsPublic,
                VocabularyIds = allVocabIds
            };

            var vocabularySetDto = await CreateVocabularySetAsync(createSetDto, imageUrl, userId, cancellationToken);

            _logger.LogInformation(
                "AI-create complete: Set={SetId}, Total={Total}, New={New}, Existed={Existed}, Failed={Failed}",
                vocabularySetDto.Id, dto.Vocabularies.Count, newlyCreatedVocabs.Count, existedCount, failedWords.Count);

            return new AiCreateVocabularySetResultDto
            {
                VocabularySet = vocabularySetDto,
                TotalWords = dto.Vocabularies.Count,
                NewlyCreated = newlyCreatedVocabs.Count,
                AlreadyExisted = existedCount,
                FailedWords = failedWords
            };
        }

        // ============================================================================
        // READ
        // ============================================================================

        /// <summary>
        /// Lấy chi tiết một bộ từ vựng theo ID (có cache 30 phút).
        /// </summary>
        public async Task<VocabularySetDetailDto?> GetVocabularySetByIdAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            var set = await _uow.VocabularySet.GetVocabularySetByIdAsync(id, cancellationToken);
            if (set == null) return null;

            var dto = new VocabularySetDetailDto
            {
                Id = set.Id,
                Title = set.Title,
                Theme = set.Theme,
                ImageUrl = set.ImageUrl,
                Description = set.Description,
                DifficultyLevel = set.DifficultyLevel,
                IsActive = set.IsActive,
                CreatedById = set.CreatedById,
                CreatedAt = set.CreatedAt,
                VocabularyIds = set.SetVocabularies.OrderBy(sv => sv.Order).Select(sv => sv.VocabularyId).ToList(),
            };
            return dto;
        }

        /// <summary>
        /// Lấy danh sách bộ từ vựng với bộ lọc nâng cao và phân trang (có cache 15 phút).
        /// </summary>
        public async Task<IEnumerable<VocabularySetDto>> GetAllVocabularySetsAsync(
            string? title = null,
            VocabularySetTheme? theme = null,
            VocabularyDifficultyLevel? difficulty = null,
            DateTime? createdAfter = null,
            bool? isOwned = null,
            int? userId = null,
            int pageNumber = 1,
            int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            var sets = await _uow.VocabularySet.GetAllVocabularySetsAsync(
                title, theme, difficulty, createdAfter, isOwned, userId, pageNumber, pageSize, cancellationToken);

            return sets.Select(s => MapToDto(s, userId)).ToList();
        }

        /// <summary>
        /// Lấy toàn bộ bộ từ vựng, gom nhóm theo Theme (chủ đề), trả về tối đa N bộ từ mỗi chủ đề.
        /// Chuyên dùng để tối ưu N+1 API gọi từ Frontend.
        /// </summary>
        public async Task<Dictionary<string, List<VocabularySetDto>>> GetGroupedVocabularySetsAsync(
            string? title = null,
            int? userId = null,
            int limitPerTheme = 6,
            CancellationToken cancellationToken = default)
        {
            var maxLimit = await GetConfigIntAsync("VocabularySets.MaxGroupedLimit", 1000, cancellationToken);
            var allSets = await _uow.VocabularySet.GetAllVocabularySetsAsync(
                title, null, null, null, null, userId, 1, maxLimit, cancellationToken);

            return allSets
                .GroupBy(s => s.Theme.ToString())
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(s => MapToDto(s, userId))
                          .Take(limitPerTheme)
                          .ToList()
                );
        }

        // ============================================================================
        // UPDATE
        // ============================================================================

        /// <summary>
        /// Cập nhật bộ từ vựng (chỉ chủ sở hữu mới được cập nhật).
        /// Admin không cần kiểm tra owner (truyền null).
        /// </summary>
        public async Task<VocabularySetDto?> UpdateVocabularySetAsync(
            int id,
            UpdateVocabularySetDto dto,
            int? requestingUserId = null,
            string? newImageUrl = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                throw new ArgumentException("Title is required.", nameof(dto.Title));

            _logger.LogInformation("Updating vocabulary set ID {SetId} by user {UserId}", id, requestingUserId);

            var set = await _uow.VocabularySet.GetVocabularySetByIdAsync(id, cancellationToken)
                ?? throw new KeyNotFoundException($"Vocabulary set {id} not found.");

            // Validate owner ếu không phải admin (requestingUserId != null)
            if (requestingUserId.HasValue && set.CreatedById != requestingUserId.Value)
                throw new UnauthorizedAccessException($"User {requestingUserId} is not the owner of set {id}.");

            // Update fields
            set.Title = dto.Title.Trim();
            set.Theme = dto.Theme;
            set.Description = dto.Description?.Trim();
            set.DifficultyLevel = dto.DifficultyLevel;
            set.IsActive = dto.IsActive;
            if (!string.IsNullOrEmpty(newImageUrl))
                set.ImageUrl = newImageUrl;

            // Replace vocabularies only when caller explicitly provides IDs (non-empty list)
            if (dto.VocabularyIds.Count > 0)
            {
                var uniqueIds = dto.VocabularyIds.Distinct().ToList();
                foreach (var vid in uniqueIds)
                {
                    if (await _uow.Vocabulary.GetVocabularyByIdAsync(vid, cancellationToken) == null)
                        throw new KeyNotFoundException($"Vocabulary ID {vid} not found.");
                }
                set.SetVocabularies = uniqueIds
                    .Select((vid, idx) => new SetVocabulary
                    {
                        VocabularySetId = id,
                        VocabularyId = vid,
                        Order = idx + 1
                    })
                    .ToList();
            }

            await _uow.VocabularySet.UpdateVocabularySetAsync(set, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Vocabulary set {SetId} updated successfully", id);
            return MapToDto(set);
        }

        // ============================================================================
        // DELETE
        // ============================================================================

        /// <summary>
        /// Xóa bộ từ vựng. Chỉ chủ sở hữu mới được xóa bộ của mình (requestingUserId != null).
        /// Admin không cần kiểm tra owner (requestingUserId = null).
        /// </summary>
        public async Task<bool> DeleteVocabularySetAsync(
            int id,
            int? requestingUserId = null,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Deleting vocabulary set ID {SetId} by user {UserId}", id, requestingUserId);

            if (requestingUserId.HasValue)
            {
                var set = await _uow.VocabularySet.GetVocabularySetByIdAsync(id, cancellationToken)
                    ?? throw new KeyNotFoundException($"Vocabulary set {id} not found.");
                if (set.CreatedById != requestingUserId.Value)
                    throw new UnauthorizedAccessException($"User {requestingUserId} is not the owner of set {id}.");
            }

            var success = await _uow.VocabularySet.DeleteVocabularySetAsync(id, cancellationToken);
            if (success)
            {
                await _uow.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Vocabulary set {SetId} deleted", id);
            }

            return success;
        }

        /// <summary>
        /// Chuyển bộ từ vựng từ private sang public.
        /// Chỉ cho phép một chiều (private -> public). Chỉ chủ sở hữu được thực hiện.
        /// </summary>
        public async Task<VocabularySetDto?> PublishVocabularySetAsync(
            int id,
            int requestingUserId,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Publishing vocabulary set {SetId} by user {UserId}", id, requestingUserId);

            var set = await _uow.VocabularySet.GetVocabularySetByIdAsync(id, cancellationToken)
                ?? throw new KeyNotFoundException($"Vocabulary set {id} not found.");

            if (set.CreatedById != requestingUserId)
                throw new UnauthorizedAccessException("Bạn không có quyền publish bộ từ vựng này.");

            if (set.IsPublic)
                throw new InvalidOperationException("Bộ từ vựng đã ở trạng thái public.");

            set.IsPublic = true;
            await _uow.VocabularySet.UpdateVocabularySetAsync(set, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Vocabulary set {SetId} published successfully", id);
            return MapToDto(set);
        }

        // ============================================================================
        // PRIVATE HELPERS
        // ============================================================================

        private static bool HasCompleteAiProvenance(VocabularyPreviewDto preview) =>
            !string.IsNullOrWhiteSpace(preview.AiContractVersion) &&
            !string.IsNullOrWhiteSpace(preview.AiProviderCode) &&
            !string.IsNullOrWhiteSpace(preview.AiModelVersion) &&
            !string.IsNullOrWhiteSpace(preview.AiPromptVersion) &&
            !string.IsNullOrWhiteSpace(preview.AiQualityPolicyVersion) &&
            preview.AiGeneratedAtUtc is not null &&
            preview.AiGenerationCostTokens is >= 0;

        private AiVocabularySemanticCacheRequest BuildAiCacheRequest(string headword) => new(
            headword,
            "vi-vn",
            "any",
            "primary",
            _aiVocabularyContentService.GenerationProfile);

        private static VocabularyPreviewDto FromApprovedContent(
            AiGeneratedVocabularyDto content,
            Guid contentRecordId) => new()
        {
            IsAiGenerated = true,
            Word = content.Word,
            Meaning = content.Meaning,
            Pronunciation = content.Pronunciation,
            PartOfSpeech = content.PartOfSpeech,
            CefrLevel = content.CefrLevel,
            Description = content.Description,
            ExampleSentence = content.ExampleSentence,
            AiContentRecordId = contentRecordId,
            AiModerationStatus = AiContentModerationStatus.Approved.ToString()
        };

        private static VocabularyPreviewDto ClonePreview(VocabularyPreviewDto source) => new()
        {
            Id = source.Id,
            IsExisting = source.IsExisting,
            IsAiGenerated = source.IsAiGenerated,
            IsCustom = source.IsCustom,
            Word = source.Word,
            Meaning = source.Meaning,
            Pronunciation = source.Pronunciation,
            PartOfSpeech = source.PartOfSpeech,
            CefrLevel = source.CefrLevel,
            Description = source.Description,
            ExampleSentence = source.ExampleSentence,
            AiStatus = source.AiStatus,
            AiReasonCode = source.AiReasonCode,
            AiConfidence = source.AiConfidence,
            AiContractVersion = source.AiContractVersion,
            AiProviderCode = source.AiProviderCode,
            AiModelVersion = source.AiModelVersion,
            AiPromptVersion = source.AiPromptVersion,
            AiQualityPolicyVersion = source.AiQualityPolicyVersion,
            AiSafetyRejected = source.AiSafetyRejected,
            AiQualityFlags = source.AiQualityFlags,
            AiGeneratedAtUtc = source.AiGeneratedAtUtc,
            AiGenerationCostTokens = source.AiGenerationCostTokens,
            AiModerationStatus = source.AiModerationStatus,
            AiCacheStatus = source.AiCacheStatus,
            AiCacheStoredAtUtc = source.AiCacheStoredAtUtc,
            AiCacheReasonCode = source.AiCacheReasonCode,
            AiDegradationMode = source.AiDegradationMode,
            AiManualEntryAllowed = source.AiManualEntryAllowed,
            AiUserMessageCode = source.AiUserMessageCode
        };

        private static VocabularyPreviewDto ClonePreviewForResponse(VocabularyPreviewDto source)
        {
            var clone = ClonePreview(source);
            clone.AiContentRecordId = source.AiContentRecordId;
            return clone;
        }

        /// <summary>
        /// Mapping từ VocabularySetTheme → danh sách PetType ưu tiên.
        /// Khi tạo set, hệ thống sẽ ưu tiên chọn pet có type khớp với theme.
        /// Nếu không đủ pet của type đó, tự động fallback về random rarity thường.
        /// </summary>
        private static readonly Dictionary<VocabularySetTheme, IEnumerable<PetType>> ThemeToPetTypesMap = new()
        {
            { VocabularySetTheme.DailyLife,     [PetType.Normal] },
            { VocabularySetTheme.Nature,        [PetType.Grass] },
            { VocabularySetTheme.Food,          [PetType.Fire] },
            { VocabularySetTheme.Weather,       [PetType.Flying] },
            { VocabularySetTheme.Technology,    [PetType.Electric] },
            { VocabularySetTheme.Travel,        [PetType.Ground] },
            { VocabularySetTheme.Health,        [PetType.Fairy] },
            { VocabularySetTheme.Sports,        [PetType.Fighting] },
            { VocabularySetTheme.Business,      [PetType.Steel] },
            { VocabularySetTheme.Science,       [PetType.Psychic] },
            { VocabularySetTheme.Art,           [PetType.Bug] },
            { VocabularySetTheme.Communication, [PetType.Water] },
            { VocabularySetTheme.Mystery,       [PetType.Ghost] },
            { VocabularySetTheme.Dark,          [PetType.Dark] },
            { VocabularySetTheme.Academic,      [PetType.Ice] },
            { VocabularySetTheme.Challenge,     [PetType.Rock] },
            { VocabularySetTheme.TrapWords,     [PetType.Poison] },
            { VocabularySetTheme.System,        [PetType.Dragon] },
            { VocabularySetTheme.Custom,        [PetType.Normal, PetType.Psychic] }
        };

        private VocabularySetDto MapToDto(VocabularySet set, int? currentUserId = null) => new()
        {
            Id = set.Id,
            Title = set.Title,
            Theme = set.Theme.ToString(),
            Description = set.Description,
            ImageUrl = set.ImageUrl,
            DifficultyLevel = set.DifficultyLevel.ToString(),
            CreatedAt = set.CreatedAt,
            IsActive = set.IsActive,
            IsPublic = set.IsPublic,
            CreatedById = set.CreatedById,
            CreatedByUsername = set.CreatedBy?.Username,
            IsOwned = currentUserId.HasValue &&
                     set.UserVocabularySets.Any(uvs => uvs.UserId == currentUserId.Value && uvs.IsActive),
            VocabularyIds = set.SetVocabularies.OrderBy(sv => sv.Order).Select(sv => sv.VocabularyId).ToList(),
            //TotalVocabularies = set.SetVocabularies.Count
        };


        // ============================================================================
        // HELPERS
        // ============================================================================

        // ============================================================================

        /// <summary>
        /// Tạo từ vựng mới với audio TTS và thêm ngay vào bộ. Candidate ảnh ngoài không được
        /// tự gắn trước managed ingestion và rights review. Chỉ owner mới được gọi.
        /// </summary>
        public async Task<AdminVocabularyDto> AddNewVocabularyToSetAsync(
            int setId,
            VocabularyPreviewDto dto,
            int userId,
            CancellationToken cancellationToken = default)
        {
            var set = await _uow.VocabularySet.GetVocabularySetByIdAsync(setId, cancellationToken)
                ?? throw new KeyNotFoundException("Bộ từ vựng không tồn tại.");

            if (set.CreatedById != userId)
                throw new UnauthorizedAccessException("Bạn không có quyền chỉnh sửa bộ từ vựng này.");

            if (string.IsNullOrWhiteSpace(dto.Word))
                throw new ArgumentException("Từ vựng không được để trống.");

            var effectiveDto = dto;
            Guid? aiContentRecordId = null;
            if (dto.IsAiGenerated)
            {
                aiContentRecordId = dto.AiContentRecordId
                    ?? throw new UnauthorizedAccessException("UNAUTHORIZED_AI_PUBLISH");
                var approved = await _aiContentModerationService.ResolveApprovedContentAsync(
                    aiContentRecordId.Value, userId, cancellationToken);
                effectiveDto = FromApprovedContent(approved, aiContentRecordId.Value);
            }

            var wordAudio = await _ttsSynthesisService.SynthesizeAsync(
                new TtsSynthesisRequestDto(effectiveDto.Word), cancellationToken);
            var wordAudioUrl = wordAudio.Status == TtsSynthesisContract.Succeeded
                ? wordAudio.AssetUrl
                : null;

            string? exampleAudioUrl = null;
            if (!string.IsNullOrWhiteSpace(effectiveDto.ExampleSentence))
            {
                var exampleAudio = await _ttsSynthesisService.SynthesizeAsync(
                    new TtsSynthesisRequestDto(effectiveDto.ExampleSentence), cancellationToken);
                exampleAudioUrl = exampleAudio.Status == TtsSynthesisContract.Succeeded
                    ? exampleAudio.AssetUrl
                    : null;
            }

            var vocabulary = new Vocabulary
            {
                Word = effectiveDto.Word.Trim(),
                Meaning = effectiveDto.Meaning?.Trim(),
                Pronunciation = effectiveDto.Pronunciation?.Trim(),
                PartOfSpeech = MapPartOfSpeech(effectiveDto.PartOfSpeech ?? ""),
                CEFRLevel = MapCefrLevel(effectiveDto.CefrLevel ?? ""),
                Description = effectiveDto.Description?.Trim(),
                ExampleSentence = effectiveDto.ExampleSentence?.Trim(),
                ImageUrl = null,
                PronunciationUrl = wordAudioUrl,
                ExampleSentenceAudioUrl = exampleAudioUrl,
                PublicationStatus = aiContentRecordId.HasValue
                    ? VocabularyPublicationStatus.Published
                    : VocabularyPublicationStatus.Draft,
                IsCustom = !aiContentRecordId.HasValue,
                CreatorId = userId,
            };

            await _uow.Vocabulary.CreateVocabularyAsync(vocabulary, cancellationToken);
            // ← Save first so EF assigns vocabulary.Id before we use it as FK
            await _uow.SaveChangesAsync(cancellationToken);
            if (aiContentRecordId.HasValue)
                await _aiContentModerationService.LinkVocabularyAsync(
                    aiContentRecordId.Value, vocabulary.Id, cancellationToken);

            var maxOrder = await _uow.SetVocabulary.GetVocabularyOrderMaxAsync(setId, cancellationToken);
            var setVocabulary = new SetVocabulary
            {
                VocabularySetId = setId,
                VocabularyId = vocabulary.Id,
                Order = maxOrder + 1,
            };
            await _uow.SetVocabulary.CreateSetVocabularyAsync(setVocabulary, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("User {UserId} added new vocab '{Word}' (ID {VocabId}) to set {SetId}",
                userId, vocabulary.Word, vocabulary.Id, setId);

            return new AdminVocabularyDto
            {
                Id = vocabulary.Id,
                Word = vocabulary.Word,
                Meaning = vocabulary.Meaning,
                Pronunciation = vocabulary.Pronunciation,
                PartOfSpeech = vocabulary.PartOfSpeech?.ToString(),
                CEFRLevel = vocabulary.CEFRLevel?.ToString(),
                Description = vocabulary.Description,
                ExampleSentence = vocabulary.ExampleSentence,
                ImageUrl = vocabulary.ImageUrl,
                PronunciationUrl = vocabulary.PronunciationUrl,
            };
        }

        /// <summary>
        /// Cập nhật core fields của từ vựng do user tạo (word, meaning, pronunciation, example, description, ảnh).
        /// Chỉ owner bộ từ được gọi; chỉ áp dụng với từ do chính user đó tạo (CreatorId == userId).
        /// </summary>
        public async Task<AdminVocabularyDto> UpdateVocabularyCoreAsync(
            int setId,
            int vocabId,
            UpdateVocabularyCoreDto dto,
            int userId,
            CancellationToken cancellationToken = default)
        {
            var set = await _uow.VocabularySet.GetVocabularySetByIdAsync(setId, cancellationToken)
                ?? throw new KeyNotFoundException("Bộ từ vựng không tồn tại.");

            if (set.CreatedById != userId)
                throw new UnauthorizedAccessException("Bạn không có quyền chỉnh sửa bộ từ vựng này.");

            var vocab = await _uow.Vocabulary.GetVocabularyByIdAsync(vocabId, cancellationToken)
                ?? throw new KeyNotFoundException("Từ vựng không tồn tại.");

            if (vocab.CreatorId != userId)
                throw new UnauthorizedAccessException("Bạn chỉ có thể chỉnh sửa từ vựng do chính mình tạo.");

            // Cập nhật các trường được cung cấp
            await _aiContentModerationService.EnsureVocabularyIsNotAiManagedAsync(
                vocabId, cancellationToken);

            if (!string.IsNullOrWhiteSpace(dto.Word))
                vocab.Word = dto.Word.Trim();
            if (dto.Meaning != null)
                vocab.Meaning = dto.Meaning.Trim();
            if (dto.Pronunciation != null)
                vocab.Pronunciation = dto.Pronunciation.Trim();
            if (dto.ExampleSentence != null)
                vocab.ExampleSentence = dto.ExampleSentence.Trim();
            if (dto.Description != null)
                vocab.Description = dto.Description.Trim();

            // Cập nhật ảnh nếu controller đã upload lên Cloudinary
            if (!string.IsNullOrWhiteSpace(dto.ImageUrl))
                vocab.ImageUrl = dto.ImageUrl;

            await _uow.Vocabulary.UpdateVocabularyAsync(vocab, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("User {UserId} updated core of vocab {VocabId} in set {SetId}", userId, vocabId, setId);

            return new AdminVocabularyDto
            {
                Id = vocab.Id,
                Word = vocab.Word,
                Meaning = vocab.Meaning,
                Pronunciation = vocab.Pronunciation,
                PartOfSpeech = vocab.PartOfSpeech?.ToString(),
                CEFRLevel = vocab.CEFRLevel?.ToString(),
                Description = vocab.Description,
                ExampleSentence = vocab.ExampleSentence,
                ImageUrl = vocab.ImageUrl,
                PronunciationUrl = vocab.PronunciationUrl,
            };
        }

        private async Task<int> GetConfigIntAsync(string key, int defaultValue, CancellationToken ct)
        {
            try
            {
                var config = await _uow.SystemConfiguration.GetByKeyAsync(key, ct);
                if (config != null && int.TryParse(config.Value, out var val))
                {
                    return val;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Lỗi khi lấy SystemConfiguration key={Key}", key);
            }
            return defaultValue;
        }

        private static WordSoul.Domain.Enums.PartOfSpeech MapPartOfSpeech(string pos) => pos?.ToLowerInvariant().Trim() switch
        {
            "noun" => WordSoul.Domain.Enums.PartOfSpeech.Noun,
            "verb" => WordSoul.Domain.Enums.PartOfSpeech.Verb,
            "adjective" => WordSoul.Domain.Enums.PartOfSpeech.Adjective,
            "adverb" => WordSoul.Domain.Enums.PartOfSpeech.Adverb,
            "pronoun" => WordSoul.Domain.Enums.PartOfSpeech.Pronoun,
            "preposition" => WordSoul.Domain.Enums.PartOfSpeech.Preposition,
            "conjunction" => WordSoul.Domain.Enums.PartOfSpeech.Conjunction,
            "interjection" => WordSoul.Domain.Enums.PartOfSpeech.Interjection,
            _ => WordSoul.Domain.Enums.PartOfSpeech.Noun
        };

        private static WordSoul.Domain.Enums.CEFRLevel MapCefrLevel(string level) => level?.ToUpperInvariant().Trim() switch
        {
            "A1" => WordSoul.Domain.Enums.CEFRLevel.A1,
            "A2" => WordSoul.Domain.Enums.CEFRLevel.A2,
            "B1" => WordSoul.Domain.Enums.CEFRLevel.B1,
            "B2" => WordSoul.Domain.Enums.CEFRLevel.B2,
            "C1" => WordSoul.Domain.Enums.CEFRLevel.C1,
            "C2" => WordSoul.Domain.Enums.CEFRLevel.C2,
            _ => WordSoul.Domain.Enums.CEFRLevel.A1
        };
    }
}

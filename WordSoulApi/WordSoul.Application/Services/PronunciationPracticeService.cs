using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.Admin;
using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Models;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Services;

public sealed class PronunciationPracticeService(
    IPronunciationAssessmentProvider provider,
    IUnitOfWork uow,
    IOptions<PronunciationOptions> options,
    IPronunciationOperationRegistry operationRegistry,
    IPronunciationOperationalMetrics operationalMetrics,
    ILogger<PronunciationPracticeService> logger,
    ISpeechProviderGuard speechProviderGuard,
    IUserUsageBudgetService? userUsageBudgetService = null,
    IOptions<SpeechDegradationOptions>? speechDegradationOptions = null) : IPronunciationPracticeService
{
    private static readonly SemaphoreSlim[] UserLocks =
        Enumerable.Range(0, 256).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
    private readonly PronunciationOptions _options = options.Value;
    private readonly ISpeechProviderGuard _speechProviderGuard = speechProviderGuard;
    private readonly IUserUsageBudgetService? _userUsageBudgetService = userUsageBudgetService;
    private readonly SpeechDegradationOptions? _speechDegradationOptions = speechDegradationOptions?.Value;

    public async Task<PracticeWordsPagedResponseDto> GetWordsForPracticePageAsync(
        int userId,
        GetPracticeWordsRequestDto request,
        CancellationToken ct = default)
    {
        var pageSize = PronunciationPracticePagination.NormalizePageSize(request.PageSize);
        var cursor = string.IsNullOrWhiteSpace(request.Cursor)
            ? null
            : PronunciationPracticePagination.DecodeCursor(request.Cursor);
        var asOfUtc = cursor?.AsOfUtc ?? DateTime.UtcNow;
        var ordered = await BuildPracticeWordsAsync(userId, asOfUtc, ct);

        if (ordered.Count == 0)
            return EmptyPage(pageSize, PronunciationPracticePagination.NoEligibleWords,
                "Chưa có từ đủ điều kiện để luyện phát âm.");

        if (ordered.All(item => item.LastPronunciationAt is { } attemptedAt &&
                NormalizeUtc(attemptedAt).Date == asOfUtc.Date))
            return EmptyPage(pageSize, PronunciationPracticePagination.AllPracticeCompletedToday,
                "Bạn đã hoàn thành toàn bộ từ luyện phát âm hôm nay.");

        var remaining = cursor is null
            ? ordered
            : PronunciationPracticePagination.AfterCursor(ordered, cursor);
        if (remaining.Count == 0)
            return EmptyPage(pageSize, PronunciationPracticePagination.NoMoreWordsAvailable,
                "Không còn từ nào trong danh sách luyện hiện tại.");

        var items = remaining.Take(pageSize).ToList();
        var hasMore = remaining.Count > items.Count;
        return new PracticeWordsPagedResponseDto
        {
            PageSize = pageSize,
            Items = items,
            HasMore = hasMore,
            NextCursor = hasMore
                ? PronunciationPracticePagination.EncodeCursor(
                    PronunciationPracticePagination.CreateCursor(items[^1], asOfUtc))
                : null
        };
    }

    public async Task<List<PronunciationWordDto>> GetWordsForPracticeAsync(
        int userId, int limit = 10, CancellationToken ct = default) =>
        (await GetWordsForPracticePageAsync(userId,
            new GetPracticeWordsRequestDto { PageSize = limit }, ct)).Items;

    private async Task<List<PronunciationWordDto>> BuildPracticeWordsAsync(
        int userId, DateTime nowUtc, CancellationToken ct)
    {
        var progresses = await uow.UserVocabularyProgress.GetAllUserVocabularyProgressByUserAsync(userId, ct);
        var summaries = (await uow.PronunciationAttempt.GetPracticeSummariesAsync(userId, nowUtc, ct))
            .ToDictionary(x => x.VocabularyId);
        var learnedProgresses = progresses.Where(p => p.MemoryState != "New" && p.Vocabulary is not null).ToList();
        if (learnedProgresses.Count == 0)
            return await GetStarterWordsAsync(userId, summaries, nowUtc, ct);

        return learnedProgresses
            .Select(p => (Progress: p, Eligibility: PronunciationWordEligibilityPolicy.Evaluate(p.Vocabulary!)))
            .Where(x => x.Eligibility.IsEligible)
            .Select(x => (x.Progress, x.Eligibility, Priority: PronunciationPriorityCalculator.Calculate(
                summaries.GetValueOrDefault(x.Progress.VocabularyId)?.AveragePronunciationScore,
                x.Progress.FirstLearnedAt,
                x.Progress.Vocabulary!.Pronunciation,
                x.Progress.Vocabulary.CEFRLevel,
                summaries.GetValueOrDefault(x.Progress.VocabularyId)?.LastPronunciationAtUtc,
                nowUtc)))
            .OrderByDescending(x => x.Priority.Score)
            .ThenBy(x => x.Progress.VocabularyId)
            .Select(x => new PronunciationWordDto { VocabularyId = x.Progress.VocabularyId, Word = x.Eligibility.CanonicalWord,
                Meaning = x.Progress.Vocabulary!.Meaning ?? "", IpaTranscription = x.Progress.Vocabulary.Pronunciation,
                PronunciationUrl = x.Progress.Vocabulary.PronunciationUrl, ExampleSentence = x.Progress.Vocabulary.ExampleSentence,
                MemoryState = x.Progress.MemoryState,
                PronunciationWrongCount = summaries.GetValueOrDefault(x.Progress.VocabularyId)?.SubstandardCount ?? 0,
                LastPronunciationAt = summaries.GetValueOrDefault(x.Progress.VocabularyId)?.LastPronunciationAtUtc,
                PracticePriorityScore = x.Priority.Score,
                AudioModelSample = PronunciationStarterCatalog.TryCreateAudioModelSample(x.Progress.Vocabulary),
                DefaultAccentCode = PronunciationStarterCatalog.GetAccentVariants(x.Progress.Vocabulary).FirstOrDefault()?.AccentCode,
                AccentVariants = PronunciationStarterCatalog.GetAccentVariants(x.Progress.Vocabulary).ToList(),
                AudioAttribution = MapAudioAttribution(x.Progress.Vocabulary),
                PriorityExplanation = new PronunciationPriorityExplanationDto
                {
                    ErrorScore = x.Priority.ErrorScore,
                    SrsRecencyScore = x.Priority.SrsRecencyScore,
                    HardPhonemeScore = x.Priority.HardPhonemeScore,
                    CefrScore = x.Priority.CefrScore,
                    CooldownApplied = x.Priority.CooldownApplied
                }}).ToList();
    }

    private async Task<List<PronunciationWordDto>> GetStarterWordsAsync(
        int userId,
        IReadOnlyDictionary<int, PronunciationPracticeSummary> summaries,
        DateTime nowUtc,
        CancellationToken ct)
    {
        var curated = await uow.Vocabulary.GetVocabulariesByWordsAsync(
            PronunciationStarterCatalog.CanonicalWords.ToList(), userId, ct);
        var fallbackA1 = await uow.Vocabulary.GetAllVocabulariesAsync(
            null, null, null, CEFRLevel.A1, 1, 100, ct);
        var fallbackA2 = await uow.Vocabulary.GetAllVocabulariesAsync(
            null, null, null, CEFRLevel.A2, 1, 100, ct);
        var candidates = PronunciationStarterCatalog.SelectEligible(curated, fallbackA1.Concat(fallbackA2));
        var completedWordCount = candidates.Count(v =>
            summaries.GetValueOrDefault(v.Id)?.ScoredAttemptCount > 0);
        var adaptive = completedWordCount >= PronunciationStarterCatalog.TransitionAttemptCount;

        var rows = candidates.Select((vocabulary, index) =>
        {
            var summary = summaries.GetValueOrDefault(vocabulary.Id);
            var priority = PronunciationPriorityCalculator.Calculate(
                summary?.AveragePronunciationScore, null, vocabulary.Pronunciation,
                vocabulary.CEFRLevel, summary?.LastPronunciationAtUtc, nowUtc);
            return (Vocabulary: vocabulary, StarterPosition: index + 1, Priority: priority);
        });
        if (adaptive)
            rows = rows.OrderByDescending(x => x.Priority.Score).ThenBy(x => x.Vocabulary.Id);

        return rows.Take(PronunciationStarterCatalog.PackageSize)
            .Select(x =>
            {
                var eligibility = PronunciationWordEligibilityPolicy.Evaluate(x.Vocabulary);
                var summary = summaries.GetValueOrDefault(x.Vocabulary.Id);
                return new PronunciationWordDto
                {
                    VocabularyId = x.Vocabulary.Id,
                    Word = eligibility.CanonicalWord,
                    Meaning = x.Vocabulary.Meaning ?? string.Empty,
                    IpaTranscription = x.Vocabulary.Pronunciation,
                    PronunciationUrl = x.Vocabulary.PronunciationUrl,
                    ExampleSentence = x.Vocabulary.ExampleSentence,
                    MemoryState = "Starter",
                    PronunciationWrongCount = summary?.SubstandardCount ?? 0,
                    LastPronunciationAt = summary?.LastPronunciationAtUtc,
                    PracticePriorityScore = x.Priority.Score,
                    PracticeQueueMode = adaptive ? "ADAPTIVE_STARTER" : "STARTER",
                    StarterCatalogVersion = PronunciationStarterCatalog.Version,
                    StarterPosition = x.StarterPosition,
                    AudioModelSample = PronunciationStarterCatalog.TryCreateAudioModelSample(x.Vocabulary),
                    DefaultAccentCode = PronunciationStarterCatalog.GetAccentVariants(x.Vocabulary).FirstOrDefault()?.AccentCode,
                    AccentVariants = PronunciationStarterCatalog.GetAccentVariants(x.Vocabulary).ToList(),
                    AudioAttribution = MapAudioAttribution(x.Vocabulary),
                    PriorityExplanation = new PronunciationPriorityExplanationDto
                    {
                        ErrorScore = x.Priority.ErrorScore,
                        SrsRecencyScore = x.Priority.SrsRecencyScore,
                        HardPhonemeScore = x.Priority.HardPhonemeScore,
                        CefrScore = x.Priority.CefrScore,
                        CooldownApplied = x.Priority.CooldownApplied
                    }
                };
            }).ToList();
    }

    private static PracticeWordsPagedResponseDto EmptyPage(
        int pageSize, string state, string message) => new()
        {
            PageSize = pageSize,
            EmptyState = state,
            EmptyMessage = message
        };

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static PronunciationAudioAttributionDto? MapAudioAttribution(Vocabulary vocabulary)
    {
        if (string.IsNullOrWhiteSpace(vocabulary.PronunciationAudioAttribution) ||
            string.IsNullOrWhiteSpace(vocabulary.PronunciationAudioSourceUrl) ||
            string.IsNullOrWhiteSpace(vocabulary.PronunciationAudioLicense) ||
            string.IsNullOrWhiteSpace(vocabulary.PronunciationAudioLicenseUrl))
            return null;
        return new PronunciationAudioAttributionDto
        {
            Creator = vocabulary.PronunciationAudioAttribution,
            SourceUrl = vocabulary.PronunciationAudioSourceUrl,
            License = vocabulary.PronunciationAudioLicense,
            LicenseUrl = vocabulary.PronunciationAudioLicenseUrl
        };
    }

    public async Task<VoiceConsentStatusDto> GetConsentAsync(int userId, CancellationToken ct = default)
    {
        var latest = await uow.VoiceConsent.GetLatestAsync(userId, _options.VoicePolicyVersion, ct);
        return new VoiceConsentStatusDto { Granted = latest?.Decision == VoiceConsentDecision.Granted,
            PolicyVersion = _options.VoicePolicyVersion, DecidedAt = latest?.DecidedAt };
    }

    public async Task<VoiceConsentStatusDto> RecordConsentAsync(int userId, bool granted, CancellationToken ct = default)
    {
        var record = new VoiceConsentRecord { UserId = userId, PolicyVersion = _options.VoicePolicyVersion,
            Decision = granted ? VoiceConsentDecision.Granted : VoiceConsentDecision.Withdrawn };
        await uow.VoiceConsent.AddAsync(record, ct);
        await uow.SaveChangesAsync(ct);
        if (!granted)
        {
            operationRegistry.CancelActiveForConsentWithdrawal(userId);
            var attemptLock = UserLocks[(int)((uint)userId % UserLocks.Length)];
            await attemptLock.WaitAsync(ct);
            attemptLock.Release();
        }
        return new VoiceConsentStatusDto { Granted = granted, PolicyVersion = record.PolicyVersion, DecidedAt = record.DecidedAt };
    }

    public async Task RecordModelPlaybackAsync(int userId, PronunciationModelPlaybackDto playback,
        CancellationToken ct = default)
    {
        if (playback.PlaybackEventId == Guid.Empty || playback.VocabularyId <= 0 ||
            (playback.PlaybackRate != 1d && playback.PlaybackRate != .75d) ||
            playback.StartLatencyMs < 0 || playback.StartLatencyMs > 60_000)
            throw new BadRequestException("Pronunciation model playback telemetry is invalid.");

        var progress = await uow.UserVocabularyProgress.GetUserVocabularyProgressAsync(
            userId, playback.VocabularyId, ct);
        var vocabulary = await uow.Vocabulary.GetVocabularyByIdAsync(playback.VocabularyId, ct);
        var eligibility = vocabulary is null ? null : PronunciationWordEligibilityPolicy.Evaluate(vocabulary);
        var isStarter = eligibility?.IsEligible == true && PronunciationStarterCatalog.CanonicalWords
            .Contains(eligibility.CanonicalWord, StringComparer.OrdinalIgnoreCase);
        if (eligibility?.IsEligible != true || (progress is null && !isStarter))
            throw new ForbiddenException("Vocabulary is not available for model playback.");

        var details = $"e={playback.PlaybackEventId:N};v={playback.VocabularyId};" +
            $"r={playback.PlaybackRate:0.##};c={(playback.CacheHit ? 1 : 0)};l={playback.StartLatencyMs};" +
            $"cv={PronunciationModelPlaybackDto.ContractVersion}";
        await uow.ActivityLog.CreateActivityLogAsync(new ActivityLog
        {
            UserId = userId,
            Action = "PronunciationModelPlayback",
            Details = details
        }, ct);
        await uow.SaveChangesAsync(ct);
    }

    public async Task<PronunciationAssessResponse> AssessPronunciationAsync(int userId, Guid audioAttemptId,
        int vocabularyId, string targetAccent, int durationMs, Stream audioStream, string contentType,
        int? petId, CancellationToken ct = default)
    {
        using var operation = operationRegistry.Register(userId, ct);
        var lockIndex = (int)((uint)userId % UserLocks.Length);
        var attemptLock = UserLocks[lockIndex];
        try
        {
            await attemptLock.WaitAsync(operation.Token);
        }
        catch (OperationCanceledException) when (operation.Token.IsCancellationRequested)
        {
            ThrowCancellation(operation);
            throw;
        }
        try { return await AssessCoreAsync(userId, audioAttemptId, vocabularyId, targetAccent, durationMs,
            audioStream, contentType, petId, operation); }
        catch (OperationCanceledException) when (operation.Token.IsCancellationRequested)
        {
            ThrowCancellation(operation);
            throw;
        }
        finally { attemptLock.Release(); }
    }

    private async Task<PronunciationAssessResponse> AssessCoreAsync(int userId, Guid audioAttemptId,
        int vocabularyId, string targetAccent, int durationMs, Stream audioStream, string contentType,
        int? petId, IPronunciationOperationLease operation)
    {
        var ct = operation.Token;
        if (!_options.Enabled) throw new PronunciationUnavailableException("Pronunciation assessment is disabled.");
        if (audioAttemptId == Guid.Empty) throw new BadRequestException("AudioAttemptId must be a non-empty GUID.");
        var consent = await GetConsentAsync(userId, ct);
        if (!consent.Granted) throw new VoiceConsentRequiredException();

        var progress = await uow.UserVocabularyProgress.GetUserVocabularyProgressAsync(userId, vocabularyId, ct);
        var vocabulary = await uow.Vocabulary.GetVocabularyByIdAsync(vocabularyId, ct);
        if (progress is null || vocabulary is null)
            throw new ForbiddenException("Vocabulary is not available in the user's learning scope.");
        var eligibility = PronunciationWordEligibilityPolicy.Evaluate(vocabulary);
        if (!eligibility.IsEligible)
            throw new PronunciationWordNotEligibleException(eligibility.ReasonCodes);
        targetAccent = string.IsNullOrWhiteSpace(targetAccent) ? "en-US" : targetAccent.Trim();
        if (targetAccent is not ("en-US" or "en-GB"))
            throw new PronunciationAccentVariantNotAvailableException(targetAccent);
        var accentVariant = PronunciationStarterCatalog.ResolveAccentVariant(vocabulary, targetAccent);
        if (accentVariant is null)
            throw new PronunciationAccentVariantNotAvailableException(targetAccent);
        var referenceText = accentVariant.Headword;

        byte[] audio;
        using (var ms = new MemoryStream())
        {
            var buffer = new byte[8192];
            int count;
            while ((count = await audioStream.ReadAsync(buffer, ct)) != 0)
            {
                if (ms.Length + count > PronunciationPcmAudio.MaxBytes)
                    throw new BadRequestException("Audio exceeds 2 MB.");
                await ms.WriteAsync(buffer.AsMemory(0, count), ct);
            }
            audio = ms.ToArray();
        }
        var parsedAudio = PronunciationPcmAudio.Parse(audio, contentType);
        ValidateAudioDuration(parsedAudio.DurationMs, durationMs, referenceText.Contains(' '));
        var fingerprint = Fingerprint(audio, vocabularyId, accentVariant, durationMs);
        durationMs = (int)Math.Ceiling(parsedAudio.DurationMs);

        var existing = await uow.PronunciationAttempt.GetByAudioAttemptIdAsync(userId, audioAttemptId, ct);
        if (existing is not null)
        {
            if (!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(existing.Fingerprint), Convert.FromHexString(fingerprint)))
                throw new IdempotencyConflictException();
            return Map(existing);
        }

        ValidateQuotaOptions();
        var billableSeconds = Math.Max(1, (int)Math.Ceiling(durationMs / 1000d));
        var estimatedUserMicroUsd = provider.RequiresEgressGuard
            ? checked((long)billableSeconds * (_speechDegradationOptions?.PronunciationMicroUsdPerSecond ?? 1_000L))
            : 0L;
        UserBudgetReservation? userBudgetReservation = null;
        if (_userUsageBudgetService is not null)
        {
            userBudgetReservation = await _userUsageBudgetService.ReserveAsync(
                userId,
                UserUsageCapability.Pronunciation,
                operationId: $"pron-{audioAttemptId:N}",
                providerCode: provider.Name,
                modelVersion: provider.Version,
                estimatedUnits: billableSeconds,
                estimatedMicroUsd: estimatedUserMicroUsd,
                ct);
        }

        var now = DateTime.UtcNow;
        var windowStartUtc = now.Date;
        var windowEndUtc = windowStartUtc.AddDays(1);
        var activeReservationStartUtc = now.AddMinutes(-_options.ProcessingReservationMinutes);
        var attempt = new PronunciationAttempt { AudioAttemptId = audioAttemptId, UserId = userId,
            VocabularyId = vocabularyId, Fingerprint = fingerprint, Status = PronunciationAttemptStatus.Processing,
            TargetAccent = accentVariant.AccentCode, ReferenceTextSnapshot = referenceText, PolicyVersion = _options.AssessmentPolicyVersion,
            QuotaPolicyVersion = _options.QuotaPolicyVersion, Provider = provider.Name, ProviderVersion = provider.Version,
            AttemptTime = now };
        var reservation = await uow.PronunciationAttempt.TryReserveQuotaAsync(attempt, windowStartUtc, windowEndUtc,
            activeReservationStartUtc, _options.DailyUserAttemptLimit, _options.DailyVocabularyAttemptLimit, ct);
        if (!reservation.Reserved)
        {
            if (userBudgetReservation is not null && _userUsageBudgetService is not null)
                await _userUsageBudgetService.ReleaseAsync(userBudgetReservation.LedgerId, CancellationToken.None);
            throw new PronunciationQuotaExceededException(reservation.RetryAtUtc, reservation.ExceededScope!, reservation.Limit);
        }

        var providerInvoked = false;
        try
        {
            if (provider.RequiresEgressGuard)
            {
                var admission = await _speechProviderGuard.TryAcquireAsync(
                    SpeechCapability.Pronunciation,
                    billableSeconds,
                    ct);
                if (!admission.Allowed)
                    throw new SpeechProviderPausedException(admission.FailureCode!);
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(_options.ProviderTimeoutSeconds, 1, 60)));
            var providerStartedAt = Stopwatch.GetTimestamp();
            var providerOutcome = "response";
            PronunciationAssessmentOutput result;
            try
            {
                providerInvoked = true;
                result = await provider.AssessAsync(audio, NormalizeContentType(contentType), referenceText,
                    targetAccent, timeout.Token);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested && timeout.IsCancellationRequested)
            {
                providerOutcome = "timeout";
                if (provider.RequiresEgressGuard)
                    _speechProviderGuard.ReportFailure(SpeechCapability.Pronunciation);
                throw;
            }
            catch (OperationCanceledException)
            {
                providerOutcome = "cancelled";
                throw;
            }
            catch
            {
                providerOutcome = "failure";
                if (provider.RequiresEgressGuard)
                    _speechProviderGuard.ReportFailure(SpeechCapability.Pronunciation);
                throw;
            }
            finally
            {
                RecordProviderMetrics(
                    Stopwatch.GetElapsedTime(providerStartedAt).TotalMilliseconds,
                    durationMs / 1000d, providerOutcome);
            }
            ct.ThrowIfCancellationRequested();
            attempt.QualityFlagsJson = JsonSerializer.Serialize(result.QualityFlags);
            attempt.CompletedAt = DateTime.UtcNow;
            if (PronunciationOutcomePolicy.HasBlockingAudioQualityFlag(result.QualityFlags))
            {
                if (provider.RequiresEgressGuard)
                    _speechProviderGuard.ReportSuccess(SpeechCapability.Pronunciation);
                attempt.Status = PronunciationAttemptStatus.SubstandardAudio;
                attempt.FailureCode = PronunciationOutcomePolicy.AudioQualityFailureCode;
            }
            else if (result.Confidence < .60 || result.QualityFlags.Contains("RECOGNIZED_TEXT_MISMATCH"))
            {
                if (provider.RequiresEgressGuard)
                    _speechProviderGuard.ReportSuccess(SpeechCapability.Pronunciation);
                attempt.Status = PronunciationAttemptStatus.TechnicalFailure;
                attempt.FailureCode = PronunciationOutcomePolicy.UnreliableResultFailureCode;
                attempt.QualityFlagsJson = JsonSerializer.Serialize(
                    result.QualityFlags.Append("LOW_CONFIDENCE").Distinct(StringComparer.OrdinalIgnoreCase));
            }
            else
            {
                try
                {
                    ValidateProviderResult(result);
                }
                catch
                {
                    if (provider.RequiresEgressGuard)
                        _speechProviderGuard.ReportFailure(SpeechCapability.Pronunciation);
                    throw;
                }
                if (provider.RequiresEgressGuard)
                    _speechProviderGuard.ReportSuccess(SpeechCapability.Pronunciation);
                var scoreDecision = PronunciationFeedbackPolicy.Evaluate(result.AccuracyScore, result.FluencyScore,
                    result.CompletenessScore, result.PronunciationScore);
                attempt.AccuracyScore = result.AccuracyScore; attempt.FluencyScore = result.FluencyScore;
                attempt.CompletenessScore = result.CompletenessScore; attempt.PronunciationScore = scoreDecision.OverallScore;
                attempt.Result = scoreDecision.LegacyResult; attempt.Classification = scoreDecision.Classification;
                attempt.ScoreCapReason = scoreDecision.CapReason; attempt.Status = PronunciationAttemptStatus.Completed;
                attempt.PhonemeFeedbackJson = JsonSerializer.Serialize(result.Phonemes);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning("Pronunciation provider failed for attempt {AudioAttemptId}: {FailureType}", audioAttemptId, ex.GetType().Name);
            attempt.Status = PronunciationAttemptStatus.TechnicalFailure;
            attempt.FailureCode = ex is SpeechProviderPausedException paused
                ? paused.FailureCode
                : "PROVIDER_TECHNICAL_FAILURE";
            attempt.CompletedAt = DateTime.UtcNow;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            if (userBudgetReservation is not null && _userUsageBudgetService is not null)
                await _userUsageBudgetService.ReleaseAsync(userBudgetReservation.LedgerId, CancellationToken.None);
            await PersistCancelledAttemptAsync(attempt, operation, audioAttemptId);
            ThrowCancellation(operation);
        }
        try
        {
            ct.ThrowIfCancellationRequested();
            if (attempt.Status == PronunciationAttemptStatus.Completed)
                await uow.PronunciationAttempt.CompleteWithStreakAsync(attempt,
                    attempt.Classification == PronunciationFeedbackPolicy.Mastered, ct);
            else
                await uow.SaveChangesAsync(CancellationToken.None);
            RecordAttemptMetrics(attempt);
            if (userBudgetReservation is not null && _userUsageBudgetService is not null)
            {
                if (providerInvoked)
                    await _userUsageBudgetService.CompleteAsync(
                        userBudgetReservation.LedgerId, billableSeconds, estimatedUserMicroUsd, cacheHit: false, CancellationToken.None);
                else
                    await _userUsageBudgetService.ReleaseAsync(
                        userBudgetReservation.LedgerId, CancellationToken.None);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            if (userBudgetReservation is not null && _userUsageBudgetService is not null)
                await _userUsageBudgetService.ReleaseAsync(userBudgetReservation.LedgerId, CancellationToken.None);
            await PersistCancelledAttemptAsync(attempt, operation, audioAttemptId);
            ThrowCancellation(operation);
        }
        return Map(attempt);
    }

    private async Task PersistCancelledAttemptAsync(PronunciationAttempt attempt,
        IPronunciationOperationLease operation, Guid audioAttemptId)
    {
        attempt.Status = PronunciationAttemptStatus.TechnicalFailure;
        attempt.FailureCode = operation.CancelledForConsentWithdrawal
            ? "VOICE_CONSENT_WITHDRAWN"
            : "REQUEST_CANCELLED";
        attempt.CompletedAt = DateTime.UtcNow;
        attempt.AccuracyScore = null;
        attempt.FluencyScore = null;
        attempt.CompletenessScore = null;
        attempt.PronunciationScore = null;
        attempt.Result = null;
        attempt.Classification = null;
        attempt.ScoreCapReason = null;
        attempt.StreakDisposition = null;
        attempt.QualityFlagsJson = null;
        attempt.PhonemeFeedbackJson = null;
        attempt.ConsecutivePerfectCount = 0;
        attempt.XpAwarded = 0;
        try
        {
            await uow.SaveChangesAsync(CancellationToken.None);
            RecordAttemptMetrics(attempt);
        }
        catch (Exception persistenceException)
        {
            logger.LogError(persistenceException,
                "Could not release pronunciation quota reservation for cancelled attempt {AudioAttemptId}", audioAttemptId);
        }
    }

    private static void ThrowCancellation(IPronunciationOperationLease operation)
    {
        if (operation.CancelledForConsentWithdrawal)
            throw new VoiceConsentRequiredException();
        throw new OperationCanceledException(operation.Token);
    }

    private static string AttemptMetricOutcome(PronunciationAttempt attempt) => attempt.Status switch
    {
        PronunciationAttemptStatus.Completed => "completed",
        PronunciationAttemptStatus.SubstandardAudio => "substandard_audio",
        PronunciationAttemptStatus.TechnicalFailure => "technical_failure",
        _ => "non_terminal"
    };

    private static string AttemptCauseClass(PronunciationAttempt attempt)
    {
        if (attempt.Status == PronunciationAttemptStatus.Completed) return "valid";
        if (attempt.Status == PronunciationAttemptStatus.SubstandardAudio) return "user_actionable_input";
        if (attempt.FailureCode == PronunciationOutcomePolicy.UnreliableResultFailureCode)
            return "policy_rejected";
        return attempt.FailureCode is "REQUEST_CANCELLED" or "VOICE_CONSENT_WITHDRAWN"
            ? "cancelled"
            : "system";
    }

    private void RecordProviderMetrics(double elapsedMilliseconds, double submittedAudioSeconds, string outcome)
    {
        try
        {
            operationalMetrics.RecordProviderCall(provider.Name, provider.Version, elapsedMilliseconds,
                submittedAudioSeconds, outcome);
        }
        catch (Exception exception)
        {
            logger.LogWarning("Pronunciation provider metric emission failed: {FailureType}",
                exception.GetType().Name);
        }
    }

    private void RecordAttemptMetrics(PronunciationAttempt attempt)
    {
        try
        {
            operationalMetrics.RecordAttemptOutcome(provider.Name, provider.Version, attempt.PolicyVersion,
                AttemptMetricOutcome(attempt), AttemptCauseClass(attempt));
        }
        catch (Exception exception)
        {
            logger.LogWarning("Pronunciation attempt metric emission failed: {FailureType}",
                exception.GetType().Name);
        }
    }

    public async Task<PronunciationHistoryPageDto> GetHistoryAsync(int userId, int vocabularyId,
        PronunciationHistoryKind kind, int pageNumber, int pageSize, CancellationToken ct = default)
    {
        if (vocabularyId <= 0 || pageNumber <= 0 || pageNumber > 100000 || pageSize <= 0 || pageSize > 50 ||
            !Enum.IsDefined(kind))
            throw new BadRequestException("Pronunciation history pagination is invalid.");
        var page = await uow.PronunciationAttempt.GetHistoryPageAsync(
            userId, vocabularyId, kind, pageNumber, pageSize, ct);
        return new PronunciationHistoryPageDto
        {
            VocabularyId = vocabularyId,
            Kind = kind,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = page.TotalCount,
            TotalPages = (int)Math.Ceiling((double)page.TotalCount / pageSize),
            TotalScoredCount = page.TotalScoredCount,
            TotalTechnicalFailureCount = page.TotalTechnicalFailureCount,
            TotalSubstandardAudioCount = page.TotalSubstandardAudioCount,
            Items = page.Items.Select(a => new PronunciationHistoryDto
            {
                AudioAttemptId = a.AudioAttemptId,
                AttemptTime = a.AttemptTime,
                CompletedAt = a.CompletedAt,
                EntryType = EntryType(a.Status),
                Status = a.Status.ToString(),
                OutcomeNature = PronunciationOutcomePolicy.Classify(a.Status, a.Classification)?.ToString(),
                AccuracyScore = a.AccuracyScore,
                FluencyScore = a.FluencyScore,
                CompletenessScore = a.CompletenessScore,
                PronunciationScore = a.PronunciationScore,
                Result = a.Result?.ToString(),
                Classification = a.Classification,
                TargetAccent = a.TargetAccent,
                PolicyVersion = a.PolicyVersion,
                ProviderVersion = a.ProviderVersion,
                FailureCode = a.FailureCode,
                ConsecutiveMasteredCount = a.Status == PronunciationAttemptStatus.Completed
                    ? a.ConsecutivePerfectCount : null,
                StreakDisposition = a.StreakDisposition
            }).ToList()
        };
    }

    public Task<PronunciationStatsDto> GetStatsAsync(int userId, CancellationToken ct = default) =>
        uow.PronunciationAttempt.GetUserStatsAsync(userId, ct);

    public async Task<PronunciationTrendDto> GetTrendAsync(
        int userId, int windowDays, CancellationToken ct = default)
    {
        if (windowDays < 7 || windowDays > 90)
            throw new BadRequestException("Pronunciation trend window must be between 7 and 90 days.");
        var toExclusiveUtc = DateTime.UtcNow.Date.AddDays(1);
        var fromUtc = toExclusiveUtc.AddDays(-windowDays);
        var rows = await uow.PronunciationAttempt.GetTrendRowsAsync(userId, fromUtc, toExclusiveUtc, ct);
        var sourceSegments = new List<List<PronunciationTrendSourceRow>>();
        foreach (var row in rows)
        {
            if (sourceSegments.Count == 0 || !SameTrendCohort(sourceSegments[^1][^1], row))
                sourceSegments.Add([]);
            sourceSegments[^1].Add(row);
        }
        var segments = sourceSegments.Select((source, index) => MapTrendSegment(index + 1, source)).ToList();
        var boundaries = new List<PronunciationTrendBoundaryDto>();
        for (var index = 1; index < sourceSegments.Count; index++)
        {
            var previous = sourceSegments[index - 1][^1];
            var current = sourceSegments[index][0];
            boundaries.Add(new PronunciationTrendBoundaryDto
            {
                OccurredAtUtc = current.AttemptTime,
                FromSegmentSequence = index,
                ToSegmentSequence = index + 1,
                ChangeReasons = TrendChangeReasons(previous, current),
                ComparisonAllowed = false,
                ComparisonStatus = "UNVERIFIED_EQUIVALENCE"
            });
        }
        var sampleState = rows.Count == 0
            ? "NoData"
            : segments.Any(x => x.SampleState == "Sufficient") ? "Sufficient" : "Limited";
        return new PronunciationTrendDto
        {
            WindowDays = windowDays,
            FromUtc = fromUtc,
            ToExclusiveUtc = toExclusiveUtc,
            SampleState = sampleState,
            WarningCode = sampleState switch
            {
                "NoData" => "NO_SCORABLE_DATA",
                "Limited" => "LIMITED_COMPARABLE_SAMPLE",
                _ => null
            },
            Segments = segments,
            Boundaries = boundaries
        };
    }

    private static PronunciationTrendSegmentDto MapTrendSegment(
        int sequence, IReadOnlyList<PronunciationTrendSourceRow> source)
    {
        var first = source[0];
        var sampleState = source.Count < PronunciationStatsDto.MinimumReliableSampleSize
            ? "Limited"
            : "Sufficient";
        return new PronunciationTrendSegmentDto
        {
            Sequence = sequence,
            TargetAccent = first.TargetAccent,
            PolicyVersion = first.PolicyVersion,
            Provider = first.Provider,
            ProviderVersion = first.ProviderVersion,
            StartedAtUtc = first.AttemptTime,
            EndedAtUtc = source[^1].AttemptTime,
            AttemptCount = source.Count,
            SampleState = sampleState,
            WarningCode = sampleState == "Limited" ? "LIMITED_SAMPLE" : null,
            Points = source.GroupBy(x => x.AttemptTime.Date).OrderBy(x => x.Key)
                .Select(group => new PronunciationTrendPointDto
                {
                    DateUtc = DateTime.SpecifyKind(group.Key, DateTimeKind.Utc),
                    AttemptCount = group.Count(),
                    AveragePronunciationScore = Math.Round(group.Average(x => x.PronunciationScore), 1),
                    PerfectRate = Math.Round(
                        (double)group.Count(x => x.Result == PronunciationResult.Perfect) / group.Count() * 100, 1)
                }).ToList()
        };
    }

    private static bool SameTrendCohort(PronunciationTrendSourceRow left, PronunciationTrendSourceRow right) =>
        left.TargetAccent == right.TargetAccent && left.PolicyVersion == right.PolicyVersion &&
        left.Provider == right.Provider && left.ProviderVersion == right.ProviderVersion;

    private static List<string> TrendChangeReasons(
        PronunciationTrendSourceRow previous, PronunciationTrendSourceRow current)
    {
        var reasons = new List<string>();
        if (previous.TargetAccent != current.TargetAccent) reasons.Add("ACCENT_CHANGED");
        if (previous.PolicyVersion != current.PolicyVersion) reasons.Add("POLICY_CHANGED");
        if (previous.Provider != current.Provider) reasons.Add("PROVIDER_CHANGED");
        if (previous.ProviderVersion != current.ProviderVersion) reasons.Add("PROVIDER_VERSION_CHANGED");
        return reasons;
    }

    private static void ValidateAudioDuration(double actualDurationMs, int durationMs, bool phrase)
    {
        var min = phrase ? 1000 : 500; var max = phrase ? 15000 : 6000;
        if (actualDurationMs < min || actualDurationMs > max || durationMs < min || durationMs > max ||
            Math.Abs(actualDurationMs - durationMs) > 250)
            throw new BadRequestException($"Audio duration must be between {min} and {max} ms and match its sample data.");
    }

    private static string NormalizeContentType(string value) => value.Split(';', 2)[0].Trim().ToLowerInvariant();
    private void ValidateQuotaOptions()
    {
        if (_options.DailyUserAttemptLimit <= 0 || _options.DailyVocabularyAttemptLimit <= 0 ||
            _options.DailyVocabularyAttemptLimit > _options.DailyUserAttemptLimit ||
            _options.ProcessingReservationMinutes <= 0 || string.IsNullOrWhiteSpace(_options.QuotaPolicyVersion))
            throw new InvalidOperationException("Pronunciation quota configuration is invalid.");
    }
    private static string Fingerprint(byte[] audio, int vocabularyId, AudioModelSampleDto variant, int durationMs)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(audio);
        hash.AppendData(Encoding.UTF8.GetBytes(
            $"|{vocabularyId}|{variant.AccentCode}|{variant.IpaTranscript}|{variant.Provenance.SourceSha1}|" +
            $"{variant.Provenance.DataVersion}|{durationMs}"));
        return Convert.ToHexString(hash.GetHashAndReset());
    }
    private static PronunciationResult ClassifyLegacy(double score) => score >= 80 ? PronunciationResult.Perfect : score >= 50 ? PronunciationResult.NearMiss : PronunciationResult.Wrong;
    private static void ValidateProviderResult(PronunciationAssessmentOutput x)
    {
        var scores = new[] { x.AccuracyScore, x.FluencyScore, x.CompletenessScore, x.PronunciationScore };
        if (scores.Any(s => !double.IsFinite(s) || s < 0 || s > 100) ||
            !double.IsFinite(x.Confidence) || x.Confidence < 0 || x.Confidence > 1 ||
            x.Phonemes.Any(p => !double.IsFinite(p.AccuracyScore) || p.AccuracyScore < 0 || p.AccuracyScore > 100))
            throw new PronunciationUnavailableException("Provider result is malformed.");
    }
    private static PronunciationAssessResponse Map(PronunciationAttempt a)
    {
        var phonemes = string.IsNullOrWhiteSpace(a.PhonemeFeedbackJson) ? [] :
            JsonSerializer.Deserialize<List<PhonemeAssessmentDetail>>(a.PhonemeFeedbackJson) ?? [];
        var classification = a.Classification ?? a.Result switch
        {
            PronunciationResult.Perfect => PronunciationFeedbackPolicy.Mastered,
            PronunciationResult.NearMiss => PronunciationFeedbackPolicy.NeedsPractice,
            PronunciationResult.Wrong => PronunciationFeedbackPolicy.Substandard,
            _ => null
        };
        var completed = a.Status == PronunciationAttemptStatus.Completed && classification is not null;
        return new PronunciationAssessResponse { AudioAttemptId = a.AudioAttemptId, TargetAccent = a.TargetAccent,
            Status = a.Status.ToString(),
            OutcomeNature = PronunciationOutcomePolicy.Classify(a.Status, classification)?.ToString(),
            AccuracyScore = a.AccuracyScore, FluencyScore = a.FluencyScore, CompletenessScore = a.CompletenessScore,
            PronunciationScore = a.PronunciationScore, Result = a.Result, Classification = classification,
            PolicyVersion = a.PolicyVersion, Provider = a.Provider, ProviderVersion = a.ProviderVersion,
            FailureCode = a.FailureCode, ScoreCapReason = a.ScoreCapReason,
            ConsecutiveMasteredCount = a.Status == PronunciationAttemptStatus.Completed ? a.ConsecutivePerfectCount : null,
            StreakDisposition = a.StreakDisposition,
            StreakPolicyVersion = a.Status == PronunciationAttemptStatus.Completed ? a.PolicyVersion : null,
            CanRetry = a.Status != PronunciationAttemptStatus.Completed,
            QualityFlags = string.IsNullOrWhiteSpace(a.QualityFlagsJson) ? [] : JsonSerializer.Deserialize<List<string>>(a.QualityFlagsJson) ?? [],
            Phonemes = phonemes.Select(p => new PhonemeResultDto { Phoneme = p.Phoneme,
                AccuracyScore = p.AccuracyScore, ResultLabel = ClassifyLegacy(p.AccuracyScore).ToString(),
                HighlightColor = PronunciationFeedbackPolicy.HighlightColor(p.AccuracyScore),
                CharStartIndex = p.CharStartIndex, CharLength = p.CharLength }).ToList(),
            FriendlyFeedback = completed ? PronunciationFeedbackPolicy.BuildFriendlyFeedback(classification!) : null,
            PriorityPhonemeFeedback = completed
                ? PronunciationFeedbackPolicy.BuildPriorityFeedback(a.ReferenceTextSnapshot, phonemes) : null };
    }

    private static string EntryType(PronunciationAttemptStatus status) => status switch
    {
        PronunciationAttemptStatus.Completed => "SCORED_RESULT",
        PronunciationAttemptStatus.SubstandardAudio => "SUBSTANDARD_AUDIO",
        PronunciationAttemptStatus.TechnicalFailure => "TECHNICAL_FAULT",
        _ => "PROCESSING"
    };
}

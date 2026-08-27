using WordSoul.Application.DTOs.Pronunciation;
using WordSoul.Application.Interfaces.Repositories;

namespace WordSoul.Application.Interfaces.Services;

public interface IPronunciationPracticeService
{
    Task<PracticeWordsPagedResponseDto> GetWordsForPracticePageAsync(
        int userId, GetPracticeWordsRequestDto request, CancellationToken ct = default);
    Task<VoiceConsentStatusDto> GetConsentAsync(int userId, CancellationToken ct = default);
    Task<VoiceConsentStatusDto> RecordConsentAsync(int userId, bool granted, CancellationToken ct = default);
    Task RecordModelPlaybackAsync(int userId, PronunciationModelPlaybackDto playback,
        CancellationToken ct = default);
    Task<PronunciationAssessResponse> AssessPronunciationAsync(int userId, Guid audioAttemptId,
        int vocabularyId, string targetAccent, int durationMs, Stream audioStream, string contentType,
        int? petId, CancellationToken ct = default);
    Task<PronunciationHistoryPageDto> GetHistoryAsync(int userId, int vocabularyId,
        PronunciationHistoryKind kind, int pageNumber, int pageSize, CancellationToken ct = default);
    Task<PronunciationStatsDto> GetStatsAsync(int userId, CancellationToken ct = default);
    Task<PronunciationTrendDto> GetTrendAsync(int userId, int windowDays, CancellationToken ct = default);
}

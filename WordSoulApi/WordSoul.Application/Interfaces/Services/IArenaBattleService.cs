using WordSoul.Application.DTOs.Battle;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Interfaces.Services;

/// <summary>REST-only operations for the PvE solo challenge flow.</summary>
public interface IPveMatchService
{
    Task<int> CreateSessionAsync(StartArenaBattleRequestDto dto, int userId, CancellationToken ct = default);
    Task<BattleStartedDto?> StartBattleAsync(int sessionId, int userId, CancellationToken ct = default);
    Task<SubmitAnswerResultWrapper?> SubmitAnswerAsync(SubmitRoundAnswerDto dto, int userId, CancellationToken ct = default);
    Task<MatchLifecycleDto?> PausePveBattleAsync(int sessionId, int userId, CancellationToken ct = default);
    Task<MatchLifecycleDto?> ResumePveBattleAsync(int sessionId, int userId, CancellationToken ct = default);
    Task ForfeitPveBattleAsync(int userId, CancellationToken ct = default);
}

public interface IMatchExpirationService
{
    Task<int> ExpireDueMatchesAsync(CancellationToken ct = default);
    Task<bool> CancelPveForSystemFaultAsync(int sessionId, CancellationToken ct = default);
}

/// <summary>Realtime-only operations for PvP. This boundary is disabled in Phase C.</summary>
public interface IPvpMatchService
{
    Task<PvpRoomCreatedDto> CreatePvpSessionAsync(CreatePvpSessionDto dto, int userId, CancellationToken ct = default);
    Task<(int sessionId, int opponentUserId)> JoinPvpSessionAsync(JoinPvpSessionDto dto, int userId, CancellationToken ct = default);
    Task<BattleStartedDto?> StartPvpBattleAsync(int sessionId, int userId, string connectionId, CancellationToken ct = default);
    Task<SubmitAnswerResultWrapper?> SubmitPvpAnswerAsync(SubmitRoundAnswerDto dto, int userId, CancellationToken ct = default);
    Task<MatchLifecycleDto?> PausePvpBattleAsync(string connectionId, CancellationToken ct = default);
    Task<BattleEndedDto?> ForfeitPvpBattleAsync(string connectionId, CancellationToken ct = default);
    Task<PvpRatingDto?> GetPvpRatingAsync(int userId, CancellationToken ct = default);
    Task<List<PvpLobbyRoomDto>> GetWaitingPvpRoomsAsync(CancellationToken ct = default);
    Task<List<PvpLeaderboardEntryDto>> GetPvpLeaderboardAsync(int top = 50, CancellationToken ct = default);
}

/// <summary>Read-only history shared by mode-specific API boundaries.</summary>
public interface IMatchHistoryService
{
    Task<BattleHistoryPageDto> GetBattleHistoryAsync(int userId, BattleType? type, int? gymLeaderId, int page = 1, int pageSize = 20, CancellationToken ct = default);
    Task<BattleHistoryDetailDto?> GetBattleHistoryDetailAsync(int sessionId, int userId, CancellationToken ct = default);
}

/// <summary>
/// Compatibility aggregate for the current persistence implementation. API surfaces must depend
/// on the narrow mode-specific interfaces above.
/// </summary>
public interface IArenaBattleService : IPveMatchService, IPvpMatchService, IMatchHistoryService;

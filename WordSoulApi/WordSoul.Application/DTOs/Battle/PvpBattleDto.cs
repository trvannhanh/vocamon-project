namespace WordSoul.Application.DTOs.Battle
{
    // ── Inbound (Client → REST API) ────────────────────────────────────────────

    public class CreatePvpSessionDto
    {
        /// <summary>Exactly 3 catalog Pet IDs ordered as MAIN, SUPPORT 1, SUPPORT 2.</summary>
        public List<int> SelectedPetIds { get; set; } = [];
    }

    public class JoinPvpSessionDto
    {
        public string RoomCode { get; set; } = "";
        /// <summary>Exactly 3 catalog Pet IDs ordered as MAIN, SUPPORT 1, SUPPORT 2.</summary>
        public List<int> SelectedPetIds { get; set; } = [];
    }

    /// <summary>Yêu cầu vào hàng chờ matchmaking.</summary>
    public class JoinQueueDto
    {
        /// <summary>Exactly 3 catalog Pet IDs ordered as MAIN, SUPPORT 1, SUPPORT 2.</summary>
        public List<int> SelectedPetIds { get; set; } = [];
        /// <summary>ConnectionId của BattleHub hiện tại – server dùng để push MatchFound.</summary>
        public string ConnectionId { get; set; } = "";
    }

    // ── Outbound (Server → Client) ─────────────────────────────────────────────

    public class PvpRoomCreatedDto
    {
        public int SessionId { get; set; }
        public string RoomCode { get; set; } = "";
        public string FormationDigest { get; set; } = "";
        public string FormationPolicyVersion { get; set; } = "";
    }

    /// <summary>Response khi vào queue thành công.</summary>
    public class QueueJoinedDto
    {
        public string QueueId { get; set; } = "";
        public string Status { get; set; } = "queued"; // "queued"
    }

    /// <summary>Broadcast sang P1 khi P2 join phòng (qua REST API).</summary>
    public class OpponentJoinedDto
    {
        public string OpponentName { get; set; } = "";
        public string? AvatarUrl { get; set; }
        public int OpponentRating { get; set; }
    }

    /// <summary>Thông tin ELO thay đổi sau PvP, đính kèm vào BattleEndedDto.</summary>
    public class PvpEloResultDto
    {
        public int OldRating { get; set; }
        public int RatingChange { get; set; }   // dương = tăng, âm = giảm
        public int NewRating { get; set; }
        public string OldTier { get; set; } = "";
        public string NewTier { get; set; } = "";
    }

    /// <summary>Thông tin PvP rating của user.</summary>
    public class PvpRatingDto
    {
        public int UserId { get; set; }
        public string Username { get; set; } = "";
        public int PvpRating { get; set; }
        public int PvpWins { get; set; }
        public int PvpLosses { get; set; }
        public string Tier { get; set; } = "";
    }
}

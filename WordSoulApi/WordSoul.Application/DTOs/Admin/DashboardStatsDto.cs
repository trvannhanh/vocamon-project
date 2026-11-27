namespace WordSoul.Application.DTOs.Admin
{
    public class DashboardStatsDto
    {
        public int TotalUsers { get; set; }
        public int ActiveUsersToday { get; set; }
        public int TotalVocabularySets { get; set; }
        public int TotalLearningSessions { get; set; }
        public int NewUsersThisWeek { get; set; }
        public List<TopUserDto> TopXpUsers { get; set; } = [];
        public List<MemoryStateStatDto> MemoryStateStats { get; set; } = [];
        public Dictionary<string, int> RoleCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public class MemoryStateStatDto
    {
        public string State { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class TopUserDto
    {
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public int TotalXP { get; set; }
        public int TotalAP { get; set; }
    }
}

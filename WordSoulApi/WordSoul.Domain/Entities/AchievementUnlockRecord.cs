namespace WordSoul.Domain.Entities
{
    /// <summary>
    /// Append-only evidence that an achievement tier was unlocked for a user.
    /// The database enforces at most one record per user and achievement.
    /// </summary>
    public class AchievementUnlockRecord
    {
        public long Id { get; set; }
        public int UserAchievementId { get; set; }
        public UserAchievement? UserAchievement { get; set; }
        public int UserId { get; set; }
        public int AchievementId { get; set; }
        public int ProgressValueAtUnlock { get; set; }
        public DateTime UnlockedAtUtc { get; set; }
        public required string PolicyVersion { get; set; }
    }
}

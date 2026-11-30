using System.ComponentModel.DataAnnotations;

namespace WordSoul.Application.DTOs.User
{
    public class UserDto
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Role { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
    }

    

    public class UserDetailDto : UserDto
    {
        public int Level { get; set; }
        public int TotalXP { get; set; }
        public int TotalAP { get; set; }
        public int HintBalance { get; set; }
        public int StreakDays { get; set; }
        public bool IsStreakAtRiskToday { get; set; }
        public int StreakFreezeCount { get; set; }
        public int MaxStreakFreezes { get; set; }
        public int GrowthMaterialBalance { get; set; }
        public int StreakFreezeCostGrowthMaterial { get; set; }
        public bool WasStreakProtectedYesterday { get; set; }
        public int PetCount { get; set; }
        public int? PetActiveId { get; set; }
        public string? AvatarUrl { get; set; }
        public int PvpRating { get; set; }
        public int PvpWins { get; set; }
        public int PvpLosses { get; set; }
        public DateTime? ListeningMutedUntilUtc { get; set; }
        public DateTime? SpeakingMutedUntilUtc { get; set; }
    }

   

    public class LeaderBoardDto
    {
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public int TotalXP { get; set; }
        public int TotalAP { get; set; }
    }

    public class FcmTokenDto
    {
        public string Token { get; set; } = string.Empty;
    }

    public sealed record PurchaseStreakFreezeResultDto(
        int StreakFreezeCount,
        int MaxStreakFreezes,
        int GrowthMaterialBalance,
        int CostGrowthMaterial);
}

using WordSoul.Application.DTOs.Common;
using WordSoul.Application.DTOs.Gym;

namespace WordSoul.Application.Interfaces.Services
{
    public interface IGymLeaderService
    {
        /// <summary>
        /// Trả về danh sách tất cả Gym Leader kèm trạng thái tiến trình của user.
        /// </summary>
        Task<List<GymLeaderDto>> GetAllGymsForUserAsync(int userId, CancellationToken ct = default);

        /// <summary>
        /// Trả về chi tiết một Gym Leader cụ thể, kèm tiến trình và cooldown.
        /// </summary>
        Task<GymLeaderDto?> GetGymDetailAsync(int userId, int gymId, CancellationToken ct = default);

        /// <summary>
        /// Kiểm tra và tự động unlock các Gym mà user đã đủ điều kiện.
        /// Gọi sau mỗi LearningSession hoàn thành.
        /// </summary>
        Task CheckAndUnlockGymsAsync(int userId, CancellationToken ct = default);
        
        // Admin Methods
        Task<List<AdminGymLeaderDto>> AdminGetAllGymsAsync(CancellationToken ct = default);
        Task<AdminGymLeaderDto> AdminCreateGymAsync(AdminCreateGymDto dto, CancellationToken ct = default);
        Task<AdminGymLeaderDto> AdminUpdateGymAsync(int id, GymUpdateDto dto, CancellationToken ct = default);
        Task<AdminGymLeaderDto> AdminUpdateRoomDependencyAsync(
            int id, RoomDependencyUpdateDto dto, CancellationToken ct = default);
        Task<AdminGymLeaderDto> AdminSetGymPetsAsync(int id, UpdateGymPetsDto dto, CancellationToken ct = default);
        Task<(bool Deleted, bool Deactivated)> AdminDeleteOrDeactivateGymAsync(int id, CancellationToken ct = default);
        Task<BulkOperationResultDto<AdminGymLeaderDto>> AdminCreateGymsBulkAsync(
            BulkCreateGymsRequestDto request,
            CancellationToken ct = default);
    }
}

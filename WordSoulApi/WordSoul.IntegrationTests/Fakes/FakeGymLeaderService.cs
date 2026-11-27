using WordSoul.Application.DTOs.Common;
using WordSoul.Application.DTOs.Gym;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.IntegrationTests.Fakes
{
    /// <summary>
    /// No-op implementation of IGymLeaderService for integration tests.
    /// </summary>
    public class FakeGymLeaderService : IGymLeaderService
    {
        public Task<List<GymLeaderDto>> GetAllGymsForUserAsync(int userId, CancellationToken ct = default)
            => Task.FromResult(new List<GymLeaderDto>());

        public Task<GymLeaderDto?> GetGymDetailAsync(int userId, int gymId, CancellationToken ct = default)
            => Task.FromResult<GymLeaderDto?>(null);

        public Task CheckAndUnlockGymsAsync(int userId, CancellationToken ct = default)
            => Task.CompletedTask;

        public Task<List<AdminGymLeaderDto>> AdminGetAllGymsAsync(CancellationToken ct = default)
            => Task.FromResult(new List<AdminGymLeaderDto>());

        public Task<AdminGymLeaderDto> AdminCreateGymAsync(AdminCreateGymDto dto, CancellationToken ct = default)
            => Task.FromResult(new AdminGymLeaderDto { Name = dto.Name, Title = dto.Title, GymOrder = dto.GymOrder });

        public Task<AdminGymLeaderDto> AdminUpdateGymAsync(int id, GymUpdateDto dto, CancellationToken ct = default)
            => Task.FromResult(new AdminGymLeaderDto());

        public Task<AdminGymLeaderDto> AdminUpdateRoomDependencyAsync(
            int id, RoomDependencyUpdateDto dto, CancellationToken ct = default)
            => Task.FromResult(new AdminGymLeaderDto
            {
                Id = id,
                IsActive = dto.IsActive,
                PrerequisiteRoomId = dto.PrerequisiteRoomId
            });

        public Task<AdminGymLeaderDto> AdminSetGymPetsAsync(int id, UpdateGymPetsDto dto, CancellationToken ct = default)
            => Task.FromResult(new AdminGymLeaderDto { Id = id });

        public Task<(bool Deleted, bool Deactivated)> AdminDeleteOrDeactivateGymAsync(int id, CancellationToken ct = default)
            => Task.FromResult((false, true));

        public Task<BulkOperationResultDto<AdminGymLeaderDto>> AdminCreateGymsBulkAsync(
            BulkCreateGymsRequestDto request,
            CancellationToken ct = default)
            => Task.FromResult(new BulkOperationResultDto<AdminGymLeaderDto> { DryRun = request.DryRun, TotalSubmitted = request.Gyms.Count });
    }
}

using System.Threading;
using System.Threading.Tasks;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.Interfaces.Services
{
    /// <summary>
    /// Giao diện dịch vụ quản lý Pet mà người dùng sở hữu:
    /// gán pet, bắt pet, nâng cấp pet, kích hoạt pet và gỡ pet khỏi người dùng.
    /// </summary>
    public interface IUserOwnedPetService
    {
        // ============================================================================
        // CREATE / GRANT
        // ============================================================================

        /// <summary>
        /// Gán trực tiếp một pet cho người dùng (thường dùng cho admin hoặc phần thưởng chắc chắn).
        /// </summary>
        /// <param name="assignDto">Thông tin gán pet (UserId, PetId, Level ban đầu…).</param>
        /// <param name="cancellationToken">Token hủy thao tác.</param>
        /// <returns>Thông tin UserOwnedPetDto sau khi gán, hoặc null nếu User/Pet không tồn tại.</returns>
        Task<UserOwnedPetDto?> AssignPetToUserAsync(
            AssignPetDto assignDto,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Cấp/bắt pet ngẫu nhiên theo tỷ lệ catchRate.
        /// Nếu người dùng đã sở hữu → tạo claim chờ xử lý theo policy pet trùng.
        /// Nếu chưa sở hữu → thử bắt theo xác suất.
        /// </summary>
        /// <param name="userId">ID người dùng.</param>
        /// <param name="petId">ID pet muốn cấp.</param>
        /// <param name="catchRate">Xác suất thành công (0–1).</param>
        /// <param name="cancellationToken">Token hủy thao tác.</param>
        /// <returns>
        /// Bộ 3 giá trị:
        /// <list type="bullet">
        ///   <item><description><c>alreadyOwned</c>: Người dùng đã sở hữu pet.</description></item>
        ///   <item><description><c>isSuccess</c>: Bắt thành công hay không.</description></item>
        ///   <item><description><c>bonusXp</c>: luôn bằng 0; giữ để tương thích overload cũ.</description></item>
        /// </list>
        /// </returns>
        Task<(bool alreadyOwned, bool isSuccess, int bonusXp)> GrantPetAsync(
            int userId,
            int petId,
            double catchRate,
            CancellationToken cancellationToken = default);

        Task<PetGrantResult> GrantPetAsync(
            int userId,
            int petId,
            double catchRate,
            string sourceModule,
            string referenceEventId,
            CancellationToken cancellationToken = default);

        Task<PetDuplicateResolutionResult> ResolveDuplicatePetAsync(
            int userId,
            Guid claimId,
            ResolvePetDuplicateDto request,
            CancellationToken cancellationToken = default);

        Task<double> GetPityCatchBonusAsync(
            int userId,
            int petId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(0.0);

        Task<EffortCompensationResultDto> GrantEffortCompensationAsync(
            int userId,
            int petId,
            PetRarity rarity,
            string sourceModule,
            string referenceEventId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new EffortCompensationResultDto(0, 0, 0.0, false));

        /// <summary>
        /// Tăng kinh nghiệm cho pet của người dùng và xử lý lên cấp; tiến hóa là luồng riêng.
        /// </summary>
        /// <param name="userId">ID người dùng.</param>
        /// <param name="petId">ID pet đang nâng cấp.</param>
        /// <param name="experience">XP cộng thêm (mặc định 10).</param>
        /// <param name="cancellationToken">Token hủy thao tác.</param>
        /// <returns>Thông tin level và XP mới; không tự tiến hóa.</returns>
        Task<UpgradePetDto?> UpgradePetForUserAsync(
            int userId,
            int petId,
            int experience = 10,
            CancellationToken cancellationToken = default);

        Task<UpgradePetDto> AwardPetExperienceAsync(
            int userId,
            int userOwnedPetId,
            int experience,
            string sourceModule,
            string referenceEventId,
            CancellationToken cancellationToken = default);

        Task<PetEvolutionPreviewDto> PreviewPetEvolutionAsync(
            int userId,
            int userOwnedPetId,
            CancellationToken cancellationToken = default);

        Task<PetEvolutionResultDto> EvolvePetAsync(
            int userId,
            int userOwnedPetId,
            EvolvePetRequestDto request,
            CancellationToken cancellationToken = default);

        // ============================================================================
        // UPDATE
        // ============================================================================

        /// <summary>
        /// Chọn một ownership làm pet active của người dùng bằng operation key ổn định.
        /// </summary>
        /// <param name="userId">ID người dùng.</param>
        /// <param name="userOwnedPetId">ID ownership cần kích hoạt.</param>
        /// <param name="request">Operation ID dùng lại qua retry.</param>
        /// <param name="cancellationToken">Token hủy thao tác.</param>
        /// <returns>Kết quả bất biến của lần chọn.</returns>
        Task<PetActiveSelectionResultDto> SelectActivePetAsync(
            int userId,
            int userOwnedPetId,
            SelectActivePetRequestDto request,
            CancellationToken cancellationToken = default);

        Task<PetCollectionDto> GetCollectionAsync(
            int userId,
            CancellationToken cancellationToken = default);

        Task<PetCollectionDto> SetFavoriteAsync(
            int userId,
            int userOwnedPetId,
            SetPetFavoriteRequestDto request,
            CancellationToken cancellationToken = default);

        Task<PetCollectionDto> ReorderCollectionAsync(
            int userId,
            ReorderPetCollectionRequestDto request,
            CancellationToken cancellationToken = default);

        // ============================================================================
        // DELETE
        // ============================================================================

        /// <summary>
        /// Gỡ bỏ pet khỏi người dùng (dùng cho admin hoặc hệ thống).
        /// </summary>
        /// <param name="userId">ID người dùng.</param>
        /// <param name="petId">ID pet cần gỡ.</param>
        /// <param name="cancellationToken">Token hủy thao tác.</param>
        /// <returns>true nếu xóa thành công; false nếu pet không thuộc sở hữu người dùng.</returns>
        Task<bool> RemovePetFromUserAsync(
            int userId,
            int petId,
            CancellationToken cancellationToken = default);
    }
}

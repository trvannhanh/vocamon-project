
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.IntegrationTests.Fakes
{
    public class FakeUserOwnedPetService : IUserOwnedPetService
    {
        public Task<UserOwnedPetDto?> AssignPetToUserAsync(
            AssignPetDto assignDto,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<UserOwnedPetDto?>(null);
        }

        public Task<(bool alreadyOwned, bool isSuccess, int bonusXp)> GrantPetAsync(
            int userId,
            int petId,
            double catchRate,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult((false, false, 0));
        }

        public Task<PetDuplicateResolutionResult> ResolveDuplicatePetAsync(
            int userId,
            Guid claimId,
            ResolvePetDuplicateDto request,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<PetGrantResult> GrantPetAsync(
            int userId,
            int petId,
            double catchRate,
            string sourceModule,
            string referenceEventId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new PetGrantResult(false, false, "NOT_GRANTED", null, null, []));
        }

        public Task<UpgradePetDto?> UpgradePetForUserAsync(
            int userId,
            int petId,
            int experience = 10,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<UpgradePetDto?>(null);
        }

        public Task<UpgradePetDto> AwardPetExperienceAsync(
            int userId,
            int userOwnedPetId,
            int experience,
            string sourceModule,
            string referenceEventId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new UpgradePetDto());

        public Task<PetEvolutionPreviewDto> PreviewPetEvolutionAsync(
            int userId,
            int userOwnedPetId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new PetEvolutionPreviewDto { UserOwnedPetId = userOwnedPetId });

        public Task<PetEvolutionResultDto> EvolvePetAsync(
            int userId,
            int userOwnedPetId,
            EvolvePetRequestDto request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new PetEvolutionResultDto
            {
                EvolutionOperationId = request.EvolutionOperationId,
                UserOwnedPetId = userOwnedPetId
            });

        public Task<PetActiveSelectionResultDto> SelectActivePetAsync(
            int userId,
            int userOwnedPetId,
            SelectActivePetRequestDto request,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new PetActiveSelectionResultDto
            {
                SelectionOperationId = request.SelectionOperationId,
                UserOwnedPetId = userOwnedPetId
            });
        }

        public Task<PetCollectionDto> GetCollectionAsync(
            int userId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new PetCollectionDto());

        public Task<PetCollectionDto> SetFavoriteAsync(
            int userId,
            int userOwnedPetId,
            SetPetFavoriteRequestDto request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new PetCollectionDto { Revision = request.ExpectedRevision + 1 });

        public Task<PetCollectionDto> ReorderCollectionAsync(
            int userId,
            ReorderPetCollectionRequestDto request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new PetCollectionDto { Revision = request.ExpectedRevision + 1 });

        public Task<bool> RemovePetFromUserAsync(
            int userId,
            int petId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(false);
        }
    }
}

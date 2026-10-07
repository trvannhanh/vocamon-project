
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.IntegrationTests.Fakes
{
    public class FakeSetRewardPetService(Pet? selectedPet = null) : ISetRewardPetService
    {
        public Task<Pet?> GetRandomPetBySetIdAsync(
            int vocabularySetId,
            int milestone,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<Pet?>(null);
        }

        public Task<PetRewardSelection?> SelectRewardPetAsync(
            int vocabularySetId,
            int milestone,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(selectedPet is null ? null : new PetRewardSelection(
                selectedPet, 1, "test-v1", "test-digest", "[]", 0, 1, DateTime.UtcNow));
        }
    }
}

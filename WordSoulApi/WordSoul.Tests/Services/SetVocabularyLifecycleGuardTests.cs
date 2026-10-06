using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;

namespace WordSoul.Tests.Services;

[Trait("Suite", "M02CrossFunctional")]
public sealed class SetVocabularyLifecycleGuardTests
{
    [Fact]
    public async Task AddExistingVocabulary_DeprecatedVocabulary_IsRejectedBeforeMembershipWrite()
    {
        var unitOfWork = new Mock<IUnitOfWork>();
        var setRepository = new Mock<IVocabularySetRepository>();
        var vocabularyRepository = new Mock<IVocabularyRepository>();
        var membershipRepository = new Mock<ISetVocabularyRepository>();
        unitOfWork.SetupGet(value => value.VocabularySet).Returns(setRepository.Object);
        unitOfWork.SetupGet(value => value.Vocabulary).Returns(vocabularyRepository.Object);
        unitOfWork.SetupGet(value => value.SetVocabulary).Returns(membershipRepository.Object);

        setRepository.Setup(repository => repository.GetVocabularySetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VocabularySet { Id = 10, Title = "Lifecycle", CreatedById = 42 });
        vocabularyRepository.Setup(repository => repository.GetVocabularyByIdAsync(20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Vocabulary
            {
                Id = 20,
                Word = "retired",
                RetirementStatus = VocabularyRetirementStatus.Deprecated
            });

        var service = new SetVocabularyService(
            unitOfWork.Object,
            new Mock<ILogger<SetVocabularyService>>().Object);

        var action = () => service.AddExistingVocabularyToSetAsync(10, 20, 42);

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("RETIRED_VOCABULARY_CANNOT_BE_ADDED_TO_SET");
        membershipRepository.Verify(repository => repository.CreateSetVocabularyAsync(
            It.IsAny<SetVocabulary>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}

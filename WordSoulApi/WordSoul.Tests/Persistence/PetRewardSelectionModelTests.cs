using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using WordSoul.Domain.Entities;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Tests.Persistence;

[Trait("Suite", "M06CrossFunctional")]
public sealed class PetRewardSelectionModelTests
{
    [Fact]
    public void Model_PersistsVersionAndAuditableSessionSnapshot()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new WordSoulDbContext(options);

        var config = context.Model.FindEntityType(typeof(SetRewardPet));
        config.Should().NotBeNull();
        config!.FindProperty(nameof(SetRewardPet.ConfigVersion))!.GetDefaultValue().Should().Be(1);

        var session = context.Model.FindEntityType(typeof(LearningSession));
        session.Should().NotBeNull();
        session!.FindProperty(nameof(LearningSession.PetRewardConfigVersion)).Should().NotBeNull();
        session.FindProperty(nameof(LearningSession.PetRewardConfigDigest))!.GetMaxLength().Should().Be(64);
        session.FindProperty(nameof(LearningSession.PetRewardConfigSnapshotJson)).Should().NotBeNull();
        session.FindProperty(nameof(LearningSession.PetRewardRoll)).Should().NotBeNull();
        session.FindProperty(nameof(LearningSession.PetRewardTotalWeight)).Should().NotBeNull();
        session.FindProperty(nameof(LearningSession.PetRewardSelectedAtUtc)).Should().NotBeNull();
    }
}

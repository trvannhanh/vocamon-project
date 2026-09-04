using FluentAssertions;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.IntegrationTests.Services;

[Trait("Suite", "M06PetCollectionMetrics")]
[Trait("Suite", "M06CrossFunctional")]
public sealed class PetCollectionMetricsServiceTests : IntegrationTestBase
{
    private static readonly DateTime From = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Metrics_SeparateReceiptsRecipientsAndCurrentOwners_WithConcentrationSignal()
    {
        var users = new[]
        {
            new User { Email = "metrics-1@example.test" },
            new User { Email = "metrics-2@example.test" }
        };
        var pets = new[]
        {
            new Pet { Name = "Common metric pet", Rarity = PetRarity.Common },
            new Pet { Name = "Rare metric pet", Rarity = PetRarity.Rare }
        };
        _context.AddRange(users);
        _context.AddRange(pets);
        await _context.SaveChangesAsync();
        _context.UserOwnedPets.AddRange(
            new UserOwnedPet { UserId = users[0].Id, PetId = pets[0].Id },
            new UserOwnedPet { UserId = users[1].Id, PetId = pets[0].Id },
            new UserOwnedPet { UserId = users[0].Id, PetId = pets[1].Id });
        for (var index = 0; index < 20; index++)
        {
            var isConcentratedSource = index < 15;
            _context.PetAcquisitionOperations.Add(new PetAcquisitionOperation
            {
                UserId = users[index % 2].Id,
                PetId = isConcentratedSource ? pets[0].Id : pets[1].Id,
                SourceModule = isConcentratedSource ? "M03" : "M08",
                ReferenceEventId = $"metric:{index}",
                RequestFingerprint = new string('a', 64),
                OutcomeCode = index < 5 ? "DUPLICATE_PENDING" : "GRANTED",
                CompletedAtUtc = From.AddHours(index + 1)
            });
        }
        await _context.SaveChangesAsync();

        var result = await new PetCollectionMetricsService(_context)
            .GetMetricsAsync(From, From.AddDays(2));

        result.AcquisitionReceipts.Should().Be(20);
        result.UniqueRecipients.Should().Be(2);
        result.CurrentOwners.Should().Be(2);
        result.DuplicateReceipts.Should().Be(5);
        result.DuplicateRate.Should().Be(0.25m);
        result.OwnersByRarity.Single(row => row.Rarity == "COMMON").Should().BeEquivalentTo(
            new { Rarity = "COMMON", UniqueOwners = 2, OwnedPets = 2 });
        var concentrated = result.AcquisitionsBySourceAndRarity.Single(row => row.SourceModule == "M03");
        concentrated.ReceiptShare.Should().Be(0.75m);
        concentrated.ConcentrationAnomaly.Should().BeTrue();
        result.AcquisitionsBySourceAndRarity.Single(row => row.SourceModule == "M08")
            .ConcentrationAnomaly.Should().BeFalse();

        var alerts = await new PetCollectionMetricsService(_context)
            .GetAlertsAsync(From, From.AddDays(2));
        alerts.Alerts.Select(alert => alert.Code).Should().Contain([
            "PET_ACQUISITION_INFLATION", "PET_SOURCE_CONCENTRATION"
        ]);
        alerts.Alerts.Should().OnlyContain(alert => !alert.MayMutateUserAssets);
        alerts.Alerts.Single(alert => alert.Code == "PET_SOURCE_CONCENTRATION")
            .SourceModule.Should().Be("M03");
    }

    [Fact]
    public async Task Metrics_InvalidOrExcessiveWindow_IsRejectedBeforeQuery()
    {
        var service = new PetCollectionMetricsService(_context);

        var action = () => service.GetMetricsAsync(From, From.AddDays(91));

        await action.Should().ThrowAsync<ArgumentException>();
    }
}

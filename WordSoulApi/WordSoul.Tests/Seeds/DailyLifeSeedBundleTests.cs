using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using WordSoul.Application.DTOs.Gym;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Tests.Seeds;

public class DailyLifeSeedBundleTests
{
    private static readonly JsonSerializerOptions ApiJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static string FindDailyLifeSeedDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "tools", "seeds", "dailylife");
            if (Directory.Exists(candidate))
                return candidate;
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate tools/seeds/dailylife from test execution directory.");
    }

    private static void AssertValidDataAnnotations(object dto, string context)
    {
        var results = new List<ValidationResult>();
        var valid = Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);
        valid.Should().BeTrue(
            because: $"{context} should pass DataAnnotations validation (errors: {string.Join("; ", results.Select(r => r.ErrorMessage))})");
    }

    [Fact]
    public void PetsSeed_ShouldDeserializeCleanly_AndPassPetCatalogIntegrityPolicy()
    {
        var seedDir = FindDailyLifeSeedDirectory();
        var json = File.ReadAllText(Path.Combine(seedDir, "01_pets_dailylife.json"));
        var items = JsonSerializer.Deserialize<List<BulkPetCatalogItemDto>>(json, ApiJsonOptions);

        items.Should().NotBeNull();
        items!.Should().HaveCount(9);
        items.Select(p => p.Name).Should().Contain("Quillit");

        var keyToId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            AssertValidDataAnnotations(item, $"Pet[{i}] {item.Name}");
            item.ImageRightsCleared.Should().BeTrue();
            item.IsActive.Should().BeTrue();
            ThemePetTypePolicy.IsPetTypeNativeToTheme(VocabularySetTheme.DailyLife, item.Type, item.SecondaryType)
                .Should().BeTrue(because: $"DailyLife Soulkin '{item.Name}' must match DailyLife native affinities");

            var syntheticId = i + 1;
            if (!string.IsNullOrWhiteSpace(item.TempKey))
                keyToId[item.TempKey.Trim()] = syntheticId;
            keyToId[item.Name.Trim()] = syntheticId;
        }

        var candidates = items.Select((item, i) => new Pet
        {
            Id = i + 1,
            Name = item.Name.Trim(),
            Description = item.Description.Trim(),
            Rarity = item.Rarity,
            Type = item.Type,
            SecondaryType = item.SecondaryType,
            RequiredLevel = item.RequiredLevel,
            Order = item.Order,
            IsActive = item.IsActive,
            BaseFormId = string.IsNullOrWhiteSpace(item.BaseFormKey) ? null : keyToId[item.BaseFormKey.Trim()],
            NextEvolutionId = string.IsNullOrWhiteSpace(item.NextEvolutionKey) ? null : keyToId[item.NextEvolutionKey.Trim()]
        }).ToList();

        var integrity = PetCatalogIntegrityPolicy.Evaluate([], candidates);
        integrity.IsValid.Should().BeTrue(
            because: $"DailyLife pets evolution graph must be valid (issues: {string.Join(", ", integrity.Issues.Select(x => $"{x.Code}@{x.PetId}.{x.Field}"))})");
    }

    [Fact]
    public void VocabularyWordSeeds_ShouldContain100UniqueValidA1A2WordsAcross4Sets()
    {
        var seedDir = FindDailyLifeSeedDirectory();
        var setFiles = new[]
        {
            "03_words_set1_morning_home.json",
            "03_words_set2_neighborhood.json",
            "03_words_set3_conversations.json",
            "03_words_set4_errands_time.json"
        };

        var seenWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var totalWords = 0;

        foreach (var file in setFiles)
        {
            var json = File.ReadAllText(Path.Combine(seedDir, file));
            var items = JsonSerializer.Deserialize<List<BulkVocabularyItemDto>>(json, ApiJsonOptions);

            items.Should().NotBeNull();
            items!.Should().HaveCount(25, because: $"{file} should contain exactly 25 vocabulary entries");

            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                AssertValidDataAnnotations(item, $"{file}[{i}] {item.Word}");
                item.Word.Trim().Should().NotBeEmpty();
                item.Meaning.Trim().Should().NotBeEmpty();
                item.Pronunciation.Should().NotBeNullOrWhiteSpace();
                item.Description.Should().NotBeNullOrWhiteSpace();
                item.ExampleSentence.Should().NotBeNullOrWhiteSpace();
                item.CEFRLevel.Should().BeOneOf(CEFRLevel.A1, CEFRLevel.A2);
                item.RightsCleared.Should().BeTrue();
                item.MarkPublished.Should().BeTrue();

                seenWords.Add(item.Word.Trim())
                    .Should().BeTrue(because: $"word '{item.Word}' in {file} must be unique across all 4 DailyLife sets");
                totalWords++;
            }
        }

        totalWords.Should().Be(100);
    }

    [Fact]
    public void VocabularySetMetadata_AndWardenSeed_ShouldReferenceExistingDailyLifeAssets()
    {
        var seedDir = FindDailyLifeSeedDirectory();

        var pets = JsonSerializer.Deserialize<List<BulkPetCatalogItemDto>>(
            File.ReadAllText(Path.Combine(seedDir, "01_pets_dailylife.json")),
            ApiJsonOptions)!;
        var activePetNames = pets.Where(p => p.IsActive)
            .Select(p => p.Name.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Validate 04_warden_dailylife_alden.json
        var wardens = JsonSerializer.Deserialize<List<BulkGymItemDto>>(
            File.ReadAllText(Path.Combine(seedDir, "04_warden_dailylife_alden.json")),
            ApiJsonOptions);

        wardens.Should().NotBeNull();
        wardens!.Should().HaveCount(1);

        var alden = wardens[0];
        AssertValidDataAnnotations(alden, "Warden Alden");
        alden.Name.Should().Be("Alden");
        alden.Theme.Should().Be(VocabularySetTheme.DailyLife);
        alden.RequiredCefrLevel.Should().Be(CEFRLevel.A1);
        alden.IsActive.Should().BeTrue();
        alden.Pets.Should().HaveCount(3);
        alden.Pets.Select(p => p.SlotIndex).OrderBy(x => x).Should().Equal(0, 1, 2);

        foreach (var slot in alden.Pets)
        {
            AssertValidDataAnnotations(slot, $"Alden slot {slot.SlotIndex}");
            slot.PetName.Should().NotBeNullOrWhiteSpace();
            activePetNames.Should().Contain(slot.PetName!, because: "Warden lineup must reference active DailyLife Soulkins");
        }

        // Validate 02_vocabulary_sets_dailylife.json
        using var setsDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(seedDir, "02_vocabulary_sets_dailylife.json")));
        var setElements = setsDoc.RootElement.EnumerateArray().ToList();
        setElements.Should().HaveCount(4);

        foreach (var setEl in setElements)
        {
            Enum.Parse<VocabularySetTheme>(setEl.GetProperty("theme").GetString()!).Should().Be(VocabularySetTheme.DailyLife);
            Enum.Parse<VocabularyDifficultyLevel>(setEl.GetProperty("difficultyLevel").GetString()!).Should().BeDefined();

            var wordsFile = setEl.GetProperty("wordsFile").GetString()!;
            File.Exists(Path.Combine(seedDir, wordsFile)).Should().BeTrue();

            var dropSum = 0.0;
            foreach (var reward in setEl.GetProperty("recommendedRewardPets").EnumerateArray())
            {
                var petName = reward.GetProperty("petName").GetString()!;
                petName.Should().NotBe("Quillit", because: "Quillit is the unique starter companion, not a regular set drop");
                activePetNames.Should().Contain(petName);
                dropSum += reward.GetProperty("dropRate").GetDouble();
            }

            dropSum.Should().BeApproximately(1.0, 0.001);
        }
    }
}

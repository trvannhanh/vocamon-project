using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Infrastructure.Persistence;

public sealed class CleanDeployBootstrapService(
    WordSoulDbContext db,
    IConfiguration configuration,
    ILogger<CleanDeployBootstrapService> logger) : ICleanDeployBootstrapService
{
    private static readonly IReadOnlyDictionary<PetRarity, int> RecommendedRarityPool =
        new Dictionary<PetRarity, int>
        {
            [PetRarity.Common] = 10,
            [PetRarity.Uncommon] = 5,
            [PetRarity.Rare] = 3,
            [PetRarity.Epic] = 2,
            [PetRarity.Legendary] = 1
        };

    public async Task<CleanDeployBootstrapReport> BootstrapAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var warnings = new List<string>();
        bool combatBootstrapped = false;
        string? activeVersion = null;

        // 1. Ensure an initial CombatRulesetVersion exists cleanly across all DB providers (PostgreSql / SqlServer / Sqlite)
        var existingRulesets = await db.CombatRulesetVersions
            .OrderByDescending(x => x.IsActive)
            .ThenByDescending(x => x.CreatedAtUtc)
            .ToListAsync(ct);

        if (existingRulesets.Count == 0)
        {
            var standard = CombatRulesetVersion.Publish(CombatRulesetSnapshot.Standard, "SystemBootstrap", now);
            standard.Activate(now);
            db.CombatRulesetVersions.Add(standard);
            await db.SaveChangesAsync(ct);
            combatBootstrapped = true;
            activeVersion = standard.Version;
            logger.LogInformation("Bootstrapped default active CombatRulesetVersion '{Version}'.", standard.Version);
        }
        else
        {
            activeVersion = existingRulesets.FirstOrDefault(x => x.IsActive)?.Version;
            if (activeVersion is null)
            {
                warnings.Add("CombatRulesetVersions exist in DB but none is active; battles remain paused until SuperAdmin activates a version.");
            }
        }

        // 2. Ensure an initial SuperAdmin exists if configured via environment / configuration
        bool hasSuperAdmin = await db.Users.AnyAsync(u => u.Role == UserRole.SuperAdmin, ct);
        bool superAdminBootstrapped = false;
        string? createdUsername = null;

        if (!hasSuperAdmin)
        {
            var section = configuration.GetSection("Bootstrap:SuperAdmin");
            var enabled = section.GetValue<bool?>("Enabled") ?? true;
            var username = section["Username"]?.Trim();
            var email = section["Email"]?.Trim();
            var password = section["Password"];

            if (!enabled)
            {
                warnings.Add("Bootstrap:SuperAdmin:Enabled is false and no SuperAdmin exists.");
            }
            else if (string.IsNullOrWhiteSpace(username) ||
                     string.IsNullOrWhiteSpace(email) ||
                     string.IsNullOrWhiteSpace(password))
            {
                const string msg =
                    "Clean database has no SuperAdmin user. Set Bootstrap__SuperAdmin__Username, " +
                    "Bootstrap__SuperAdmin__Email, and Bootstrap__SuperAdmin__Password (min 8 chars) to auto-provision one on startup.";
                warnings.Add(msg);
                logger.LogWarning(msg);
            }
            else if (password.Length < 8)
            {
                const string msg = "Bootstrap:SuperAdmin:Password must be at least 8 characters long. Skipping SuperAdmin bootstrap.";
                warnings.Add(msg);
                logger.LogWarning(msg);
            }
            else
            {
                var duplicateExists = await db.Users.AnyAsync(
                    u => u.Username == username || u.Email == email, ct);
                if (duplicateExists)
                {
                    var msg = $"Cannot bootstrap SuperAdmin because username '{username}' or email '{email}' is already registered.";
                    warnings.Add(msg);
                    logger.LogWarning(msg);
                }
                else
                {
                    var superAdmin = new User
                    {
                        Username = username,
                        Email = email,
                        Role = UserRole.SuperAdmin,
                        IsActive = true,
                        CreatedAt = now
                    };
                    superAdmin.PasswordHash = new PasswordHasher<User>().HashPassword(superAdmin, password);
                    db.Users.Add(superAdmin);
                    await db.SaveChangesAsync(ct);

                    superAdminBootstrapped = true;
                    createdUsername = superAdmin.Username;
                    logger.LogInformation("Bootstrapped initial SuperAdmin account '{Username}'.", superAdmin.Username);
                }
            }
        }

        return new CleanDeployBootstrapReport(
            combatBootstrapped,
            activeVersion,
            superAdminBootstrapped,
            hasSuperAdmin,
            createdUsername,
            warnings);
    }

    public async Task<SetupReadinessDto> GetSetupReadinessAsync(CancellationToken ct = default)
    {
        var hasSuperAdmin = await db.Users.AnyAsync(u => u.Role == UserRole.SuperAdmin && u.IsActive, ct);
        var activeRuleset = await db.CombatRulesetVersions
            .AsNoTracking()
            .Where(x => x.IsActive)
            .Select(x => x.Version)
            .FirstOrDefaultAsync(ct);

        var pets = await db.Pets
            .AsNoTracking()
            .Select(p => new { p.IsActive, p.Rarity, p.BaseFormId })
            .ToListAsync(ct);

        var totalPets = pets.Count;
        var activePetsList = pets.Where(p => p.IsActive).ToList();
        var starterEligible = activePetsList.Count(p => p.BaseFormId == null && p.Rarity == PetRarity.Common);
        if (starterEligible == 0)
            starterEligible = activePetsList.Count;

        var rarityBreakdown = Enum.GetValues<PetRarity>()
            .Select(r => new SetupReadinessRarityCountDto(
                r.ToString(),
                activePetsList.Count(p => p.Rarity == r),
                RecommendedRarityPool.GetValueOrDefault(r, 1)))
            .ToList();

        var totalItems = await db.Items.CountAsync(ct);
        var activeVocabularies = await db.Vocabularies
            .CountAsync(v => v.RetirementStatus == VocabularyRetirementStatus.Active, ct);
        var totalVocabularySets = await db.VocabularySets.CountAsync(ct);
        var publicActiveSets = await db.VocabularySets
            .CountAsync(vs => vs.IsActive && vs.IsPublic, ct);
        var activeDailyQuests = await db.DailyQuests.CountAsync(q => q.IsActive, ct);
        var totalAchievements = await db.Achievements.CountAsync(ct);

        var gyms = await db.GymLeaders
            .AsNoTracking()
            .Select(g => new { g.IsActive, PetCount = g.GymLeaderPets.Count })
            .ToListAsync(ct);

        var activeGyms = gyms.Count(g => g.IsActive);
        var gymsReady = gyms.Count(g => g.IsActive && g.PetCount == 3);

        var blockers = new List<string>();
        if (!hasSuperAdmin) blockers.Add("MISSING_SUPERADMIN");
        if (string.IsNullOrWhiteSpace(activeRuleset)) blockers.Add("MISSING_ACTIVE_COMBAT_RULESET");
        if (activePetsList.Count == 0) blockers.Add("MISSING_ACTIVE_PETS");
        if (activeVocabularies == 0) blockers.Add("MISSING_VOCABULARIES");
        if (publicActiveSets == 0) blockers.Add("MISSING_PUBLIC_VOCABULARY_SET");
        if (totalItems == 0) blockers.Add("MISSING_ITEMS");
        if (activeGyms == 0 || gymsReady == 0) blockers.Add("MISSING_READY_GYM_WITH_3_BOSS_PETS");

        return new SetupReadinessDto(
            hasSuperAdmin,
            !string.IsNullOrWhiteSpace(activeRuleset),
            activeRuleset,
            totalPets,
            activePetsList.Count,
            starterEligible,
            rarityBreakdown,
            totalItems,
            activeVocabularies,
            totalVocabularySets,
            publicActiveSets,
            activeDailyQuests,
            totalAchievements,
            gyms.Count,
            activeGyms,
            gymsReady,
            blockers.Count == 0,
            blockers);
    }
}

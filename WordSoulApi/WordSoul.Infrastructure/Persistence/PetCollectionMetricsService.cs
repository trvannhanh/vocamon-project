using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;

namespace WordSoul.Infrastructure.Persistence;

public sealed class PetCollectionMetricsService(WordSoulDbContext db) : IPetCollectionMetricsService
{
    public const string ContractVersion = "M06-PET-COLLECTION-METRICS-1.0";

    public async Task<PetCollectionMetricsDto> GetMetricsAsync(
        DateTime windowFromUtc,
        DateTime windowToUtc,
        CancellationToken ct = default)
    {
        if (windowFromUtc.Kind != DateTimeKind.Utc || windowToUtc.Kind != DateTimeKind.Utc ||
            windowFromUtc >= windowToUtc || windowToUtc - windowFromUtc > TimeSpan.FromDays(90))
            throw new ArgumentException("Metrics require an increasing UTC window of at most 90 days.");

        var ownerRows = await db.UserOwnedPets.AsNoTracking()
            .Where(owned => owned.Pet != null)
            .GroupBy(owned => owned.Pet!.Rarity)
            .Select(group => new
            {
                Rarity = group.Key,
                UniqueOwners = group.Select(owned => owned.UserId).Distinct().Count(),
                OwnedPets = group.Count()
            }).ToListAsync(ct);
        var owners = ownerRows.Select(row => new PetOwnerMetricDto
        {
            Rarity = row.Rarity.ToString().ToUpperInvariant(),
            UniqueOwners = row.UniqueOwners,
            OwnedPets = row.OwnedPets
        }).ToList();

        var receipts = db.PetAcquisitionOperations.AsNoTracking()
            .Where(operation => operation.CompletedAtUtc >= windowFromUtc && operation.CompletedAtUtc < windowToUtc);
        var receiptCount = await receipts.CountAsync(ct);
        var sourceRows = await receipts.Join(db.Pets.AsNoTracking(),
                operation => operation.PetId,
                pet => pet.Id,
                (operation, pet) => new { operation, pet })
            .GroupBy(row => new { row.operation.SourceModule, row.pet.Rarity })
            .Select(group => new
            {
                SourceModule = group.Key.SourceModule,
                Rarity = group.Key.Rarity,
                AcquisitionReceipts = group.Count(),
                UniqueRecipients = group.Select(row => row.operation.UserId).Distinct().Count(),
                DuplicateReceipts = group.Count(row => row.operation.OutcomeCode == "DUPLICATE_PENDING")
            }).ToListAsync(ct);
        var sourceMetrics = sourceRows.Select(row => new PetAcquisitionSourceMetricDto
        {
            SourceModule = row.SourceModule,
            Rarity = row.Rarity.ToString().ToUpperInvariant(),
            AcquisitionReceipts = row.AcquisitionReceipts,
            UniqueRecipients = row.UniqueRecipients,
            DuplicateReceipts = row.DuplicateReceipts
        }).ToList();

        foreach (var metric in sourceMetrics)
        {
            metric.ReceiptShare = receiptCount == 0
                ? 0m
                : decimal.Round((decimal)metric.AcquisitionReceipts / receiptCount, 4);
            metric.ConcentrationAnomaly = receiptCount >= 20 && metric.ReceiptShare >= 0.60m;
        }

        var duplicateCount = await receipts.CountAsync(
            operation => operation.OutcomeCode == "DUPLICATE_PENDING", ct);
        return new PetCollectionMetricsDto
        {
            ContractVersion = ContractVersion,
            WindowFromUtc = windowFromUtc,
            WindowToUtc = windowToUtc,
            AcquisitionReceipts = receiptCount,
            UniqueRecipients = await receipts.Select(operation => operation.UserId).Distinct().CountAsync(ct),
            CurrentOwners = await db.UserOwnedPets.AsNoTracking().Select(owned => owned.UserId).Distinct().CountAsync(ct),
            DuplicateReceipts = duplicateCount,
            DuplicateRate = receiptCount == 0 ? 0m : decimal.Round((decimal)duplicateCount / receiptCount, 4),
            OwnersByRarity = owners.OrderBy(metric => metric.Rarity).ToList(),
            AcquisitionsBySourceAndRarity = sourceMetrics
                .OrderBy(metric => metric.SourceModule).ThenBy(metric => metric.Rarity).ToList()
        };
    }

    public async Task<PetEconomyAlertEvaluationDto> GetAlertsAsync(
        DateTime windowFromUtc,
        DateTime windowToUtc,
        CancellationToken ct = default)
    {
        var duration = windowToUtc - windowFromUtc;
        if (windowFromUtc.Ticks < duration.Ticks)
            throw new ArgumentException("The preceding comparison window is outside the supported UTC range.");

        var current = await GetMetricsAsync(windowFromUtc, windowToUtc, ct);
        var previous = await GetMetricsAsync(windowFromUtc - duration, windowFromUtc, ct);
        return PetEconomyAlertPolicy.Evaluate(current, previous);
    }
}

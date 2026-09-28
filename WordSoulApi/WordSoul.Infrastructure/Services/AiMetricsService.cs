using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WordSoul.Application.Configuration;
using WordSoul.Application.DTOs.Vocabulary;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Enums;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

public sealed class AiMetricsService(
    WordSoulDbContext dbContext,
    IOptions<AiMetricsOptions> options) : IAiMetricsService
{
    private readonly AiMetricsOptions _options = options.Value;

    public async Task<AiQualityCostMetricsDto> GetAsync(
        DateTime periodStartUtc,
        DateTime periodEndUtc,
        CancellationToken cancellationToken = default)
    {
        if (periodStartUtc.Kind != DateTimeKind.Utc || periodEndUtc.Kind != DateTimeKind.Utc ||
            periodStartUtc >= periodEndUtc || periodEndUtc - periodStartUtc > TimeSpan.FromDays(31))
            throw new ArgumentException("AI_METRICS_PERIOD_INVALID");

        if (periodStartUtc.Day != 1 || periodStartUtc.TimeOfDay != TimeSpan.Zero ||
            periodEndUtc != periodStartUtc.AddMonths(1))
            throw new ArgumentException("AI_METRICS_PERIOD_INVALID");

        var drafts = await dbContext.AiVocabularyContentRecords.AsNoTracking()
            .Where(record => record.GeneratedAtUtc >= periodStartUtc && record.GeneratedAtUtc < periodEndUtc)
            .Select(record => new
            {
                record.ModerationStatus,
                Revisions = record.Revisions.Select(revision => new
                {
                    revision.Action,
                    revision.Reason
                }).ToList()
            })
            .ToListAsync(cancellationToken);
        var usages = await dbContext.AiProviderUsageRecords.AsNoTracking()
            .Where(record => record.StartedAtUtc >= periodStartUtc && record.StartedAtUtc < periodEndUtc)
            .ToListAsync(cancellationToken);

        var approved = drafts.Where(record => record.ModerationStatus == AiContentModerationStatus.Approved).ToList();
        var directApprovals = approved.Count(record => record.Revisions.All(revision => revision.Action != "EDITED"));
        var editedApprovals = approved.Count - directApprovals;
        var rejected = drafts.Where(record => record.ModerationStatus == AiContentModerationStatus.Rejected).ToList();
        var safetyRejections = rejected.Count(record => record.Revisions.Any(revision =>
            revision.Action == "REJECTED" && revision.Reason is not null &&
            AiStagingGovernancePolicy.CreatesRejectionBlock(revision.Reason)));
        var qualityRejections = rejected.Count - safetyRejections;
        var finalized = approved.Count + rejected.Count;
        var cost = usages.Where(record => record.Status != "BLOCKED")
            .Sum(record => record.Status is "RESERVED" or "FAILED_EXCEPTION"
                ? record.ReservedMicroUsd
                : record.FinalMicroUsd);
        var utilization = _options.MonthlyBudgetMicroUsd == 0
            ? 0
            : decimal.Round(cost * 100m / _options.MonthlyBudgetMicroUsd, 2);
        var qualityRate = Rate(qualityRejections, finalized);
        var alerts = new List<string>();
        if (qualityRate > AiMetricsPolicy.RejectionAlertPercent)
            alerts.Add(AiMetricsPolicy.QualityAlertCode);
        if (utilization >= _options.WarningThresholdPercent)
            alerts.Add(AiMetricsPolicy.BudgetWarningCode);
        if (utilization >= 100)
            alerts.Add(AiMetricsPolicy.BudgetExhaustedCode);

        var pricingVersions = usages.Select(record => record.PricingVersion)
            .Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.Ordinal).ToList();
        return new AiQualityCostMetricsDto
        {
            PeriodStartUtc = periodStartUtc,
            PeriodEndUtc = periodEndUtc,
            PolicyVersion = AiMetricsPolicy.Version,
            TotalDraftsGenerated = drafts.Count,
            FinalizedDrafts = finalized,
            PendingDrafts = drafts.Count(record => record.ModerationStatus == AiContentModerationStatus.PendingReview),
            ExpiredDrafts = drafts.Count(record => record.ModerationStatus == AiContentModerationStatus.Expired),
            DirectApprovals = directApprovals,
            EditedApprovals = editedApprovals,
            QualityRejections = qualityRejections,
            SafetyRejections = safetyRejections,
            DirectApprovalRate = Rate(directApprovals, finalized),
            HumanEditRate = Rate(editedApprovals, finalized),
            QualityRejectionRate = qualityRate,
            SafetyRejectionRate = Rate(safetyRejections, finalized),
            TotalGenerationOperations = usages.Count(record => record.Status != "BLOCKED"),
            TotalTokensConsumed = usages.Sum(record => record.ActualTokens),
            EstimatedCostMicroUsd = cost,
            MonthlyBudgetMicroUsd = _options.MonthlyBudgetMicroUsd,
            BudgetUtilizationPercent = utilization,
            PricingVersion = pricingVersions.Count switch
            {
                0 => _options.PricingVersion,
                1 => pricingVersions[0],
                _ => "MIXED"
            },
            AlertCodes = alerts
        };
    }

    private static decimal Rate(int count, int denominator) => denominator == 0
        ? 0
        : decimal.Round(count * 100m / denominator, 2);
}

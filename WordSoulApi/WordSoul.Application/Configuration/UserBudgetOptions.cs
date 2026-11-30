namespace WordSoul.Application.Configuration;

public sealed class UserBudgetOptions
{
    public const string SectionName = "UserBudget";

    public int ReservationTimeoutMinutes { get; init; } = 5;
    public int WarningThresholdPercent { get; init; } = 80;
    public Dictionary<string, UserBudgetTierPolicy> Tiers { get; init; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Free"] = new()
        {
            MonthlyBudgetMicroUsd = 150_000,   // $0.15 / month
            DailyAiCoachLimit = 10,
            DailyPronunciationLimit = 30,
            DailyAiVocabLimit = 5,
            DailyAiMediaLimit = 0
        },
        ["ProLearner"] = new()
        {
            MonthlyBudgetMicroUsd = 600_000,   // $0.60 / month
            DailyAiCoachLimit = 50,
            DailyPronunciationLimit = 100,
            DailyAiVocabLimit = 20,
            DailyAiMediaLimit = 0
        },
        ["BetaTester"] = new()
        {
            MonthlyBudgetMicroUsd = 1_000_000, // $1.00 / month
            DailyAiCoachLimit = 60,
            DailyPronunciationLimit = 120,
            DailyAiVocabLimit = 30,
            DailyAiMediaLimit = 5
        },
        ["Internal"] = new()
        {
            MonthlyBudgetMicroUsd = 3_000_000, // $3.00 / month
            DailyAiCoachLimit = 200,
            DailyPronunciationLimit = 300,
            DailyAiVocabLimit = 100,
            DailyAiMediaLimit = 50
        },
        ["Suspended"] = new()
        {
            MonthlyBudgetMicroUsd = 0,
            DailyAiCoachLimit = 0,
            DailyPronunciationLimit = 0,
            DailyAiVocabLimit = 0,
            DailyAiMediaLimit = 0
        }
    };

    public UserBudgetTierPolicy ResolveTier(string? tierCode)
    {
        if (!string.IsNullOrWhiteSpace(tierCode) && Tiers.TryGetValue(tierCode.Trim(), out var policy))
            return policy;
        return Tiers.TryGetValue("Free", out var fallback) ? fallback : new UserBudgetTierPolicy();
    }
}

public sealed class UserBudgetTierPolicy
{
    public long MonthlyBudgetMicroUsd { get; init; } = 150_000;
    public int DailyAiCoachLimit { get; init; } = 10;
    public int DailyPronunciationLimit { get; init; } = 30;
    public int DailyAiVocabLimit { get; init; } = 5;
    public int DailyAiMediaLimit { get; init; }
}

namespace WordSoul.Application.DTOs.SRS;

public sealed record FsrsShadowResult(
    int Rating,
    string ParameterVersion,
    double? DifficultyBefore,
    double DifficultyAfter,
    double? StabilityBefore,
    double StabilityAfter,
    double PredictedRetrievability,
    int ScheduledIntervalDays,
    double DesiredRetention,
    double ElapsedDays);

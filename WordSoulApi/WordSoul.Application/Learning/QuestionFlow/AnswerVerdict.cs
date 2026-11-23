using WordSoul.Domain.Enums;

namespace WordSoul.Application.Learning.QuestionFlow;

/// <summary>
/// Rich result of answer evaluation, replacing the previous bool-only check.
/// <see cref="AcademicCorrect"/> preserves the strict binary truth used by
/// SRS grading, flow transitions and progress counters. The other fields
/// drive UX-only remediation behaviour (NearMiss retry, confusion-pair
/// feedback) and are never used in academic calculations.
/// </summary>
public sealed record AnswerVerdict(
    AnswerOutcome Outcome,
    bool AcademicCorrect,
    int? LevenshteinDistance,
    string? ConfusedWithWord);

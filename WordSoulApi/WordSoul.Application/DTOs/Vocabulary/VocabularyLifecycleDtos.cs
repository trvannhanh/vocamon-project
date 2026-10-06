namespace WordSoul.Application.DTOs.Vocabulary;

public sealed record VocabularyImpactDto(
    int VocabularySetCount,
    int ActiveLearningSessionCount,
    int SrsProgressCount,
    int ActiveBattleCount,
    int ActiveLeaderboardCount,
    string Classification);

public sealed record VocabularyLifecycleMutationDto(
    Guid OperationId,
    int ExpectedSourceVersion,
    int? TargetVocabularyId = null);

public sealed record ReplaceVocabularyInSetDto(
    Guid OperationId,
    int ExpectedSourceVersion,
    int TargetVocabularyId);

public sealed record VocabularyLifecycleResultDto(
    Guid OperationId,
    string Action,
    int SourceVocabularyId,
    int? TargetVocabularyId,
    int? VocabularySetId,
    int SourceVersion,
    string ImpactClassification,
    bool Replayed,
    string PolicyVersion);

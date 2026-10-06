using WordSoul.Domain.Enums;

namespace WordSoul.Application.DTOs.Vocabulary;

public sealed record ReplaceVocabularyAssetDto(
    Guid OperationId,
    int ExpectedRevisionVersion,
    LearningAssetKind AssetKind,
    Guid NewAssetId);

public sealed record VocabularyAssetReplacementResultDto(
    Guid OperationId,
    int VocabularyId,
    LearningAssetKind AssetKind,
    Guid? OldAssetId,
    Guid NewAssetId,
    int RevisionVersion,
    string RevisionDigest,
    decimal QualityScore,
    bool Replayed,
    string PolicyVersion);

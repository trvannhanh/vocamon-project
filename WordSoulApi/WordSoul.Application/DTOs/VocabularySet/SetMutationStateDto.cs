namespace WordSoul.Application.DTOs.VocabularySet;

public sealed record SetMutationStateDto(
    int VocabularySetId,
    long ContentVersion,
    bool IsActive,
    long M03ObservedVersion,
    long M04ObservedVersion);

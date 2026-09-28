namespace WordSoul.Application.DTOs.Vocabulary;

public sealed record AiStagingCleanupSummaryDto(
    DateTime RunAtUtc,
    int ExpiredDraftsCount,
    int PurgedDraftsCount,
    long StorageBytesReclaimed);

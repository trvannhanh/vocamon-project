namespace WordSoul.Application.DTOs.Common;

public sealed class BulkOperationRowErrorDto
{
    public int RowIndex { get; set; }
    public string? Key { get; set; }
    public string ErrorCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public sealed class BulkOperationResultDto<TItem>
{
    public bool DryRun { get; set; }
    public int TotalSubmitted { get; set; }
    public int SucceededCount { get; set; }
    public int SkippedCount { get; set; }
    public int FailedCount { get; set; }
    public List<TItem> CreatedItems { get; set; } = [];
    public List<TItem> UpdatedItems { get; set; } = [];
    public List<BulkOperationRowErrorDto> Errors { get; set; } = [];
}

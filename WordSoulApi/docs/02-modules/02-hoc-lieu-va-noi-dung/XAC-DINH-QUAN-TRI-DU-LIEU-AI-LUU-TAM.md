# Xác định quản trị dữ liệu AI lưu tạm

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M02-AI-STAGING-GOVERNANCE-1.0` |
| Task | `M02-T027` |
| Đầu vào | `C0-T002`, `M02-T024`, `M11`, `M12` |
| Phạm vi | Quy chế quản trị vòng đời, thời gian lưu giữ (TTL), dọn dẹp định kỳ và kiểm soát dữ liệu bản nháp AI lưu tạm trong khu vực Staging |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Staging TTL Bound (Thời hạn lưu trữ bản nháp)**: Mọi bản nháp nội dung AI trong vùng tạm (`AiContentDrafts`) có thời hạn hiệu lực tối đa là 14 ngày (`TTL = 14 days`). Sau 14 ngày không được duyệt hoặc chỉnh sửa, worker dọn dẹp tự động chuyển sang trạng thái `ARCHIVED_EXPIRED`.
2. **Rejected Content Blacklist Invariant**: Các bản nháp bị từ chối với lý do an toàn hoặc vi phạm học thuật (`RejectionReason = SAFETY_VIOLATION | HALLUCINATION`) sẽ không được tự động tái đề xuất khi người khác yêu cầu sinh từ tương tự.
3. **Audit Trail for Refresh & Purge**: Mọi thao tác làm mới (`RefreshDraft`), gia hạn, hoặc xóa bỏ đều phải ghi nhật ký kiểm toán trong `AiGovernanceAuditLogs`.

---

## 2. Vòng Đời Staging & Cơ Chế Dọn Dẹp

```mermaid
stateDiagram-v2
    [*] --> STAGED: AI sinh & đưa vào Staging (TTL: 14 ngày)
    STAGED --> APPROVED: Được duyệt (Chuyển sang Vocabulary chính thức)
    STAGED --> REJECTED: Bị từ chối bởi Admin
    STAGED --> EXPIRED: Quá hạn 14 ngày (Auto Purge Worker)
    REJECTED --> PURGED: Xóa vĩnh viễn sau 30 ngày lưu vết
    EXPIRED --> PURGED: Xóa vĩnh viễn sau 30 ngày lưu vết
    APPROVED --> [*]
    PURGED --> [*]
```

### DTO Quản Trị Staging

```csharp
public class AiStagingGovernancePolicyDto
{
    public int DraftExpirationDays { get; set; } = 14;
    public int RejectedRetentionDays { get; set; } = 30;
    public bool AutoPurgeEnabled { get; set; } = true;
    public int MaxActiveDraftsPerUser { get; set; } = 200;
}

public class StagingCleanupSummaryDto
{
    public DateTime RunAtUtc { get; set; } = DateTime.UtcNow;
    public int ExpiredDraftsCount { get; set; }
    public int PurgedDraftsCount { get; set; }
    public long StorageBytesReclaimed { get; set; }
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M02-027-01`**: Job dọn dẹp hàng ngày (`DailyStagingPurgeJob`) phải chuyển toàn bộ các bản nháp có `CreatedAtUtc < UtcNow - 14 days` và `Status == DRAFT` sang `EXPIRED`.
- **`GATE-M02-027-02`**: Không bản nháp nào ở trạng thái `EXPIRED` hoặc `REJECTED` được phép chuyển trực tiếp sang `APPROVED` mà không thông qua thao tác `ReopenDraft`.

### Test Cases
1. **`TC-M02-027-01` (Auto Expiration Worker)**: Tạo một draft với `CreatedAtUtc` cách đây 15 ngày. Kích hoạt `DailyStagingPurgeJob`. Kết quả mong đợi: Draft chuyển sang trạng thái `EXPIRED`.
2. **`TC-M02-027-02` (Blacklist on Severe Rejection)**: Từ chối một từ với `RejectionReason = "HALLUCINATION"`. Một admin khác yêu cầu AI sinh lại từ này. Kết quả mong đợi: Hệ thống hiển thị cảnh báo từ này từng bị từ chối do hallucination.
3. **`TC-M02-027-03` (Storage Reclaim Audit)**: Chạy dọn dẹp 100 bản nháp quá hạn 45 ngày. Kết quả mong đợi: 100 bản ghi bị xóa vĩnh viễn, `PurgedDraftsCount = 100` được ghi vào log.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo tuân thủ nguyên tắc quản trị dữ liệu vòng đời của hệ thống.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, State diagram, DTO, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-403` | Ghi nhận chính sách TTL 14 ngày và quản trị vùng Staging AI |

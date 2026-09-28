# Xác định quản trị dữ liệu AI lưu tạm

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M02-AI-STAGING-GOVERNANCE-1.1` |
| Task | `M02-T027` |
| Đầu vào | `C0-T003`, `M02-T024`, `M11`, `M12`; provider/live vẫn phụ thuộc `C0-T002` |
| Phạm vi | Quy chế quản trị vòng đời, thời gian lưu giữ (TTL), dọn dẹp định kỳ và kiểm soát dữ liệu bản nháp AI lưu tạm trong khu vực Staging |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.1 — 2026-09-28 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Staging TTL Bound (Thời hạn lưu trữ bản nháp)**: Mọi `AiVocabularyContentRecord` mới có `ExpiresAtUtc = stagedAt + 14 ngày`. Edit hoặc refresh hợp lệ gia hạn lại 14 ngày và để lại audit. Worker chuyển bản `PendingReview` quá hạn sang `Expired`; `Rejected`/`Expired` được giữ thêm 30 ngày rồi purge theo batch tối đa 500.
2. **Rejected Content Blacklist Invariant**: Các bản nháp bị từ chối với lý do an toàn hoặc vi phạm học thuật (`RejectionReason = SAFETY_VIOLATION | HALLUCINATION`) sẽ không được tự động tái đề xuất khi người khác yêu cầu sinh từ tương tự.
3. **Audit Trail for Refresh & Purge**: Edit/refresh và mỗi lần cleanup đều ghi `AiContentGovernanceAuditLogs`; summary có số expired, số purged và bytes ước tính thu hồi. Audit không chứa raw provider payload hay credential.

---

## 2. Vòng Đời Staging & Cơ Chế Dọn Dẹp

```mermaid
stateDiagram-v2
    [*] --> STAGED: AI sinh & đưa vào Staging (TTL: 14 ngày)
    STAGED --> APPROVED: Được duyệt (Chuyển sang Vocabulary chính thức)
    STAGED --> REJECTED: Bị từ chối bởi Admin
    STAGED --> EXPIRED: ExpiresAtUtc <= now (AiStagingCleanupWorker)
    REJECTED --> PURGED: Xóa vĩnh viễn sau 30 ngày lưu vết
    EXPIRED --> PURGED: Xóa vĩnh viễn sau 30 ngày lưu vết
    APPROVED --> [*]
    PURGED --> [*]
```

### Boundary và dữ liệu triển khai

```csharp
public sealed record AiStagingCleanupSummaryDto(
    DateTime RunAtUtc,
    int ExpiredDraftsCount,
    int PurgedDraftsCount,
    long StorageBytesReclaimed);
```

- `POST /api/admin/ai-content/{id}/refresh` chỉ nhận bản còn `PendingReview` và bắt buộc `ExpectedRevision`; thao tác tạo revision `REFRESHED`.
- Rejection `HALLUCINATION` hoặc `SAFETY_VIOLATION` tạo `AiContentRejectionBlock` độc lập với staging record. Vì vậy purge record không làm mất blacklist.
- AI preview kiểm blacklist trước semantic cache và provider. Identity bị chặn trả `AI_CONTENT_PREVIOUSLY_REJECTED`, cho phép nhập tay và không gọi mạng.
- Migration `20260928030434_AddAiStagingGovernance` backfill expiry từ `GeneratedAtUtc + 14 ngày` và POS từ snapshot JSON trước khi ép `NOT NULL`.

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M02-027-01`**: `AiStagingCleanupWorker` chạy ngay khi khởi động rồi mỗi ngày; mỗi batch chuyển tối đa 500 bản `PendingReview` có `ExpiresAtUtc <= UtcNow` sang `Expired`.
- **`GATE-M02-027-02`**: Edit, refresh, approve và reject đều dùng pending-only guard; `Expired`/`Rejected` không thể đi thẳng sang `Approved`.

### Test Cases
1. **`TC-M02-027-01` (Auto Expiration Worker)**: bản pending quá `ExpiresAtUtc` chuyển `Expired`, tăng revision và ghi action `EXPIRED`.
2. **`TC-M02-027-02` (Blacklist on Severe Rejection)**: rejection `HALLUCINATION` tạo block canonical headword/POS; preview sau đó không đọc cache hay gọi provider.
3. **`TC-M02-027-03` (Storage Reclaim Audit)**: bản terminal quá retention bị purge, block độc lập vẫn còn, summary/audit ghi count và bytes ước tính.

---

## 4. Đối chiếu Hiện trạng và Findings

- `Approved` không nằm trong tập cleanup; provenance đã link với Vocabulary không bị worker xóa.
- RowVersion hiện có bảo vệ race giữa cleanup và moderation trên SQL Server. Kiểm thử local dùng EF InMemory; kiểm tra concurrency đa tiến trình tiếp tục ở `M02-T045`/`C0-T002`.
- Worker ghi một audit summary cho cả lần chạy kể cả khi không có record, giúp giám sát job bị ngừng.
- LocalDB migration chưa áp dụng từ sandbox vì instance thuộc tài khoản `Nhanh\tranv`; EF CLI đã nhận diện migration và sinh SQL đúng.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, State diagram, DTO, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-403`, `D-507` | TTL 14 ngày, retention 30 ngày, block độc lập và cleanup/audit runtime |
| Kiểm thử | Đạt | .NET 954/954; admin scoped lint và production build đạt |

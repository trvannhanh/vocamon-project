# Đặc tả điều kiện mở khóa phòng

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-ROOM-UNLOCK-CRITERIA-1.0` |
| Task | `M08-T006` |
| Đầu vào | `C0-T002`, `M08-T002`, `M04` |
| Phạm vi | Đặc tả các điều kiện tiên quyết (Prerequisites) để mở khóa các phòng thử thách PvE (PvE Dungeon Rooms), bao gồm cấp độ người chơi, số từ vựng đã nhớ (SRS Mastery) và hoàn thành phòng trước đó |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Explicit Multi-Condition Unlock Criteria**: Mỗi phòng đấu PvE (`DungeonRoom`) có cấu hình điều kiện mở khóa rõ ràng gồm:
   - `RequiredLevel`: Cấp độ người chơi tối thiểu trong M01.
   - `RequiredSrsMasteredWords`: Số lượng từ vựng đã đạt trạng thái nhớ vững chắc trong M04.
   - `PrerequisiteRoomId`: Mã phòng tiền đề bắt buộc phải hoàn thành trước đó.
2. **Deterministic Unlock Evaluation**: Quyết định mở khóa phòng là hàm thuần túy (pure function) dựa trên dữ liệu người dùng tại thời điểm truy vấn; không có yếu tố ngẫu nhiên hay phụ thuộc thời gian tạm thời.
3. **Clear Locked Reason Feedback**: Khi một phòng chưa đủ điều kiện mở khóa, API bắt buộc trả về danh sách chi tiết các điều kiện còn thiếu (`MissingPrerequisites`) để hiển thị trên giao diện người dùng.

---

## 2. Mô Hình Điều Kiện Mở Khóa

```mermaid
flowchart TD
    UserReq[Người dùng chọn Phòng PvE Room #K] --> QueryData[Lấy Player Level, SRS Mastered Words, Clear History]
    QueryData --> CheckLevel{Player Level >= ReqLevel?}
    CheckLevel -- Không --> LockReason1[Thiếu cấp độ]
    
    CheckLevel -- Có --> CheckSRS{SRS Mastered Words >= ReqWords?}
    CheckSRS -- Không --> LockReason2[Chưa đủ từ vựng đã nhớ]
    
    CheckSRS -- Có --> CheckPrereq{Đã Clear Prerequisite Room?}
    CheckPrereq -- Không --> LockReason3[Chưa vượt qua phòng trước]
    
    CheckPrereq -- Có --> UnlockRoom[Phòng Đã Mở Khóa: CAN_CHALLENGE]
```

### DTO Cấu Hình và Đánh Giá Mở Khóa

```csharp
public class DungeonRoomUnlockCriteriaDto
{
    public Guid RoomId { get; set; }
    public string RoomName { get; set; } = string.Empty;
    public int RequiredLevel { get; set; } = 1;
    public int RequiredSrsMasteredWords { get; set; } = 0;
    public Guid? PrerequisiteRoomId { get; set; }
    public int StaminaCost { get; set; } = 5;
}

public class RoomUnlockStatusResponseDto
{
    public Guid RoomId { get; set; }
    public bool IsUnlocked { get; set; }
    public string Status { get; set; } = "LOCKED"; // UNLOCKED, LOCKED, COMPLETED
    public List<string> MissingPrerequisites { get; set; } = new();
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M08-006-01`**: Người dùng chưa vượt qua phòng tiền đề `PrerequisiteRoomId` tuyệt đối không được phép bắt đầu trận đấu tại phòng kế tiếp (API trả về HTTP 403 `ROOM_LOCKED`).
- **`GATE-M08-006-02`**: Thiếu điều kiện nào phải trả về đúng mã mô tả điều kiện đó trong `MissingPrerequisites`.

### Test Cases
1. **`TC-M08-006-01` (First Room Default Unlocked)**: Phòng 1 (Khởi đầu) có `RequiredLevel = 1, PrerequisiteRoomId = null`. Kết quả mong đợi: `IsUnlocked = true` cho người dùng mới.
2. **`TC-M08-006-02` (Missing SRS Words Lock)**: Phòng 3 yêu cầu 50 từ SRS, người dùng mới có 30 từ. Kết quả mong đợi: `IsUnlocked = false`, `MissingPrerequisites` chứa `"Cần nhớ tối thiểu 50 từ vựng (Hiện có: 30)"`.
3. **`TC-M08-006-03` (All Criteria Met)**: Người dùng đạt đủ Level 10, 100 từ SRS và đã vượt Phòng 2. Kết quả mong đợi: Phòng 3 có `IsUnlocked = true`.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo gắn kết tiến trình học tập M04 với động lực chinh phục PvE trong M08.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Flowchart, DTO, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-420` | Ghi nhận điều kiện mở khóa phòng đa tiêu chí (Level, SRS, Phòng trước) |

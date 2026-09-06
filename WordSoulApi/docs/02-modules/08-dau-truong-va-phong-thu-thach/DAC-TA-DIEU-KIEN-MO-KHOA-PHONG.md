# Đặc tả điều kiện mở khóa phòng

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-ROOM-UNLOCK-CRITERIA-1.0` |
| Task | `M08-T006` |
| Đầu vào | `C0-T003`, `M08-T002`, `M04`; phát hành staging/live vẫn phụ thuộc `C0-T002` |
| Phạm vi | Đặc tả các điều kiện tiên quyết (Prerequisites) để mở khóa các phòng thử thách PvE (PvE Dungeon Rooms), bao gồm cấp độ người chơi, số từ vựng đã nhớ (SRS Mastery) và hoàn thành phòng trước đó |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.1 — 2026-09-07 |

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
    public int RoomId { get; set; }
    public string RoomName { get; set; } = string.Empty;
    public int RequiredLevel { get; set; } = 1;
    public int RequiredSrsMasteredWords { get; set; } = 0;
    public int? PrerequisiteRoomId { get; set; }
    public string CriteriaVersion { get; set; } = "M08-ROOM-UNLOCK-CRITERIA-1.0";
    public int StaminaCost { get; set; } = 5;
}

public class RoomUnlockStatusResponseDto
{
    public int RoomId { get; set; }
    public bool IsUnlocked { get; set; }
    public string Status { get; set; } = "LOCKED"; // UNLOCKED, LOCKED, COMPLETED
    public DateTime EvaluatedAtUtc { get; set; }
    public List<RoomUnlockRequirementDto> MissingPrerequisites { get; set; } = new();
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

- `GymLeader` là bản ghi phòng PvE hiện hữu; khóa chính `int` được giữ để tránh tạo mô hình phòng song song.
- `RoomUnlockEvaluator` đọc trực tiếp nguồn hiện tại, không tin `UserGymProgress.Status = Unlocked` cũ khi dữ liệu nguồn không còn đủ điều kiện.
- `PLAYER_LEVEL_REQUIRED`: nguồn `Users.XP`, phiên bản `M01-USER-XP-LEVEL-1.0`, công thức `1 + max(0, XP) / 100`; thiếu/XP âm mặc định Level 1.
- `SRS_MASTERED_WORDS_REQUIRED`: nguồn `UserVocabularyProgress.MemoryState = Mastered`, phiên bản `M04-SRS-MEMORY-STATE-1.0`; không có bản ghi mặc định là 0.
- `PREREQUISITE_ROOM_REQUIRED`: nguồn `UserGymProgress.Status = Defeated`, phiên bản contract; không có progress mặc định là chưa hoàn thành.
- Mỗi lần đọc danh sách/chi tiết và mỗi yêu cầu tạo trận đều đánh giá lại, trả `EvaluatedAtUtc`, `CriteriaVersion`, current/required và toàn bộ lý do thiếu.
- `POST /api/arena/setup` ném `RoomLockedException`; error boundary chuẩn hóa thành HTTP 403 `ROOM_LOCKED` và gắn `missingPrerequisites` vào Problem Details.
- Migration `20260906165936_AddRoomUnlockCriteria` backfill phòng đầu `(Level 1, Mastered 0, không prerequisite)`; phòng sau dùng threshold cũ và liên kết phòng có `GymOrder - 1`, sau đó mới bật CHECK/FK.
- Learner web hiển thị Level, số từ Mastered, phòng tiền đề, lý do khóa và thời điểm đánh giá. Việc ghi unlock exactly-once vẫn thuộc M08-T007.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Flowchart, DTO, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-420`, `D-485` | Ghi nhận evaluator nguồn hiện tại, mã lý do ổn định và authorization fail-closed |
| Implementation | Đạt | Domain policy, evaluator EF, 403 Problem Details, migration và learner UI đã hiện thực |

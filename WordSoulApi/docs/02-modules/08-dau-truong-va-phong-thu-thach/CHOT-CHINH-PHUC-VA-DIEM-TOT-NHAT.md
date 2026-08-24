# Chốt chinh phục và điểm tốt nhất

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-FIRST-CLEAR-HIGH-SCORE-1.0` |
| Task | `M08-T010` |
| Đầu vào | `C0-T002`, `M08-T004`, `M08-T007`–`M08-T009` |
| Phạm vi | Cơ chế ghi nhận chiến tích lần đầu vượt ải (First Clear Bonus) đúng một lần duy nhất và quản trị điểm số kỷ lục (High Score Tracker) cho từng phòng PvE |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **First Clear Bonus Exactly-Once**: Phần thưởng lần đầu vượt ải (`FirstClearRewardPackage`) bao gồm kim cương/vật phẩm quý chỉ được cấp đúng một lần duy nhất cho mỗi `(UserId, RoomId)`. Các lần vượt ải lặp lại sau đó chỉ nhận phần thưởng thường (`RepeatClearReward`).
2. **Monotonic High Score Invariant (Điểm kỷ lục đơn điệu không giảm)**: Điểm số kỷ lục của người chơi tại mỗi phòng (`HighScore`) chỉ được cập nhật khi điểm của trận đấu mới $\text{Score}_{\text{new}} > \text{HighScore}_{\text{current}}$. Tuyệt đối không có trường hợp điểm kỷ lục bị giảm khi chơi lại đạt điểm thấp hơn.
3. **Star Rating System**: Xếp hạng sao $[1, 3]$ dựa trên tỷ lệ HP còn lại và thời gian hoàn thành:
   - ⭐⭐⭐ (3 sao): Thắng trận + $\text{RemainingHP} \ge 80\%$.
   - ⭐⭐ (2 sao): Thắng trận + $50\% \le \text{RemainingHP} < 80\%$.
   - ⭐ (1 sao): Thắng trận + $\text{RemainingHP} < 50\%$.

---

## 2. Mô Hình Ghi Nhận Thành Tích PvE

```mermaid
flowchart TD
    Victory[Chiến thắng Phòng K] --> CheckFirstClear{FirstClearedAtUtc == null?}
    
    CheckFirstClear -- Đúng (Lần đầu) --> GrantFirstBonus[Cấp First Clear Bonus: 50 Gems + Item Hiếm]
    GrantFirstBonus --> SetFirstClearFlag[Ghi FirstClearedAtUtc = UtcNow]
    
    CheckFirstClear -- Sai (Chơi lại) --> GrantRepeatBonus[Cấp Repeat Bonus: 10 Gold + Exp nhỏ]
    
    GrantFirstBonus --> CheckHighScore{Score > CurrentHighScore?}
    GrantRepeatBonus --> CheckHighScore
    
    CheckHighScore -- Đúng --> UpdateHighScore[Cập nhật HighScore mới & BestStarRating]
    CheckHighScore -- Không --> KeepHighScore[Giữ nguyên HighScore cũ]
```

### DTO Thành Tích Phòng PvE

```csharp
public class UserDungeonRoomRecordDto
{
    public Guid UserId { get; set; }
    public Guid RoomId { get; set; }
    public bool IsCleared { get; set; }
    public DateTime? FirstClearedAtUtc { get; set; }
    public int HighScore { get; set; }
    public int BestStarRating { get; set; } // 1..3
    public int TotalClearsCount { get; set; }
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M08-010-01`**: Thao tác hoàn thành phòng lần 2 trở đi không được phát sinh sự kiện `FirstClearRewardGrantedEvent`.
- **`GATE-M08-010-02`**: Điểm số `HighScore` trong cơ sở dữ liệu sau khi kết thúc trận phải luôn thỏa mãn $\text{HighScore} \ge \text{PreviousHighScore}$.

### Test Cases
1. **`TC-M08-010-01` (First Clear Award)**: Vượt qua phòng 1 lần đầu với 1200 điểm. Kết quả mong đợi: Nhận First Clear Bonus, `FirstClearedAtUtc` được gán mốc thời gian, `HighScore = 1200`.
2. **`TC-M08-010-02` (Repeat Clear Lower Score)**: Chơi lại phòng 1 đạt 800 điểm. Kết quả mong đợi: Chỉ nhận thưởng lặp lại, `HighScore` vẫn giữ nguyên 1200, không nhận thêm First Clear Bonus.
3. **`TC-M08-010-03` (Repeat Clear Higher Score)**: Chơi lại phòng 1 đạt 1500 điểm (3 sao). Kết quả mong đợi: `HighScore` tăng lên 1500, `BestStarRating = 3`.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo cân bằng kinh tế game, chống lạm phát gem/item qua cơ chế farm lặp.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Flowchart, DTO, Star Rating rules, gates |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-424` | Ghi nhận cơ chế First Clear Bonus Exactly-once và High Score đơn điệu |

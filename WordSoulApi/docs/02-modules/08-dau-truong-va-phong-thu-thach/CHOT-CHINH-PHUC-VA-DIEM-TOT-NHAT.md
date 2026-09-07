# Chốt chinh phục và điểm tốt nhất

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-FIRST-CLEAR-HIGH-SCORE-1.1` |
| Task | `M08-T010` |
| Đầu vào implementation local | `C0-T003`, `M08-T004`, `M08-T007`–`M08-T009` |
| Cổng phát hành | `C0-T002`; tích hợp reward ledger thuộc `M08-T039`/M06 |
| Phạm vi | First clear, high score, sao, số lần clear và tín hiệu mở phòng PvE |
| Tự kiểm | 5 regression gates, unit + persistence + learner tests |
| Phiên bản | 1.1 — 2026-09-07 |

---

## 1. Invariant

1. Một `(UserId, RoomId)` chỉ có tối đa một first-clear identity và một first-clear outbox signal. Chơi lại không thay ID hoặc thời điểm first clear.
2. `HighScore` là phần trăm trả lời đúng trong trận thắng, thuộc `[0,100]`, chỉ tăng khi điểm mới lớn hơn giá trị hiện tại.
3. `BestStarRating` thuộc `[0,3]`, chỉ tăng. Trận thắng mới có 1–3 sao; `0` nghĩa là chưa có dữ liệu sao đáng tin.
4. `TotalClearsCount` chỉ tăng khi thắng; defeat/abandon/expired/system fault không được tính clear.
5. M08 ghi tiến trình và entitlement signal nhưng không sửa XP, item, gem hoặc achievement. Việc cấp reward thật cần contract/ledger M06 ở M08-T039.
6. Sau chiến thắng, việc mở phòng tiếp theo dùng evaluator/outbox của M08-T007; response trả room ID, event ID và thời điểm cho mọi phòng vừa mở.

## 2. Chính sách điểm và sao

Điểm chuẩn của implementation hiện tại là:

`ScorePercent = round(ChallengerCorrect / RoundsPlayed × 100)`

Sao dựa trên tổng HP còn lại của ba pet người chơi so với tổng max HP đã snapshot:

| Remaining HP ratio | Sao |
|---:|---:|
| `>= 80%` | 3 |
| `>= 50%` và `< 80%` | 2 |
| `< 50%` | 1 |

Ranh giới 80% và 50% là inclusive. Dữ liệu HP/max HP không hợp lệ fail-closed; client không tự tính hoặc gửi sao.

## 3. Luồng ghi nhận

```mermaid
flowchart TD
    Victory[Battle chuyển VICTORY] --> Evaluate[Tính score percent và star từ snapshot]
    Evaluate --> First{Đã từng clear?}
    First -- Chưa --> Identity[Tạo FirstClearEventId]
    Identity --> Outbox[Ghi first-clear outbox trong cùng SaveChanges]
    First -- Rồi --> Repeat[Giữ nguyên identity, không tạo outbox]
    Outbox --> Best[Max high score và best stars]
    Repeat --> Best
    Best --> Unlock[Reconcile phòng đủ điều kiện]
    Unlock --> Response[Trả first clear + high score + unlock event IDs]
```

First-clear outbox lưu `EventId`, `UserId`, `GymLeaderId`, `BattleSessionId`, UTC, score, star, policy version, reward disposition và payload tối thiểu. Unique index áp dụng độc lập cho event, battle và cặp user/phòng.

`PENDING_M06_REWARD_CONTRACT` là entitlement chưa được cấp. Không được hiển thị như XP/gem/item đã nhận. Khi M08-T039 bổ sung consumer, consumer phải idempotent theo `EventId` và chỉ đánh dấu dispatched sau khi ledger xác nhận.

## 4. API, learner và legacy

- Kết quả PvE trả `IsFirstClear`, `FirstClearEventId`, `FirstClearedAtUtc`, `HighScore`, `BestStarRating`, `TotalClearsCount`, disposition/version và `UnlockedRooms`.
- Danh sách/chi tiết gym trả cùng high score, sao, số clear và first-clear metadata; `BestScore` cũ vẫn được giữ để tương thích nhưng cùng nguồn với `HighScore`.
- Learner hiển thị sao, high score, số clear, first-clear event và room-unlock event. Entitlement pending được mô tả là đang chờ reward ledger.
- Migration kẹp `BestScore` legacy về `[0,100]`. Progress có `Status=Defeated` được backfill `TotalClearsCount=1`, disposition `LEGACY_CLEAR_NO_REPLAY` và giữ `FirstClearedAtUtc` nullable nếu lịch sử không có timestamp.
- Không tạo event hoặc reward hồi tố cho clear legacy; chơi lại một phòng legacy không được coi là first clear mới.

## 5. Regression gates

- `GATE-M08-010-01`: first victory ghi progress và đúng một outbox signal với cùng `FirstClearEventId`.
- `GATE-M08-010-02`: repeat victory không tạo signal thứ hai và không đổi identity first clear.
- `GATE-M08-010-03`: điểm thấp hơn/sao thấp hơn không làm giảm best; từng giá trị có thể tăng độc lập.
- `GATE-M08-010-04`: first-clear flow không sửa XP/item/achievement; reward vẫn pending tới M08-T039/M06.
- `GATE-M08-010-05`: phòng vừa mở trả signal có `RoomId`, `EventId`, `UnlockedAtUtc`; replay mở phòng không tạo identity mới theo D-486.

Test bao phủ chính xác ranh giới sao, first/repeat/legacy clear, monotonic values, unique persistence và absence of asset mutation; toàn bộ regression API và learner phải tiếp tục đạt.

## 6. Tự kiểm và lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| First clear exactly-once | Đạt local | Domain guard + unique outbox indexes |
| High score/star monotonic | Đạt local | Setter high score bị khóa, mutation qua policy |
| Room unlock có định danh | Đạt local | Tái sử dụng D-486 và trả signal trong response |
| Reward side effect | Hoãn có chủ đích | Chỉ ghi entitlement pending, không tạo tài sản giả |
| Release evidence | Chưa đóng | `C0-T002` vẫn là staging/live gate |
| Quyết định | `D-424`, `D-489` | D-489 hòa giải thang điểm và ranh giới reward |

Phiên bản 1.1 thay ví dụ điểm 1200/1500 bằng thang phần trăm hiện hành, tách first-clear entitlement khỏi việc cấp tài sản và bảo tồn trạng thái legacy không chắc chắn.

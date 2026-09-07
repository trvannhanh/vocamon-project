# Thiết kế đánh giá và mở khóa đúng một lần

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-IDEMPOTENT-ROOM-UNLOCK-1.0` |
| Task | `M08-T007` |
| Đầu vào implementation local | `C0-T003`, `M08-T006` |
| Release/runtime gate | `C0-T002` |
| Phạm vi | Ghi nhận lần chuyển đầu tiên sang mở khóa, bằng chứng điều kiện và durable outbox; không bao gồm worker giao event hoặc phần thưởng first-clear |
| Tự kiểm | 2 regression gates, 4 integration cases, 1 domain case |
| Phiên bản | 1.1 — 2026-09-07 |

---

## 1. Invariant và mô hình dữ liệu

1. Mỗi cặp `(UserId, GymLeaderId)` có tối đa một `UserGymProgress`; composite primary key hiện có là ràng buộc cuối cùng ở database.
2. Lần chuyển đầu tiên từ `Locked` sang `Unlocked` gắn một bộ bằng chứng bất biến: `UnlockEventId`, `UnlockedAtUtc`, `UnlockTriggerSource`, `UnlockCriteriaVersion` và `UnlockEvidenceJson`.
3. Mỗi cặp `(UserId, RoomId)` có tối đa một `RoomUnlockedOutboxMessage`. Cả progress và outbox được ghi trong cùng transaction; unique index trên event ID và cặp user/phòng chặn phát sinh kép.
4. Replay sau khi phòng đã mở trả `ALREADY_UNLOCKED`, giữ nguyên event ID, thời điểm và bằng chứng đầu tiên. Chưa đủ điều kiện trả `NOT_ELIGIBLE` và không ghi dữ liệu.
5. Outbox đảm bảo sinh durable event đúng một lần cho một lần mở phòng. Việc giao qua transport về sau là at-least-once và consumer phải idempotent; task này không tuyên bố exactly-once end-to-end.

Nguồn kích hoạt runtime hợp lệ là `PVE_VICTORY`, `LEVEL_UP`, `ADMIN_OVERRIDE` và `PROGRESSION_RECONCILIATION`. Migration dùng riêng `MIGRATION_BACKFILL` để đánh dấu dữ liệu lịch sử, không nhận giá trị này từ runtime.

## 2. Luồng xử lý đồng thời

```mermaid
sequenceDiagram
    autonumber
    participant Caller as Trigger/Reconciliation
    participant Gate as Local striped gate
    participant Service as RoomUnlockService
    participant DB as SQL database

    Caller->>Gate: userId + roomId
    Gate->>Service: vào vùng xử lý
    Service->>DB: BEGIN SERIALIZABLE
    Service->>DB: đánh giá điều kiện hiện tại và đọc progress
    alt đã mở hoặc đã chinh phục
        Service->>DB: backfill evidence + outbox nếu là dữ liệu legacy
        Service-->>Caller: ALREADY_UNLOCKED + event gốc
    else chưa đủ điều kiện
        Service-->>Caller: NOT_ELIGIBLE + điều kiện còn thiếu
    else đủ điều kiện lần đầu
        Service->>DB: INSERT/UPDATE progress + INSERT outbox
        Service->>DB: COMMIT
        Service-->>Caller: NEWLY_UNLOCKED + event mới
    end
```

`SemaphoreSlim` theo 256 stripe chỉ giảm tranh chấp trong một process và có bộ nhớ hữu hạn. Tính đúng không phụ thuộc gate này: transaction `Serializable`, composite primary key và unique outbox vẫn bảo vệ khi có nhiều process hoặc khi process khởi động lại. Không dùng Redis lease có TTL làm nguồn bảo đảm correctness vì lease có thể hết hạn khi transaction còn chạy.

## 3. Điểm kích hoạt và hồi tố

- Danh sách phòng gọi reconciliation trước khi đọc để người dùng cũ được đánh giá lại.
- Chi tiết phòng ghi nhận riêng phòng đang xem nếu đủ điều kiện.
- Tạo trận PvE ghi nhận phòng đủ điều kiện trước khi tạo phiên.
- Sau chiến thắng PvE, hệ thống reconciliation để mở các phòng vừa thỏa điều kiện.
- Luồng kiểm tra mở khóa cũ của `GymLeaderService` cùng đi qua service mới, không tự chèn progress theo một đường riêng.
- Migration tăng dần backfill mọi progress cũ có trạng thái khác `Locked`, dùng `DefeatedAt`, rồi `LastAttemptAt`, rồi UTC tại database làm thời điểm thay thế. Không rewrite lịch sử migration.

## 4. Regression gates và test cases

### Regression gates

- `GATE-M08-007-01`: database có composite PK `(UserId, GymLeaderId)`, unique `UnlockEventId` có filter và unique outbox `(UserId, RoomId)`.
- `GATE-M08-007-02`: các lời gọi đồng thời chỉ tạo một progress/unlock event; mọi replay quan sát cùng event ID và không đổi bằng chứng đầu tiên.

### Test cases

1. `TC-M08-007-01`: phòng đủ điều kiện tạo một progress `Unlocked`, một outbox và đủ metadata bằng chứng.
2. `TC-M08-007-02`: năm lời gọi đồng thời cho cùng user/phòng cho đúng một `NEWLY_UNLOCKED`, bốn `ALREADY_UNLOCKED`, một progress và một outbox.
3. `TC-M08-007-03`: reconciliation mở phòng mới đủ điều kiện và backfill phòng legacy đã chinh phục, không tạo trùng khi chạy lại.
4. `TC-M08-007-04`: phòng chưa đủ điều kiện trả `NOT_ELIGIBLE`, không tạo progress hoặc outbox.
5. `TC-M08-007-05`: domain entity từ chối ghi lần hai, vì vậy event ID, timestamp, trigger và evidence đầu tiên là bất biến.

## 5. Giới hạn và vận hành

- Fake/SQLite integration test chứng minh invariant local; tải nhiều node và transport thật vẫn cần staging/live evidence theo `C0-T002`.
- Outbox mới chỉ là durable producer record. Worker dispatch, retry, dead-letter và idempotent consumer được triển khai trong task tích hợp tương ứng trước release.
- Migration LocalDB phải được chạy dưới tài khoản Windows sở hữu instance (`Nhanh\\tranv`); sandbox không thể khởi động automatic instance của tài khoản khác.
- Payload chỉ chứa định danh nội bộ, metadata policy và evidence đã chuẩn hóa; không chứa credential, raw provider payload hoặc dữ liệu âm thanh.

## 6. Đối chiếu quyết định

| Quyết định | Nội dung |
|---|---|
| `D-421` | Giữ mục tiêu idempotent, unique theo user/phòng và bằng chứng mở khóa. |
| `D-486` | Hiện thực correctness bằng transaction `Serializable` + ràng buộc database + durable outbox; local striped gate chỉ là tối ưu, thay cho Redis lock TTL trong contract ban đầu. |

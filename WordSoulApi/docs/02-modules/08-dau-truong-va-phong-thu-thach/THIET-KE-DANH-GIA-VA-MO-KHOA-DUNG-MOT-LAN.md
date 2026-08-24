# Thiết kế đánh giá và mở khóa đúng một lần

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-IDEMPOTENT-ROOM-UNLOCK-1.0` |
| Task | `M08-T007` |
| Đầu vào | `C0-T002`, `M08-T006` |
| Phạm vi | Cơ chế đánh giá và ghi nhận sự kiện mở khóa phòng đảm bảo tính Idempotent đúng một lần (Exactly-once Room Unlock), chống lặp bản ghi và chống nhân bản phần thưởng mở phòng |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Exactly-Once Unlock Invariant**: Mỗi cặp `(UserId, RoomId)` chỉ có duy nhất một bản ghi mở khóa trong bảng `UserDungeonProgress` với trạng thái `UNLOCKED` hoặc `COMPLETED`. Mọi lần đánh giá lại sau đó (khi người dùng tăng level hoặc học thêm từ) chỉ cập nhật trạng thái nếu phòng chưa mở; nếu đã mở, kết quả giữ nguyên và không phát lại sự kiện mở khóa.
2. **Idempotent Unlock Command**: Lệnh `UnlockDungeonRoomCommand` sử dụng `Unique Constraint (UserId, RoomId)` ở tầng cơ sở dữ liệu kết hợp distributed lock để xử lý an toàn trong môi trường gọi đồng thời.
3. **Audit Timestamp & Trigger Source**: Ghi nhận thời điểm chính xác (`UnlockedAtUtc`) và nguồn kích hoạt mở khóa (`TriggerSource = PVE_VICTORY | LEVEL_UP | ADMIN_OVERRIDE`).

---

## 2. Luồng Xử Lý Mở Khóa An Toàn Đồng Thời

```mermaid
sequenceDiagram
    autonumber
    actor Player as Người chơi
    participant API as M08 Dungeon Engine
    participant Lock as Redis Distributed Lock
    participant DB as UserDungeonProgress DB

    Player->>API: Yêu cầu mở khóa Phòng K (sau khi thắng Phòng K-1)
    API->>Lock: AcquireLock("pve_unlock:user:room", TTL 5s)
    API->>DB: Kiểm tra bản ghi (UserId, RoomId)
    alt Đã tồn tại bản ghi mở khóa
        API-->>Player: Trả về trạng thái hiện tại (ALREADY_UNLOCKED)
    else Chưa tồn tại
        API->>DB: INSERT INTO UserDungeonProgress (UserId, RoomId, UNLOCKED, UtcNow)
        API->>API: Phát sự kiện RoomUnlockedIntegrationEvent
        API-->>Player: Trả về kết quả mở khóa thành công (NEWLY_UNLOCKED)
    end
    API->>Lock: ReleaseLock()
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M08-007-01`**: Cơ sở dữ liệu bắt buộc có Unique Index trên `(UserId, RoomId)` trong bảng `UserDungeonProgress`.
- **`GATE-M08-007-02`**: Gửi 10 yêu cầu mở khóa phòng đồng thời cùng lúc chỉ được sinh ra đúng 1 bản ghi DB và 1 sự kiện `RoomUnlockedIntegrationEvent`.

### Test Cases
1. **`TC-M08-007-01` (Single Unlock Success)**: Người dùng chiến thắng phòng 1, hệ thống kích hoạt mở phòng 2. Kết quả mong đợi: Bản ghi mới được tạo với `Status = "UNLOCKED"`.
2. **`TC-M08-007-02` (Concurrent Duplicate Unlock)**: Gửi 5 request mở khóa cùng 1 phòng cho 1 user song song. Kết quả mong đợi: 1 request thành công tạo mới, 4 request trả về `ALREADY_UNLOCKED`, DB có đúng 1 bản ghi.
3. **`TC-M08-007-03` (Retroactive Check for Existing Users)**: Người dùng cũ đăng nhập sau đợt cập nhật tính năng. Hệ thống quét kiểm tra mở khóa. Kết quả mong đợi: Các phòng thỏa mãn điều kiện được mở khóa đầy đủ và không bị trùng lặp.

---

## 4. Đối chiếu Hiện trạng và Findings

- Ngăn ngừa lỗi nhân bản bản ghi tiến trình trong hệ thống.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Sequence diagram, Invariant, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-421` | Ghi nhận cơ chế mở khóa phòng Exactly-once và Unique Constraint |

# Đặc tả thử lại và thời gian chờ

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-RETRY-COOLDOWN-POLICY-1.1` |
| Task | `M08-T009` |
| Đầu vào implementation local | `C0-T003`, `M08-T003`, `M08-T004` |
| Cổng phát hành | `C0-T002` cho staging/live evidence |
| Phạm vi | Cooldown tuyệt đối, một trận PvE active, phân biệt kết quả nghiệp vụ với sự cố kỹ thuật |
| Tự kiểm | 4 regression gates, unit + persistence + learner tests |
| Phiên bản | 1.1 — 2026-09-07 |

---

## 1. Mục tiêu và invariant

1. `AvailableAtUtc` do server tính từ thời điểm kết thúc; client chỉ hiển thị đếm ngược và không quyết định quyền thử lại.
2. Mỗi người dùng có tối đa một trận PvE ở `MATCH_INIT`, `IN_PROGRESS` hoặc `PAUSED`. Kiểm tra application trả lỗi dễ phục hồi; unique filtered index là hàng rào chống race giữa nhiều process.
3. Kết quả nghiệp vụ và sự cố kỹ thuật dùng mã riêng. Máy trạng thái tám trạng thái của M08-T003 không được mở rộng: sự cố hệ thống được lưu bằng lifecycle `EXPIRED` và `RetryOutcomeCode=SYSTEM_FAULT`.
4. Retry outcome được ghi đúng một lần trên trận; tiến độ phòng giữ outcome mới nhất theo thời điểm UTC và không được lùi về dữ liệu cũ.
5. Hệ thống hiện chưa có stamina reservation/ledger. Vì vậy lỗi hệ thống chỉ ghi `StaminaRefundRequired=true` và `ResourceDisposition=REFUND_REQUIRED_PENDING_RESOURCE_LEDGER`; không tự tạo balance, event hoặc khoản hoàn giả.

## 2. Ma trận kết thúc và thử lại

| Lý do | Lifecycle lưu | Outcome | Cooldown | Xử lý tài nguyên hiện tại |
|---|---|---|---:|---|
| Thắng | `VICTORY` | `VICTORY` | 0 giây | Luồng thưởng hiện hữu, không thuộc retry policy |
| Thua hợp lệ | `DEFEAT` | `DEFEAT` | 30 giây | `CONSUMED_OR_NOT_APPLICABLE` |
| Người chơi bỏ trận | `ABANDONED` | `ABANDONED` | 60 giây | `CONSUMED_OR_NOT_APPLICABLE` |
| Quá hạn | `EXPIRED` | `EXPIRED` | 0 giây | `CONSUMED_OR_NOT_APPLICABLE` |
| Lỗi hệ thống | `EXPIRED` | `SYSTEM_FAULT` | 0 giây | `REFUND_REQUIRED_PENDING_RESOURCE_LEDGER` |

Ranh giới cooldown là inclusive: request tại đúng `AvailableAtUtc` được phép. API trả `409 ROOM_COOLDOWN_ACTIVE` trước thời điểm đó, kèm `roomId`, `availableAtUtc` và `previousOutcomeCode`.

## 3. Luồng và quyền sở hữu

```mermaid
flowchart TD
    Start[Yêu cầu tạo trận PvE] --> Active{Có trận active?}
    Active -- Có --> Conflict[409 ACTIVE_MATCH_EXISTS + activeMatchId]
    Active -- Không --> Cooldown{Room còn cooldown?}
    Cooldown -- Có --> Wait[409 ROOM_COOLDOWN_ACTIVE + availableAtUtc]
    Cooldown -- Không --> Create[Tạo trận]
    Create --> Unique[Unique filtered index chống race]
    Unique --> Finish[Kết thúc và ghi outcome tuyệt đối]
    Finish --> Fault{SYSTEM_FAULT?}
    Fault -- Có --> Pending[Ghi refund-required pending ledger]
    Fault -- Không --> Consumed[Ghi consumed/not-applicable]
```

- M08 sở hữu lifecycle, retry outcome và admission guard.
- M01/M06 sẽ sở hữu reservation/ledger và consumer hoàn tài nguyên. Tích hợp này là điều kiện phát hành hành vi hoàn stamina, không phải lý do dựng dữ liệu local không có thật.
- PvP không áp dụng room cooldown; các trường retry trong DTO dùng chung là nullable.

## 4. Persistence và tương thích legacy

- `BattleSession` lưu outcome, thời điểm mở lại, policy version, cờ cần hoàn và resource disposition.
- `UserGymProgress` lưu outcome phòng mới nhất và `RetryAvailableAtUtc`.
- Unique filtered index `UX_BattleSessions_OneActivePvePerUser` chỉ bao phủ PvE active; PvP không bị ảnh hưởng.
- Migration tăng dần giữ trận active mới nhất của mỗi user; các active legacy trùng cũ hơn được đóng thành `ABANDONED` tại thời điểm backfill rồi mới tạo index.
- Terminal PvE legacy được gắn outcome theo lifecycle và thời điểm kết thúc đã lưu. Không suy đoán sự cố hệ thống từ `EXPIRED`, nên không đánh dấu refund cho lịch sử.
- Các cột cooldown theo giờ cũ được giữ tương thích schema nhưng không còn là nguồn quyết định admission.

## 5. Regression gates và test cases

- `GATE-M08-009-01`: hai lệnh tạo PvE đồng thời cho cùng user chỉ lưu tối đa một trận active; lệnh thua trả `409 ACTIVE_MATCH_EXISTS` cùng ID/lifecycle.
- `GATE-M08-009-02`: defeat lúc `12:00:00Z` bị chặn trước `12:00:30Z` và được phép đúng tại `12:00:30Z`.
- `GATE-M08-009-03`: system fault đóng trận bằng `EXPIRED/SYSTEM_FAULT`, cho retry ngay, không tăng attempt học thuật và ghi marker refund pending; không phát credit/event khi chưa có ledger.
- `GATE-M08-009-04`: victory/defeat/abandoned/expired/system-fault ánh xạ deterministic sang thời điểm tuyệt đối và outcome không thể ghi lần hai.

Các test bắt buộc gồm policy unit test, error mapping, service admission/expiry/system fault, persistence unique-index race, migration script và learner mapping của metadata xung đột.

## 6. Tự kiểm và lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Contract/code/schema đồng nhất | Đạt local | Policy, entity, API, migration và learner dùng cùng mã outcome |
| Race safety | Đạt local | Pre-check + unique filtered index |
| Không bịa tài sản | Đạt | Chỉ ghi refund-required pending cho đến khi có reservation ledger |
| Release evidence | Chưa đóng | `C0-T002` vẫn chặn staging/live |
| Quyết định | `D-423`, `D-488` | D-488 làm rõ hòa giải lifecycle và ranh giới stamina |

Phiên bản 1.1 thay `CANCELLED_SYSTEM_FAULT` ngoài máy trạng thái bằng `EXPIRED/SYSTEM_FAULT`, mở rộng active guard cho cả ba trạng thái không terminal và thay gate phát refund tức thời bằng marker bền vững chờ ledger.

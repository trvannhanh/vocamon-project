# Đặc tả thử lại và thời gian chờ

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-RETRY-COOLDOWN-POLICY-1.0` |
| Task | `M08-T009` |
| Đầu vào | `C0-T002`, `M08-T003`, `M08-T004` |
| Phạm vi | Quy định chính sách thời gian chờ (Cooldown) và giới hạn thử lại khi thất bại hoặc bỏ dở trận đấu PvE, phân biệt rõ giữa thua trận và sự cố kỹ thuật |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Defeat vs Technical Fault Distinction**:
   - **Thua trận (Legitimate Defeat)**: Người chơi trả lời sai hết HP $\rightarrow$ Bị trừ Stamina và áp dụng thời gian chờ tái đấu ngắn $\text{Cooldown} = 30\text{ giây}$ để chuẩn bị lại đội hình.
   - **Bỏ dở trận (Aborted / Surrender)**: Bị xử thua và trừ Stamina lượt đó.
   - **Lỗi kỹ thuật / Server Crash**: Trận đấu được hủy (`CANCELLED_SYSTEM_FAULT`), hoàn lại Stamina đầy đủ và không áp dụng thời gian chờ (Cooldown = 0s).
2. **Absolute Timestamp Cooldown Invariant**: Thời gian mở lại trận đấu phải được biểu diễn bằng mốc thời gian tuyệt đối (`AvailableAtUtc = UtcNow + CooldownSeconds`). Không dùng đếm lùi tương đối phụ thuộc clock của client.
3. **Single Active Match Guard**: Một người chơi tại một thời điểm chỉ có tối đa 1 trận đấu PvE ở trạng thái `IN_PROGRESS`; mọi yêu cầu bắt đầu trận mới khi trận cũ chưa kết thúc đều bị từ chối với lỗi `ACTIVE_MATCH_EXISTS`.

---

## 2. Ma Trận Xử Lý Kết Thúc Trận & Cooldown

| Lý do kết thúc | Trạng thái cuối | Trừ Stamina? | Cooldown áp dụng | Hoàn trả tài nguyên? |
|---|---|---|---|---|
| Thắng trận (Victory) | `VICTORY` | Có | 0 giây | Nhận thưởng bình thường |
| Thua trận (Defeat) | `DEFEAT` | Có | 30 giây | Không nhận thưởng |
| Người chơi tự thoát | `ABORTED` | Có | 60 giây | Không nhận thưởng |
| Trận quá hạn (Timeout 15m) | `EXPIRED` | Có | 0 giây | Không |
| Lỗi hệ thống server | `CANCELLED_SYSTEM_FAULT` | Không | 0 giây | Hoàn 100% Stamina |

```mermaid
flowchart TD
    EndMatch[Kết thúc trận đấu] --> CheckReason{Lý do kết thúc?}
    CheckReason -- Thắng trận --> VictoryFlow[Cấp thưởng & Mở khóa phòng tiếp theo]
    CheckReason -- Thua trận --> DefeatFlow[Trừ Stamina & Set Cooldown 30s]
    CheckReason -- Tự thoát / Bỏ dở --> AbortFlow[Trừ Stamina & Set Cooldown 60s]
    CheckReason -- Lỗi hệ thống / Mất mạng server --> SystemFaultFlow[Hoàn trả Stamina & Cooldown = 0s]
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M08-009-01`**: Khi đang có trận đấu ở trạng thái `IN_PROGRESS`, lệnh `StartDungeonMatchCommand` mới phải bị từ chối với HTTP 409 `ACTIVE_MATCH_EXISTS`.
- **`GATE-M08-009-02`**: Trận đấu kết thúc với `CANCELLED_SYSTEM_FAULT` phải phát sự kiện `RefundStaminaIntegrationEvent` về M01/M06.

### Test Cases
1. **`TC-M08-009-01` (Single Active Match Invariant)**: Bắt đầu trận 1, sau đó gửi request bắt đầu trận 2 ngay. Kết quả mong đợi: Request 2 bị từ chối kèm `ActiveMatchId`.
2. **`TC-M08-009-02` (System Fault Stamina Refund)**: Server gặp sự cố sập giữa trận. Worker dọn dẹp chuyển trận sang `CANCELLED_SYSTEM_FAULT`. Kết quả mong đợi: Người chơi nhận lại 5 Stamina đã trừ.
3. **`TC-M08-009-03` (Cooldown Expiration Check)**: Thua trận lúc 12:00:00 (Cooldown 30s $\rightarrow$ Available lúc 12:00:30). Gửi request lúc 12:00:15 bị chặn; gửi lúc 12:00:31 thành công.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo tính công bằng và bảo vệ tài nguyên người chơi khi gặp sự cố mạng.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Ma trận Cooldown, Flowchart, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-423` | Ghi nhận chính sách Cooldown tuyệt đối và hoàn trả tài nguyên khi lỗi kỹ thuật |

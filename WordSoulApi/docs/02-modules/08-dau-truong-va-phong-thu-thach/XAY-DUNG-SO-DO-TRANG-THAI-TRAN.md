# Xây dựng sơ đồ trạng thái trận M08

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-MATCH-STATE-MACHINE-1.0` |
| Task | M08-T003 |
| Đầu vào | M08-PVE-PVP-TAXONOMY-1.0 (M08-T002) |
| Phạm vi | Đặc tả máy trạng thái trận đấu (Match Lifecycle State Machine) bao gồm 8 trạng thái chuẩn, điều kiện chuyển đổi, xử lý hủy trận, quá hạn và đối soát kết quả |
| Tự kiểm | C-G05 |
| Phiên bản | 1.2 — 2026-09-05 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa toàn bộ vòng đời trạng thái của một trận đấu trong M08.

- **Vòng Đời Trạng Thái Bất Biến (`Deterministic State Lifecycle Invariant`)**:
  - Máy trạng thái bao gồm 8 trạng thái chuẩn:
    1. `MATCH_INIT`: Đang khởi tạo, tải snapshot câu hỏi và chỉ số quái.
    2. `IN_PROGRESS`: Trận đấu đang diễn ra theo từng lượt.
    3. `PAUSED`: Tạm dừng do người chơi rời màn hình hoặc mất kết nối.
    4. `VICTORY`: Người chơi tiêu diệt boss, thắng trận.
    5. `DEFEAT`: Người chơi hết HP, thua trận.
    6. `DRAW`: Hai bên PvP bằng điểm và trạng thái sau đủ 7 vòng.
    7. `ABANDONED`: Người chơi chủ động đầu hàng hoặc bỏ dở trận đấu.
    8. `EXPIRED`: Quá hạn thời gian tối đa của phiên đấu (TTL = 15 phút).
- **Trạng Thái Đóng Băng Cuối Cùng (`Terminal State Freeze`)**:
  - Các trạng thái `VICTORY`, `DEFEAT`, `DRAW`, `ABANDONED`, `EXPIRED` là trạng thái kết thúc (Terminal). Sau khi đã vào trạng thái kết thúc, trận đấu không thể nhận thêm bất kỳ lượt trả lời nào.

## 2. Sơ Đồ Máy Trạng Thái Trận Đấu (Match State Machine Diagram)

```mermaid
stateDiagram-v2
    [*] --> MATCH_INIT: CreateMatchSession(RoomId)
    MATCH_INIT --> IN_PROGRESS: LoadSnapshotSuccess()
    
    IN_PROGRESS --> PAUSED: AppBackground / NetworkLoss
    PAUSED --> IN_PROGRESS: ResumeMatch()
    
    IN_PROGRESS --> VICTORY: BossHp <= 0
    IN_PROGRESS --> DEFEAT: PlayerHp <= 0
    IN_PROGRESS --> DRAW: PvPEqualAfter7Rounds()
    IN_PROGRESS --> ABANDONED: Surrender()
    IN_PROGRESS --> EXPIRED: SessionTimeout(>15m)
    PAUSED --> EXPIRED: PauseTimeout(>5m)
    
    VICTORY --> [*]: FinalizeRewards()
    DEFEAT --> [*]: LogHistory()
    DRAW --> [*]: LogHistory()
    ABANDONED --> [*]: CleanSession()
    EXPIRED --> [*]: EvictSession()
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `MSM-G01`: Không thể chuyển trạng thái từ `VICTORY`/`DEFEAT` ngược lại `IN_PROGRESS`.
- `MSM-G02`: Phiên trận đấu quá 15 phút tự động chuyển sang `EXPIRED` và thu hồi tài nguyên lock.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `MSM03-01` | Người chơi đánh đòn kết liễu làm HP Boss về 0 | Trận đấu chuyển sang `VICTORY`, sinh sự kiện trao thưởng vượt ải. |
| `MSM03-02` | Người chơi gửi câu trả lời khi trận đấu đã `VICTORY` | Server từ chối với lỗi HTTP 409 `MATCH_ALREADY_FINALIZED`. |
| `MSM03-03` | Người chơi tạm dừng trận đấu quá 5 phút | Trận đấu chuyển sang `EXPIRED`, kết quả được ghi nhận là bỏ dở. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M08-MSM-F01` | Dùng policy domain thuần `MatchLifecycleStateMachine` thay vì thêm thư viện runtime | Chuyển đổi được kiểm soát tập trung, fail-closed và dễ kiểm thử xác định | M08-T003 |

## 5. Tự kiểm M08-T003
- Đã hoàn thành đặc tả `M08-MATCH-STATE-MACHINE-1.0`.
- Chốt 8 trạng thái chuẩn, quy tắc terminal state freeze và timeout 15 phút.
- Ghi nhận 2 Regression Gates (`MSM-G01`–`MSM-G02`) và 3 Test Cases (`MSM03-01`–`MSM03-03`).

### 5.1. Hiện thực 1.0

- `BattleSession` chỉ thay đổi lifecycle qua `InitializeLifecycle`, `TransitionTo` và `ExpireIfDue`; năm trạng thái terminal không có cạnh chuyển ra.
- `MATCH_INIT` bao phủ giai đoạn chờ đối thủ; readiness vẫn là hai cờ `P1Ready`/`P2Ready`, không tạo thêm lifecycle thứ tám.
- PvE có endpoint pause/resume và đóng băng đồng hồ vòng tối đa 5 phút. PvP mất kết nối chuyển sang `PAUSED`, đồng hồ vòng tiếp tục chạy và chỉ có cửa sổ 30 giây để kết nối lại.
- Worker quét mỗi phút và đóng các phiên quá TTL tuyệt đối 15 phút hoặc pause timeout 5 phút thành `EXPIRED`.
- API từ chối thao tác trên terminal match bằng HTTP 409 và mã ổn định `MATCH_ALREADY_FINALIZED`.
- Migration `20260905134207_AddMatchLifecycleStateMachine` bổ sung mốc thời gian/index, backfill dữ liệu cũ và tách `Completed` thành `VICTORY`/`DEFEAT` theo kết quả challenger.

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới xây dựng sơ đồ trạng thái trận M08-T003 | WSA-7K2 |
| 2026-09-05 | 1.1 | Hiện thực state machine, pause/resume, auto-expiry, lỗi terminal và migration tăng dần | WSA-7K2 |
| 2026-09-05 | 1.2 | Hòa giải M08-D003/D020: thêm terminal DRAW và timeout pause theo từng chế độ | WSA-7K2 |

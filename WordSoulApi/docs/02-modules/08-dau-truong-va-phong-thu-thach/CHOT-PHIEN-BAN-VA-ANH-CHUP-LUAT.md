# Chốt phiên bản và ảnh chụp luật M08

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-RULESET-SNAPSHOT-VERSIONING-1.0` |
| Task | M08-T005 |
| Đầu vào | M08-STANDARD-MATCH-RULES-1.0 (M08-T004) |
| Phạm vi | Đặc tả cơ chế đóng gói luật thi đấu thành ảnh chụp bất biến (`RulesetSnapshotJson`), quản lý phiên bản luật (SemVer `vX.Y.Z`) và đảm bảo tính công bằng trong suốt trận đấu |
| Tự kiểm | C-G05 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa cơ chế đóng băng luật chơi cho từng phiên trận đấu.

- **Ảnh Chụp Luật Bất Biến Trong Trận Đấu (`Immutable Ruleset Snapshot Invariant`)**:
  - Khi một trận đấu được khởi tạo, toàn bộ thông số luật (`TurnTimeLimitSec`, `DamageFormulaVersion`, `BossStatsJson`) được chụp lại và lưu bất biến trong trường `RulesetSnapshotJson`.
  - Mọi thay đổi cấu hình cân bằng hệ thống từ admin sau thời điểm tạo trận TUYỆT ĐỐI KHÔNG can thiệp vào các trận đấu đang diễn ra.
- **Phiên Bản Hóa Luật Rõ Ràng (`Explicit Ruleset SemVer`)**:
  - Mỗi thay đổi luật thi đấu tạo một bản ghi phiên bản mới (ví dụ: `v1.2.0`) và ghi nhật ký kiểm toán trong M11.

## 2. Mô hình Ảnh Chụp Luật Trận Đấu (Ruleset Snapshot Schema)

```mermaid
graph TD
    SystemConfig[System Combat Config v1.2.0] --> CreateMatch[Player Starts PvE Match]
    CreateMatch --> Snapshot[Serialize Current Config to RulesetSnapshotJson & Compute Digest]
    Snapshot --> SessionRecord[Save MatchSession with RulesetSnapshotJson & Digest]
    SessionRecord --> MatchRunning[Match Runs Exclusively with Snapshotted Rules]
    AdminUpdate[Admin Changes System BaseAtk to v1.3.0] -.->|Ignored by Running Match| MatchRunning
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `RSV-G01`: 100% phiên trận đấu đều lưu trữ trường `RulesetSnapshotJson` và mã băm `RulesetDigest`.
- `RSV-G02`: Cập nhật cấu hình hệ thống không làm thay đổi các trận đấu đang ở trạng thái `IN_PROGRESS`.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `RSV05-01` | Khởi tạo trận đấu mới | `RulesetSnapshotJson` được gắn vào phiên đấu với đầy đủ các tham số công thức. |
| `RSV05-02` | Admin đổi thời gian lượt đánh từ 10s về 8s khi người chơi đang trong trận | Người chơi trong trận cũ vẫn thi đấu với thời gian 10s cho đến khi hết trận. |
| `RSV05-03` | Trận đấu tạo sau thời điểm cập nhật luật | Áp dụng phiên bản luật mới 8s. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M08-RSV-F01` | Thêm trường `RulesetSnapshotJson` và `RulesetVersion` vào entity `MatchSession` | Lưu trữ trong Postgres/Couchbase | M08-T005 |

## 5. Tự kiểm M08-T005
- Đã hoàn thành đặc tả `M08-RULESET-SNAPSHOT-VERSIONING-1.0`.
- Chốt cơ chế Ruleset Snapshot bất biến, mã băm Digest và SemVer versioning.
- Ghi nhận 2 Regression Gates (`RSV-G01`–`RSV-G02`) và 3 Test Cases (`RSV05-01`–`RSV05-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới chốt phiên bản và ảnh chụp luật M08-T005 | WSA-7K2 |

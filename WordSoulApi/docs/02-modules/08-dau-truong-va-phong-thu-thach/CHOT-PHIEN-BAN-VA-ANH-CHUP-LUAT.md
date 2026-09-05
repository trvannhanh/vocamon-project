# Chốt phiên bản và ảnh chụp luật M08

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-RULESET-SNAPSHOT-VERSIONING-1.0` |
| Task | M08-T005 |
| Đầu vào | M08-STANDARD-MATCH-RULES-1.0 (M08-T004) |
| Phạm vi | Đặc tả cơ chế đóng gói luật thi đấu thành ảnh chụp bất biến (`RulesetSnapshotJson`), quản lý phiên bản luật (SemVer `vX.Y.Z`) và đảm bảo tính công bằng trong suốt trận đấu |
| Tự kiểm | C-G05 |
| Phiên bản | 1.1 — 2026-09-05 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa cơ chế đóng băng luật chơi cho từng phiên trận đấu.

- **Ảnh Chụp Luật Bất Biến Trong Trận Đấu (`Immutable Ruleset Snapshot Invariant`)**:
  - Khi một trận đấu được khởi tạo, toàn bộ thông số luật (`TurnTimeLimitSec`, `DamageFormulaVersion`, `BossStatsJson`) được chụp lại và lưu bất biến trong trường `RulesetSnapshotJson`.
  - Mọi thay đổi cấu hình cân bằng hệ thống từ admin sau thời điểm tạo trận TUYỆT ĐỐI KHÔNG can thiệp vào các trận đấu đang diễn ra.
- **Phiên Bản Hóa Luật Rõ Ràng (`Explicit Ruleset SemVer`)**:
  - Mỗi thay đổi luật thi đấu tạo một bản ghi phiên bản mới (ví dụ: `v1.2.0`) và ghi nhật ký kiểm toán trong M11.

### 1.1. Ranh giới bất biến

- Catalog `CombatRulesetVersions` là nguồn phiên bản hiện hành. Nội dung snapshot và digest của một version không được sửa; publish chỉ tạo bản inactive mới, activate là thao tác riêng.
- `BattleSession` chụp `RulesetVersion`, canonical `RulesetSnapshotJson` và SHA-256 `RulesetDigest` trong cùng transaction tạo trận. Ghim lần hai bị từ chối.
- Mọi câu hỏi, thời hạn, số vòng và phép tính sát thương đọc snapshot từ session sau khi xác minh digest. Thiếu snapshot, sai digest hoặc version không khớp JSON đều fail-closed.
- Lịch sử, replay, `BattleStarted`, `RoundResult` và `BattleEnded` trả version/digest để đối soát; không trả raw catalog metadata nội bộ.

## 2. Mô hình Ảnh Chụp Luật Trận Đấu (Ruleset Snapshot Schema)

```mermaid
graph TD
    SystemConfig[System Combat Config v1.2.0] --> CreateMatch[Player Starts PvE Match]
    CreateMatch --> Snapshot[Serialize Current Config to RulesetSnapshotJson & Compute Digest]
    Snapshot --> SessionRecord[Save MatchSession with RulesetSnapshotJson & Digest]
    SessionRecord --> MatchRunning[Match Runs Exclusively with Snapshotted Rules]
    AdminUpdate[Admin Changes System BaseAtk to v1.3.0] -.->|Ignored by Running Match| MatchRunning
```

### 2.1. Schema snapshot canonical

| Trường | Quy tắc |
|---|---|
| `schemaVersion` | Cố định `M08-RULESET-SNAPSHOT-1.0`; schema lạ bị từ chối |
| `version` | SemVer bắt buộc `vX.Y.Z`, không số 0 thừa |
| `damageFormulaVersion` | Contract công thức được calculator thực thi |
| `turnTimeLimitMs`, `roundTransitionDelayMs` | 1.000–60.000 ms và 0–10.000 ms |
| `pveRoundCount`, `pvpRoundCount`, `maxCombatTurns` | Số dương; từng mode không vượt trần tuyệt đối |
| `baseAttack`, `bossCounterAttack` | Số dương |
| `baseCriticalChance`, `criticalMultiplier` | Xác suất 0–1; hệ số 1–5 |
| `comboBonusPerPriorCorrectAnswer`, `maximumComboBonus` | Không âm và nằm trong safe bound |

JSON được serialize theo đúng thứ tự/property name chuẩn, UTF-8, không indentation. `RulesetDigest = lowercase_hex(SHA-256(canonical JSON UTF-8))`; digest chuẩn `v1.0.0` là `20d2d442fcf4cb1f58b8febae03106406246cbed062230175439f277f1df246b`.

### 2.2. Vòng đời version và thay đổi luật

1. SuperAdmin gọi publish để tạo một version inactive; server kiểm tra schema, SemVer và mọi safe bound trước khi ghi.
2. SuperAdmin activate version đã publish. Transaction `Serializable` tắt version active cũ và bật đúng một version mới; unique filtered index bảo vệ invariant một active version.
3. Trận tạo trước thời điểm activate tiếp tục dùng snapshot cũ. Trận tạo sau lấy version active mới.
4. Không rollback bằng cách sửa record. Muốn quay lại phải activate lại version đã xác minh hoặc publish patch version mới.

### 2.3. Tắt khẩn cấp

- `POST /api/admin/combat-rulesets/emergency-disable` yêu cầu SuperAdmin và lý do tối thiểu 10 ký tự; transaction đưa toàn bộ version về inactive.
- Khi không có version active, lấy snapshot cho trận mới fail-closed nên PvE setup/PvP create bị chặn. Trận đã có snapshot vẫn được tiếp tục và đối soát bình thường.
- Khôi phục bằng activate một version đã publish, đã xác minh digest. Không tự bật lại theo thời gian và không sửa snapshot của trận cũ.
- Hành động có structured operational log không chứa raw reason. Audit event bền vững M11 vẫn là release integration dependency; local implementation này không được dùng làm bằng chứng staging/live cho `C0-T002`.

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
| `M08-RSV-F01` | `BattleSession` trước đây chỉ trả `CombatRulesVersion` từ hằng số | Đã lưu version/canonical JSON/digest bất biến trong SQL Server | Đóng tại M08-T005 |
| `M08-RSV-F02` | Không có nguồn version active hoặc thao tác publish/activate | Đã thêm catalog immutable, transaction Serializable và unique active index | Đóng tại M08-T005 |
| `M08-RSV-F03` | Không có đường dừng nhận trận mới khi ruleset có sự cố | Đã thêm emergency-disable fail-closed, không làm đổi trận đang chạy | Đóng tại M08-T005 |

## 5. Tự kiểm M08-T005
- Đã hoàn thành đặc tả `M08-RULESET-SNAPSHOT-VERSIONING-1.0`.
- Chốt cơ chế Ruleset Snapshot bất biến, mã băm Digest và SemVer versioning.
- Ghi nhận 2 Regression Gates (`RSV-G01`–`RSV-G02`) và 3 Test Cases (`RSV05-01`–`RSV05-03`).

### 5.1. Hiện thực 1.1

- `CombatRulesetSnapshot` chịu trách nhiệm canonical JSON, validation, SemVer và SHA-256; `CombatCalculator` nhận snapshot thay vì dùng cấu hình toàn cục khi xử lý trận.
- `CombatRulesetVersion` và `CombatRulesetCatalogService` cung cấp publish/activate/disable; API quản trị chỉ dành cho SuperAdmin.
- Migration `20260905164018_AddCombatRulesetSnapshots` backfill mọi session cũ bằng `v1.0.0`, seed đúng một version active, thêm unique/check constraint và không rewrite lịch sử migration.
- Test xác nhận digest ổn định, snapshot chỉ ghim một lần, version 8 giây chỉ áp dụng trận mới và emergency-disable không thay đổi trận cũ.

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới chốt phiên bản và ảnh chụp luật M08-T005 | WSA-7K2 |
| 2026-09-05 | 1.1 | Hiện thực canonical snapshot/digest, catalog SemVer, activation và emergency-disable | WSA-7K2 |

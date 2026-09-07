# Thiết kế ảnh chụp đội hình

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-FORMATION-SNAPSHOT-ENGINE-1.1` |
| Task | `M08-T013` |
| Đầu vào implementation | `C0-T003`, `M08-T005`, `M08-T012` |
| Release gate | `C0-T002` |
| Phạm vi | Snapshot đầy đủ hai đội, bất biến và truy vết được tại ranh giới `IN_PROGRESS` |
| Phiên bản | 1.1 — 2026-09-07 |

---

## 1. Invariant

1. `FormationSnapshotJson`, version, SHA-256 digest và `FormationSnapshottedAtUtc` được ghim đúng một lần trên `BattleSession` trước khi chuyển sang `IN_PROGRESS`.
2. PvE ghim cả đội người chơi và đội Gym lúc tạo trận. PvP được phép tồn tại ở `MATCH_INIT` với đội challenger; snapshot đầy đủ chỉ được ghim khi opponent tham gia và đủ sáu slot.
3. Snapshot là baseline khởi tạo bất biến. `BattlePetState.CurrentHp`, `IsFainted` và thời điểm hạ gục là trạng thái runtime riêng; thay đổi level, star, tiến hóa, trạng thái hoặc phiên bản tài sản bên ngoài không sửa baseline của trận.
4. Không dùng dữ liệu ownership/catalog hiện tại làm fallback khi snapshot thiếu hoặc sai digest. Trận fail-closed bằng `SNAPSHOT_CORRUPTED`.

## 2. Nội dung và truy vết

JSON canonical sắp xếp theo `playerIndex`, rồi `slotIndex`, gồm:

- nguồn `USER_OWNED` hoặc `GYM_CATALOG`, source record ID và catalog Pet ID;
- asset version/status/hạn đủ điều kiện, level, star, rarity và type tại thời điểm chụp;
- display/image version, base HP, max HP sau effect và attack power;
- version của pet-context, stat, asset-verification, effect catalog/composition/boundary;
- thời điểm xác minh tài sản, hạn verification lease và snapshot effect đã áp dụng.

Digest là cột đồng hành, không tự nhúng vào JSON để tránh vòng lặp tự băm. Serialization dùng camelCase, enum dạng chuỗi và thứ tự unit xác định.

## 3. Persistence và lifecycle

- Các cột snapshot trên `BattleSessions` là `NOT NULL`; migration dùng chuỗi rỗng cho dữ liệu legacy nhưng check constraint chỉ cho phép chuỗi rỗng khi `Status = MATCH_INIT`. Legacy không hợp lệ phải fail-closed, không backfill bằng trạng thái hiện tại.
- Check constraint bắt buộc mọi trạng thái ngoài `MATCH_INIT` có JSON/version/digest; SQL Server trigger từ chối sửa bốn trường snapshot sau khi phiên đã rời `MATCH_INIT`.
- Domain method từ chối ghim lần hai và xác minh digest bằng so sánh constant-time.
- Khi bắt đầu/reconnect, service đối chiếu snapshot với sáu `BattlePetState`, slot, max HP và các policy version. Runtime chỉ tiếp tục khi hai nguồn khớp.

## 4. Luồng

```mermaid
flowchart LR
    Verify[M08-T012 verified assets] --> States[Create immutable baseline states]
    Gym[Gym catalog source] --> States
    States --> Canonical[Canonical six-unit JSON]
    Canonical --> Hash[SHA-256 digest]
    Hash --> Pin[Pin once on BattleSession]
    Pin --> InProgress[Transition IN_PROGRESS]
    External[Upgrade/evolve/revoke outside match] -. no mutation .-> Pin
    Pin --> VerifyRead[Verify digest and HP baseline]
    VerifyRead --> Combat[Combat runtime state]
```

## 5. Regression gates và test cases

- `GATE-M08-013-01`: persistence từ chối phiên ngoài `MATCH_INIT` nếu thiếu JSON/version/digest và trigger từ chối update snapshot đã ghim; domain cũng từ chối repin.
- `GATE-M08-013-02`: tổng `MaxHp` của combat state phải bằng tổng `maxHp` trong snapshot; sai khác hoặc digest sai trả `SNAPSHOT_CORRUPTED`.
- `TC-M08-013-01`: tiến hóa/thay đổi pet sau khi tạo context không đổi pet/level/type/effect snapshot cũ; context mới đọc revision mới.
- `TC-M08-013-02`: serialize → deserialize → serialize cho cùng JSON/digest và đủ nguồn, version, thời điểm để replay.
- `TC-M08-013-03`: sửa payload JSON làm kiểm tra digest thất bại; snapshot không đầy đủ không được khởi tạo trận.

## 6. Kết quả implementation

- `BattleFormationSnapshot` cung cấp validate, canonical serialization và SHA-256 digest.
- `BattleSession` ghim/đọc snapshot có xác minh; `BattlePetState` giữ source revision, stat và verification timestamps.
- Migration `AddBattleFormationSnapshots` thêm schema và check constraint tăng dần, không rewrite migration cũ.
- Unit/integration regression bao phủ canonical digest, pin-once, tampering, đủ hai đội, persistence gate và cô lập evolution.
- Provider/live release vẫn phụ thuộc `C0-T002`; áp dụng LocalDB phải chạy dưới tài khoản Windows sở hữu instance.

Quyết định implementation: `D-492`.

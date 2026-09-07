# Chốt hợp đồng xác minh tài sản

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-ASSET-VERIFICATION-CONTRACT-1.1` |
| Task | `M08-T012` |
| Đầu vào local | `C0-T003`, `M08-T011`, `M06` |
| Release gate | `C0-T002` cho staging/live |
| Phạm vi | Boundary chỉ đọc M08→M06 để xác minh ownership, trạng thái, version, hạn, stat và hiệu ứng trước khi tạo trận |
| Phiên bản | 1.1 — 2026-09-07 |

## 1. Invariant

- M08 không ghi `UserOwnedPet`, level, XP, star, hình thái, trạng thái tài sản hoặc effect catalog. Verifier dùng query `AsNoTracking`; chỉ luồng M06 mới được tăng `AssetVersion` khi XP/star/evolution thay đổi.
- Request nội bộ dùng `UserId`, mode và danh sách catalog `PetId` đã được M08-T011 kiểm tra cấu trúc. M06 tự resolve ownership; client không cung cấp `UserOwnedPet.Id` hoặc stat.
- Asset chỉ hợp lệ khi ownership tồn tại, catalog đang active, `AssetStatus=Available` và `CombatEligibleUntilUtc` chưa hết hạn.
- `AssetStatus` gồm `Available`, `Locked`, `TransferPending`, `Revoked`. Mọi giá trị không nhận biết đều fail-closed như revoked.
- Kết quả hợp lệ có lease 30 giây. `ValidUntilUtc` là mốc sớm hơn giữa lease và thời điểm kết thúc effect release; M08 phải tạo snapshot trước mốc này.
- Trận mới không dùng cache stale khi M06/effect policy lỗi. Snapshot của trận đã tạo được xử lý tại M08-T013 và không phụ thuộc việc xác minh lại giữa trận.

## 2. Hợp đồng runtime

```mermaid
sequenceDiagram
    participant M08 as M08 Match Engine
    participant V as IPetCombatAssetVerifier
    participant M06 as M06 Pet/Effect Data
    M08->>V: UserId + ordered catalog PetIds + mode
    V->>M06: AsNoTracking ownership/catalog query
    V->>M06: Resolve effective M08 effect release
    alt mọi asset hợp lệ
        V-->>M08: units + stats + asset/effect versions + ValidUntilUtc
        M08->>M08: create immutable battle snapshot
    else thiếu/khóa/chuyển nhượng/thu hồi/hết hạn
        V-->>M08: AllAssetsVerified=false + reason per PetId
        M08-->>M08: reject before BattleSession insert
    end
```

```csharp
VerifyPetCombatAssetsRequest {
    int UserId;
    BattleType MatchMode;
    IReadOnlyList<int> OrderedCatalogPetIds;
}

PetCombatAssetVerificationResult {
    string ContractVersion;
    bool AllAssetsVerified;
    DateTime VerifiedAtUtc;
    DateTime ValidUntilUtc;
    PetEffectCompositionDto? EffectComposition;
    IReadOnlyList<VerifiedPetCombatUnit> Units;
    IReadOnlyList<PetCombatAssetFailure> Failures;
}
```

Mỗi unit chứa `OwnershipId`, `CatalogPetId`, `AssetVersion`, status/hạn, level/star, rarity/type, ảnh có version, `BaseMaxHp` và `AttackPower`. Stat dùng `M06-PET-COMBAT-STATS-1.0`; M08 không nhận stat từ client. Effect composition ghim release version, composition contract, thời điểm resolve và danh sách effect M08 đã qua boundary policy. Danh sách effect rỗng là hợp lệ khi release hiện hành chưa khai báo contribution M08 hoặc đang emergency-disable an toàn.

## 3. Failure contract

| Reason | Ý nghĩa |
|---|---|
| `NOT_OWNED` | Không có ownership thuộc user |
| `CATALOG_INACTIVE` | Dạng pet đã ngừng dùng |
| `LOCKED` | Tài sản đang khóa |
| `TRANSFER_PENDING` | Tài sản đang chuyển nhượng |
| `REVOKED` | Ownership bị thu hồi/không nhận biết |
| `ELIGIBILITY_EXPIRED` | Hạn dùng trong combat đã qua |

M08 giữ `PET_NOT_OWNED` cho failure ownership và dùng HTTP 422 `PET_NOT_ELIGIBLE` kèm `assetFailures` cho các failure còn lại. Provider/policy unavailable không được chuyển thành đội hình hợp lệ hay stat mặc định.

## 4. Stat và version

- Base HP giữ công thức rarity/level vốn đang dùng bởi Arena và được chuyển về policy M06 dùng chung.
- AttackPower dùng rarity + level + star theo policy version; đây là dữ liệu snapshot được xác minh, không tự thay đổi damage formula của ruleset M08 trong task này.
- `AssetVersion` bắt đầu từ 1 và tăng có kiểm tra overflow khi XP, star progress hoặc evolution commit. Formation digest bao gồm version này để cùng slot nhưng khác revision không có cùng digest.
- Migration tăng dần thêm `AssetStatus`, `AssetVersion`, `CombatEligibleUntilUtc`; legacy mặc định `Available`, version 1, không đặt expiry giả.

## 5. Regression gates

- `GATE-M08-012-01`: failure bất kỳ phải ngăn tạo `BattleSession`, trả reason gắn với catalog PetId.
- `GATE-M08-012-02`: kết quả hợp lệ phải giữ thứ tự slot, có version/stat/effect policy và không làm entity M06 chuyển sang Added/Modified/Deleted.
- `GATE-M08-012-03`: lease hết hạn, effect release lỗi hoặc catalog không hợp lệ phải fail-closed; không dùng cache stale.

| Case | Kỳ vọng |
|---|---|
| Ba asset hợp lệ | Ba unit đúng thứ tự, stat dương, version và lease 30 giây |
| Locked/transfer/revoked/expired | `AllAssetsVerified=false` cùng reason cụ thể |
| Pet người khác | `NOT_OWNED`; Arena trả `PET_NOT_OWNED` |
| Effect ngoài boundary PvP | `PetEffectCompositionInvalidException`, không tạo trận |
| Verify thành công | Change tracker không có mutation M06 |
| XP/star/evolution commit | `AssetVersion` tăng đúng một lần; replay không tăng lại |

## 6. Lịch sử

| Phiên bản | Quyết định | Thay đổi |
|---|---|---|
| 1.0 | `D-426` | Baseline read-only, stat/effect payload và cache fallback 5 phút. |
| 1.1 | `D-491` | Hiện thực verifier nội bộ, asset status/version/expiry, verification lease 30 giây, stat policy và fail-closed thay cache stale. |

# Đặc tả điều kiện đội hình

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-FORMATION-VALIDATION-RULES-1.1` |
| Task | `M08-T011` |
| Đầu vào local | `C0-T003`, `M08-T002`, `M06` |
| Release gate | `C0-T002` cho staging/live |
| Phạm vi | Cấu trúc slot, quyền sở hữu tối thiểu, catalog eligibility và digest đội hình trước khi tạo trận PvE/PvP |
| Phiên bản | 1.1 — 2026-09-07 |

## 1. Invariant đã hiện thực

- Chế độ chuẩn PvE và PvP hiện tại yêu cầu đúng ba pet theo thứ tự: slot 0 `MAIN`, slot 1 `SUPPORT`, slot 2 `SUPPORT`.
- PvE đặc biệt 1–3 pet chưa được bật. Muốn hỗ trợ phải có ruleset/version công bố kích thước slot; không được ngầm nới validation chuẩn.
- Request nhận catalog `PetId` số nguyên dương. Server tự resolve sang `UserOwnedPet.Id`; client không thể tự khai ownership ID.
- Một catalog pet không được xuất hiện ở hai slot. Pet thiếu ownership trả `PET_NOT_OWNED`; catalog pet bị ngừng hoạt động trả `PET_NOT_ELIGIBLE`.
- `UserOwnedPet.IsActive` chỉ biểu thị companion đang được chọn ở M06, không phải điều kiện eligibility chiến đấu.
- Kiểm tra locked/transfer/expiry và snapshot thuộc tính chiến đấu đầy đủ được tiếp tục tại `M08-T012`; M08-T011 không suy đoán các trạng thái chưa tồn tại trong mô hình M06.

## 2. Luồng xác thực

```mermaid
flowchart TD
    A[Danh sách catalog PetId có thứ tự] --> B{Đúng 3 slot?}
    B -- Không --> X[422 FORMATION_SLOT_COUNT_INVALID]
    B -- Có --> C{ID dương và không trùng?}
    C -- Trùng --> Y[422 DUPLICATE_PET_IN_FORMATION]
    C -- ID sai --> Z[422 PET_NOT_ELIGIBLE]
    C -- Hợp lệ --> D[Resolve UserOwnedPet theo user]
    D --> E{Sở hữu đủ?}
    E -- Không --> F[422 PET_NOT_OWNED + invalidCatalogPetIds]
    E -- Có --> G{Catalog đang active?}
    G -- Không --> H[422 PET_NOT_ELIGIBLE]
    G -- Có --> I[Tạo snapshot slot và FormationDigest]
```

Controller để `BattleFormationException` đi qua middleware Problem Details chung. Metadata gồm `mode`, `requiredPetCount` và danh sách catalog ID gây lỗi; client rẽ nhánh theo `code`, không parse message.

## 3. Digest và persistence

`FormationDigest` là SHA-256 chữ thường dài 64 ký tự của chuỗi canonical gồm:

```text
slotIndex:role:ownershipId:catalogPetId:level:starLevel
+ match mode
+ formation policy version
```

Thứ tự slot được giữ nguyên vì đổi Main và Support làm thay đổi ý nghĩa đội hình. Đây là thay đổi có chủ đích so với mô tả v1.0 từng yêu cầu sort ID.

`BattleSession` lưu `ChallengerFormationDigest`, `OpponentFormationDigest` và `FormationPolicyVersion`. PvE chỉ có digest đội người chơi ở task này; snapshot/digest hoàn chỉnh của bot tiếp tục tại `M08-T013`. Migration tăng dần để ba cột nullable, không bịa digest cho trận legacy.

API bắt đầu trận trả formation digest/version để client và telemetry đối chiếu. Tạo phòng PvP trả ngay digest của chủ phòng. PvP runtime vẫn fail-closed theo feature flag Giai đoạn D.

## 4. Regression gates và test case

- `GATE-M08-011-01`: catalog pet không thuộc người chơi phải bị từ chối bằng HTTP 422 `PET_NOT_OWNED` trước khi tạo trận.
- `GATE-M08-011-02`: số slot sai, ID sai hoặc pet trùng phải có mã lỗi ổn định; không tạo session/snapshot.
- `GATE-M08-011-03`: digest cùng input phải tái lập; đổi slot, mode, ownership, level hoặc star level phải đổi digest.

| Case | Kỳ vọng |
|---|---|
| Hai slot cùng catalog PetId | `DUPLICATE_PET_IN_FORMATION` |
| Chỉ gửi 2 hoặc gửi 4 pet | `FORMATION_SLOT_COUNT_INVALID` |
| Gửi pet người khác | `PET_NOT_OWNED` và ID thiếu |
| Catalog inactive | `PET_NOT_ELIGIBLE` |
| Ba pet hợp lệ | snapshot theo MAIN/SUPPORT/SUPPORT, digest 64 ký tự và policy version 1.1 |
| Hoán đổi slot 0 và 1 | digest khác |

## 5. Đối chiếu triển khai

- Domain policy: `BattleFormationPolicy` sở hữu slot invariant và canonical digest.
- Application/API: `BattleFormationException`, bốn error code 422 và Problem Details metadata.
- Infrastructure: một resolver dùng chung cho PvE create, PvP create/join; chọn ownership legacy trùng theo `UserOwnedPet.Id` nhỏ nhất để xác định.
- Learner web: selector hiển thị vai trò `MAIN`, `SUPPORT 1`, `SUPPORT 2`; payload vẫn là catalog PetId.
- Không gọi provider ngoài, không cấp thưởng và không sửa tài sản M06 trong task này.

## 6. Lịch sử

| Phiên bản | Quyết định | Thay đổi |
|---|---|---|
| 1.0 | `D-425` | Baseline contract 1 Main và tối đa 2 Support, ownership và digest. |
| 1.1 | `D-490` | Hiện thực đúng 3 slot cho mode chuẩn, catalog ID inbound/server-owned resolution, digest giữ thứ tự slot, mã lỗi 422, persistence nullable và phân ranh M08-T012/T013. |

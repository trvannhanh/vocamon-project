# Thiết kế điều kiện tiến hóa thú cưng M06

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M06-PET-EVOLUTION-ELIGIBILITY-1.0` |
| Task | M06-T022 |
| Baseline | `M06-PET-CATALOG-INTEGRITY-1.0`, `M06-PET-LEVEL-1.0` |
| Phiên bản | 1.0 — 2026-08-30 |

## Quyết định sản phẩm

Tiến hóa là yêu cầu riêng do chủ sở hữu khởi tạo; nhận XP không tự tiến hóa. Trước khi chốt, learner gọi preview thuần đọc để biết dạng đích, cấp yêu cầu, vật phẩm/chi phí, số dư, tác động bảo toàn và toàn bộ blocker. M06-T022 không đổi dạng và không trừ tài sản; mutation đúng một lần thuộc M06-T023.

## API preview

`GET /api/pets/owned/{userOwnedPetId}/evolution-preview`

Ownership được tra theo đồng thời `userId + userOwnedPetId`; không thuộc người gọi được trả như không tìm thấy. Response gồm current/target pet, current/required level, XP dư và lifetime XP sau tiến hóa, cost, `CanEvolve`, blocker codes, policy version, UTC và SHA-256 preview digest.

Preview digest bind user, ownership, current/target pet, level, XP, lifetime XP, required level, item/cost và policy version. M06-T023 phải đánh giá lại trạng thái khi commit; digest không phải quyền tiến hóa hoặc reservation tài sản.

## Ma trận điều kiện

| Điều kiện | Blocker khi không đạt |
|---|---|
| Ownership thuộc người gọi | 404, không tiết lộ ownership khác |
| Dạng hiện tại active | `CURRENT_PET_INACTIVE` |
| Có `NextEvolutionId` | `NO_EVOLUTION_TARGET` |
| Target tồn tại và active | `EVOLUTION_TARGET_NOT_FOUND`, `EVOLUTION_TARGET_INACTIVE` |
| Target không tự tham chiếu | `EVOLUTION_TARGET_SELF_REFERENCE` |
| Current/target cùng family root | `EVOLUTION_FAMILY_MISMATCH` |
| `RequiredLevel` được cấu hình và ownership đạt cấp | `EVOLUTION_REQUIRED_LEVEL_NOT_CONFIGURED`, `EVOLUTION_LEVEL_TOO_LOW` |
| Người dùng chưa sở hữu target | `EVOLUTION_TARGET_ALREADY_OWNED` |
| Có đúng một item catalog loại `Evolution` | `EVOLUTION_ITEM_NOT_CONFIGURED`, `EVOLUTION_ITEM_CONFIG_AMBIGUOUS` |
| Số dư vật phẩm đủ | `INSUFFICIENT_EVOLUTION_MATERIAL` |

Mọi blocker được trả cùng nhau khi có thể để learner thấy đầy đủ nguyên nhân. Catalog vẫn phải qua guard M06-T009; preview kiểm tra lại các invariant quan trọng để fail-closed khi dữ liệu runtime lệch.

## Chi phí phiên bản 1.0

Policy yêu cầu đúng một item catalog loại `Evolution`, dùng như đơn vị vật phẩm tiến hóa chuyên biệt. Có nhiều item cùng loại bị xem là cấu hình mơ hồ cho đến khi catalog có mã/recipe versioned rõ hơn.

| Độ hiếm dạng đích | Số lượng vật phẩm |
|---|---:|
| Common | 1 |
| Uncommon | 2 |
| Rare | 3 |
| Epic | 5 |
| Legendary | 8 |

Chi phí theo độ hiếm dạng đích để không tận dụng dạng nguồn rẻ hơn. Preview luôn trả `WillDebitOnCommit=false`; không có code path cập nhật `UserItem`, `UserOwnedPet` hoặc gọi `SaveChanges`.

## Tác động xem trước và ranh giới

- Level, XP dư và lifetime XP được giữ nguyên; không tiêu XP người dùng, AP hoặc lượt gợi ý.
- Target đã sở hữu bị chặn vì ownership unique `(UserId, PetId)`.
- Preview không reserve target/vật phẩm và có thể stale; M06-T023 phải kiểm tra lại trong transaction với idempotency/concurrency.
- Lịch sử dạng cũ/mới, trừ vật phẩm, đổi `PetId`, compensation và kết quả bất biến thuộc M06-T023.
- Ảnh chụp phiên học/trận đang chạy thuộc M06-T024.

## Kiểm thử nghiệm thu

- Sai owner dừng trước inventory và không mutation.
- Happy path trả target/cost/digest và bảo toàn level/XP.
- Thiếu cấp, thiếu vật phẩm và nhiều blocker được trả đầy đủ.
- Target thiếu/inactive/khác family/đã sở hữu đều fail-closed.
- Không hoặc nhiều item Evolution đều không tự chọn fallback.

# Chuẩn hóa điều kiện nhận thú cưng M06

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M06-PET-ACQUISITION-ELIGIBILITY-1.0` |
| Task | M06-T018 |
| Baseline | `M02-SET-REWARD-LINK-1.0`, `M02-REWARD-CONFIG-EFFECTIVITY-1.0`, `M02-REWARD-CONFIG-VALIDATION-1.0`, `M06-ASSET-CATALOG-LIFECYCLE-1.0`, `M06-VERSIONED-REWARD-CALCULATION-1.0` |
| Phạm vi runtime | Chọn pet khi tạo learning session; mutation danh sách reward pet của admin |
| Phiên bản | 1.0 — 2026-08-30 |

## Invariant

- Mỗi cấu hình reward-pet của một vocabulary set có `ConfigVersion > 0`; mọi entry đang dùng phải cùng phiên bản.
- Mỗi pet xuất hiện đúng một lần; trọng số phải hữu hạn, lớn hơn 0 và không vượt 1.
- Vocabulary set và toàn bộ pet trong cấu hình phải còn `IsActive=true`. Nếu một pet ngừng dùng, toàn bộ lần chọn fail-closed; hệ thống không tự bỏ pet đó rồi phân phối lại xác suất.
- Không còn fallback “chọn pet đầu tiên” khi tổng trọng số sai. Cấu hình không hợp lệ trả `422 PET_REWARD_CONFIG_INVALID` và không tạo session.
- Mutation admin tăng phiên bản của toàn bộ cấu hình. Thêm/xóa pet luôn cần xác nhận high-impact; cập nhật trọng số thay đổi trên 50% cũng cần xác nhận.
- Milestone boost là policy có phiên bản `M06-PET-ACQUISITION-ELIGIBILITY-1.0`; pet có trọng số cấu hình ≤0,1 nhận multiplier theo các mốc 5/10/20/50 như baseline hiện hành.

## Snapshot và kiểm toán kết quả

Khi bắt đầu learning session, M06 tính trọng số hiệu lực theo milestone, sắp entry theo `PetId`, rồi chọn bằng random source mật mã. Session lưu:

- `PetRewardPolicyVersion` và `PetRewardConfigVersion`;
- `PetRewardConfigSnapshotJson` chỉ gồm pet ID, rarity, configured/effective weight;
- SHA-256 `PetRewardConfigDigest`;
- `PetRewardRoll`, `PetRewardTotalWeight` và `PetRewardSelectedAtUtc`;
- `VocabularySetId` và `PetId` hiện có làm nguồn và kết quả.

Snapshot được ghi cùng transaction tạo session nên thay đổi cấu hình sau đó không đổi pet/odds đã chốt. Snapshot không chứa user data, secret hoặc provider payload.

## Hành vi lỗi

| Issue | Kết quả |
|---|---|
| Phiên bản trộn/không dương | `CONFIG_VERSION_INCONSISTENT` |
| Set ngừng dùng/không tải được | `VOCABULARY_SET_INACTIVE` |
| Pet thiếu hoặc ngừng dùng | `PET_MISSING` / `PET_INACTIVE` |
| Trọng số 0, âm, NaN, vô cực hoặc >1 | `WEIGHT_OUT_OF_RANGE` |
| Mutation tác động lớn chưa xác nhận | `HIGH_IMPACT_CONFIRMATION_REQUIRED` |

Các issue được che sau mã công khai ổn định `PET_REWARD_CONFIG_INVALID`; log không ghi roll kèm danh tính người học.

## Ranh giới task sau

Task này chỉ chốt eligibility và selection snapshot. M06-T019 sở hữu uniqueness/concurrency khi cấp quyền sở hữu; M06-T020 sở hữu xử lý pet trùng. Việc tạo session chưa đồng nghĩa đã cấp pet.

## Kiểm thử nghiệm thu

- Unit: empty config; trọng số sai; pet ngừng dùng; phiên bản trộn; selection hợp lệ có digest/snapshot/roll/time.
- Session: metadata lựa chọn được copy đầy đủ vào entity trước `SaveChanges`.
- Persistence: EF model/migration có config version, thời điểm cập nhật và toàn bộ trường snapshot.
- Regression: toàn bộ API unit/integration test không có fallback cấp pet từ cấu hình sai.

# Thiết kế quyền sở hữu thú cưng duy nhất M06

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M06-PET-OWNERSHIP-1.0` |
| Task | M06-T019 |
| Baseline | `M06-REWARD-IDEMPOTENCY-1.1`, `M06-PET-ACQUISITION-ELIGIBILITY-1.0` |
| Phạm vi runtime | Cấp pet từ learning session và gán trực tiếp có nguồn |
| Phiên bản | 1.0 — 2026-08-30 |

## Invariant

- Một user chỉ có tối đa một ownership cho cùng `PetId`; unique index `(UserId, PetId)` là hàng rào concurrency cuối.
- Mỗi mutation có `SourceModule + ReferenceEventId`; unique index trên cặp này bảo vệ operation.
- Fingerprint SHA-256 bind user, pet và catch rate. Replay cùng khóa/cùng fingerprint trả outcome đã lưu; cùng khóa/khác fingerprint trả `409 PET_ACQUISITION_IDEMPOTENCY_CONFLICT`.
- Outcome `GRANTED`, `NOT_GRANTED` hoặc `ALREADY_OWNED` được ghi atomically cùng ownership khi có.
- Ownership mới lưu thời điểm, nguồn, reference, operation ID, level/XP ban đầu và trạng thái active ban đầu. Pet đầu tiên được active; pet sau không tự thay pet đang dùng.
- `ALREADY_OWNED` không tự cộng XP hoặc cập nhật quest. Chính sách pet trùng thuộc M06-T020.
- Catch rate phải hữu hạn trong [0,1] và dùng random source mật mã.

## Runtime learning session

Learning session dùng khóa `M03 + learning-session:{sessionId}`. Retry hoàn tất cùng session nhận đúng outcome cũ và không tạo ownership thứ hai.

## Dữ liệu và migration

`PetAcquisitionOperations` lưu request fingerprint, outcome, initial state và UTC. `UserOwnedPets` giữ projection nguồn cấp. Migration không tự hợp nhất dữ liệu legacy trùng: nếu phát hiện cùng `UserId/PetId` nhiều dòng, nó dừng với lỗi yêu cầu đối soát trước khi tạo unique index.

## Ranh giới task sau

M06-T020 quyết định nâng sao/giữ cá thể/chuyển vật phẩm khi outcome là `ALREADY_OWNED`. M06-T025 quản lý tối đa ba pet active; task này chỉ giữ hành vi tương thích “pet đầu tiên active”.

## Kiểm thử

- Replay cùng fingerprint không insert ownership.
- Cùng operation ID khác payload bị conflict.
- Catch rate 0/1 cho outcome deterministic; invalid range bị chặn.
- Model có hai unique index và migration fail-closed với duplicate legacy.

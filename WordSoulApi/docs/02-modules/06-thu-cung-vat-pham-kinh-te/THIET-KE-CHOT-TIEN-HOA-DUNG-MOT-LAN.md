# Thiết kế chốt tiến hóa đúng một lần M06

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M06-PET-EVOLUTION-COMMIT-1.0` |
| Task | M06-T023 |
| Baseline | `M06-PET-EVOLUTION-ELIGIBILITY-1.0`, `M06-PET-LEVEL-1.0`, `M06-ITEM-OWNERSHIP-1.0` |
| Phiên bản | 1.0 — 2026-08-30 |

## Quyết định sản phẩm

Chốt tiến hóa là một mutation owner-only, có idempotency key do client tạo và chỉ thành công khi preview gửi kèm vẫn khớp trạng thái hiện tại. Một lần thành công đổi dạng trên chính ownership cũ, trừ đúng một lần vật phẩm Evolution và ghi lịch sử before/after bất biến. Level, XP dư và lifetime XP được giữ nguyên; không tiêu XP người dùng, AP hoặc lượt gợi ý.

## API chốt

`POST /api/pets/owned/{userOwnedPetId}/evolve`

```json
{
  "evolutionOperationId": "4d633de4-13f8-43e6-86d5-f0eeaa424965",
  "previewDigest": "64-character-lower-or-upper-case-sha256-hex"
}
```

`evolutionOperationId` phải là GUID khác rỗng và ổn định qua retry. `previewDigest` lấy từ endpoint preview. Server chuẩn hóa digest về chữ thường, kiểm tra lại toàn bộ eligibility trong transaction và không xem digest là authorization hoặc reservation.

Kết quả trả operation ID, ownership ID, dạng nguồn/đích, item và lượng đã trừ, số dư before/after, level/XP/lifetime XP được bảo toàn, policy version và thời điểm hoàn tất. Replay chính xác trả lại chính snapshot kết quả đã lưu.

## Idempotency và lỗi

- Fingerprint bind `userId`, ownership ID, operation ID, preview digest và policy version.
- Cùng operation ID/cùng fingerprint trả lịch sử cũ, không trừ thêm item và không đổi pet lần hai.
- Cùng operation ID/khác fingerprint trả `409 PET_EVOLUTION_IDEMPOTENCY_CONFLICT`.
- Preview stale, blocker mới hoặc số dư không còn đủ trả `409 PET_EVOLUTION_NOT_ELIGIBLE`; client phải lấy preview mới.
- Ownership không thuộc người gọi trả 404 theo quy tắc không tiết lộ ownership của người khác.

## Transaction và chống trạng thái nửa chừng

Commit chạy trong transaction `Serializable`. Trong transaction, server đọc operation cũ trước, tính lại preview, đọc lại ownership và inventory, rồi thực hiện đúng một `SaveChanges` cho ba thay đổi:

1. Giảm `UserItem.Quantity`.
2. Đổi `UserOwnedPet.PetId` sang target.
3. Thêm `PetEvolutionOperation` append-only.

Operation ID là primary key; ownership có unique `(UserId, PetId)` và rowversion; inventory có unique `(UserId, ItemId)` cùng rowversion. Các ràng buộc này ngăn hai commit đồng thời tạo target trùng, ghi đè số dư hoặc dùng cùng operation hai lần. Bất kỳ lỗi validation, concurrency, lưu hoặc commit nào đều rollback; tracker bị clear để dữ liệu đã mutate trong bộ nhớ không bị lưu ở thao tác sau.

Migration `20260830123319_AddAtomicPetEvolution` tạo bảng lịch sử, rowversion inventory và unique inventory key. Migration fail-fast nếu dữ liệu legacy đang có nhiều dòng cùng `(UserId, ItemId)`; không tự gộp hoặc xóa dữ liệu.

## Lịch sử và ranh giới

`PetEvolutionOperation` giữ `FromPetId` và `ToPetId`, item/chi phí/số dư before-after, snapshot level/XP/lifetime XP, preview digest, fingerprint, policy và UTC. Vì ownership cũ được giữ lại và chỉ thay `PetId`, các liên kết tới ownership không bị nhân bản; dạng trước vẫn truy vết được từ operation.

- Task này chưa đổi snapshot của phiên học hoặc trận đang chạy; quy tắc ngữ cảnh cũ/mới thuộc M06-T024.
- Không xóa hoặc sửa lịch sử tiến hóa đã hoàn tất.
- Không có compensation bằng mutation ngược ngoài transaction: thất bại trước commit chỉ rollback toàn bộ.
- Thay chi phí hoặc eligibility cần policy version mới; replay lịch sử vẫn trả snapshot của policy cũ.

## Kiểm thử nghiệm thu

- Happy path đổi đúng dạng, trừ đúng chi phí, bảo toàn level/XP và ghi một operation đầy đủ.
- Retry chính xác không gọi update/SaveChanges lần hai; tái sử dụng operation ID với payload khác bị conflict.
- Preview stale không trừ item, không đổi ownership và không ghi lịch sử.
- Lỗi SaveChanges rollback, clear tracker và không commit trạng thái nửa chừng.
- 550 unit test, 50 integration test, build, EF model-drift và migration script đạt.
- Việc áp migration local chưa thực hiện được vì MSSQLLocalDB runtime không tạo được automatic instance; đây là giới hạn môi trường, không phải model drift.

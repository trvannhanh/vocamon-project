# Kiểm tra quan hệ tiến hóa và trùng danh mục M06

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M06-PET-CATALOG-INTEGRITY-1.0` |
| Task | M06-T009 |
| Baseline | `M06-PET-CATALOG-MODEL-1.0`, `M06-ASSET-CATALOG-LIFECYCLE-1.0` |
| Policy runtime | `m06-pet-catalog-integrity-v1` |
| Phạm vi | Tạo/cập nhật một pet và tạo/cập nhật bulk qua `PetService` |
| Phiên bản | 1.0 — 2026-08-28 |

## Invariant

Một mutation chỉ được lưu khi toàn bộ ảnh chụp danh mục đề xuất hợp lệ. Kiểm tra diễn ra trước khi entity đang theo dõi bị thay đổi và trước `SaveChanges`; bulk là fail-closed, không âm thầm bỏ qua bản ghi lỗi.

- Tên sau khi trim, gộp khoảng trắng và chuyển về chữ hoa phải duy nhất trong cả danh mục active lẫn inactive.
- `BaseFormId` và `NextEvolutionId` không được tự tham chiếu, phải tồn tại và pet active không được trỏ đến dạng inactive.
- `BaseFormId` phải trỏ trực tiếp về dạng gốc; quan hệ `NextEvolutionId` phải ở cùng family.
- Đồ thị `NextEvolutionId` không được có chu trình.
- `RequiredLevel`, nếu có, phải lớn hơn 0. Không bắt buộc có level cho tiến hóa bằng vật phẩm.
- Loại chính và loại phụ không được trùng nhau.
- Request bulk có ID lặp hoặc ID thiếu bị từ chối toàn bộ.

## Hợp đồng lỗi

Mọi vi phạm trả HTTP `409` với application code `PET_CATALOG_CONFLICT`. `detail` chỉ chứa tập issue code ổn định, không chứa entity/raw payload. Các issue chính:

| Nhóm | Issue code |
|---|---|
| Trùng | `DUPLICATE_CATALOG_ID`, `DUPLICATE_CATALOG_NAME`, `DUPLICATE_UPDATE_ID`, `DUPLICATE_PET_TYPE` |
| Dạng gốc | `SELF_BASE_FORM`, `MISSING_BASE_FORM`, `BASE_FORM_NOT_ROOT`, `INACTIVE_BASE_FORM` |
| Tiến hóa | `SELF_EVOLUTION`, `MISSING_EVOLUTION_TARGET`, `INACTIVE_EVOLUTION_TARGET`, `EVOLUTION_FAMILY_MISMATCH`, `EVOLUTION_CYCLE` |
| Mutation | `INVALID_REQUIRED_LEVEL`, `MISSING_CATALOG_ENTRY`, `CATALOG_CHANGED_DURING_UPDATE` |

## Tác động thay đổi

Admin response trả `catalogPolicyVersion` và `catalogImpacts`. Consumer dùng impact để quyết định làm mới dữ liệu hoặc yêu cầu xem xét cấu hình liên quan; impact không tự sửa kho của người dùng.

| Impact code | Ý nghĩa | Consumer cần xem xét |
|---|---|---|
| `CATALOG_ENTRY_ADDED` | Có loài/dạng mới | Admin catalog, cấu hình nhận thưởng |
| `EVOLUTION_GRAPH_CHANGED` | Family, đích hoặc level đổi | Tiến hóa M06-T022, owned-pet preview |
| `CATALOG_AVAILABILITY_CHANGED` | Khả năng cấp mới đổi | Onboarding, reward selection, learner catalog |
| `CATALOG_PRESENTATION_CHANGED` | Tên/mô tả/ảnh đổi | Learner/admin cache và lịch sử hiển thị |
| `CATALOG_BALANCE_CHANGED` | Độ hiếm hoặc loại đổi | Reward weight, effect/battle snapshot |
| `CATALOG_ENTRY_REMOVED` | Chỉ dùng để phát hiện trong policy | Mutation xóa cứng vẫn phải bị thay bằng lifecycle ở task chuyên trách |

`CreatedAt` là dữ liệu server-owned và không còn bị ghi đè bởi DTO cập nhật. Thay đổi ảnh và cấm xóa cứng được hoàn thiện trong M06-T010/lifecycle tiếp theo; contract này không coi upload thành công là catalog commit.

## Kiểm thử nghiệm thu

- Unit policy: family tuyến tính hợp lệ; tên trùng sau normalize; thiếu/inactive/sai family; chu trình; impact graph/availability.
- Service: xung đột không mutation/không save; cập nhật hợp lệ giữ `CreatedAt`; bulk thiếu ID bị báo; create trùng không ghi repository.
- API mapping: `PET_CATALOG_CONFLICT` luôn ánh xạ HTTP 409.

## Giới hạn đã giữ

- Đây là guard cho mutation runtime hiện có; không triển khai điều kiện sở hữu/chi phí tiến hóa của M06-T022.
- Không đổi hành vi xử lý pet trùng trong kho người dùng của M06-T020.
- Không sửa vòng đời ảnh hoặc xóa cứng ngoài việc ghi nhận rõ dependency M06-T010.

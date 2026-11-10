# Thiết kế vòng đời hình ảnh tài sản M06

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M06-PET-IMAGE-LIFECYCLE-1.0` |
| Task | M06-T010 |
| Baseline | `M06-PET-CATALOG-MODEL-1.0`, `M06-ASSET-CATALOG-LIFECYCLE-1.0`, `M12-ASSET-CATALOG-1.1`, `M12-SECURE-ASSET-UPLOAD-1.0`, `M12-ASSET-REPLACEMENT-ORPHAN-CLEANUP-1.0` |
| Phạm vi runtime | Ảnh danh mục pet qua API quản trị và Cloudinary adapter hiện có |
| Phiên bản | 1.0 — 2026-08-30 |

## Invariant

- Upload được validate trước provider: tối đa 2 MB; chỉ PNG, JPEG hoặc WebP; tên tệp, extension, MIME và magic bytes phải khớp.
- Ảnh do admin tải lên phải có license, attribution và xác nhận `imageRightsCleared=true`. Thiếu bất kỳ trường nào thì fail-closed trước provider.
- Catalog validation chạy trước upload. Entity pet chỉ đổi current image sau khi provider đã trả một kết quả hoàn chỉnh.
- Lỗi upload không thay URL/version hiện tại và không gọi `SaveChanges`.
- Lỗi database sau upload kích hoạt compensation xóa đúng object mới; không xóa object cũ.
- Thay ảnh tạo version `ACTIVE` mới và chuyển version cũ thành `SUPERSEDED`; version cũ không bị xóa vật lý trong request.
- Mỗi pet có tối đa một version `ACTIVE`, được bảo vệ bằng filtered unique index; `(PetId, Version)` cũng duy nhất.
- Pet không có ảnh dùng `/assets/pet-default.svg`, là asset hệ thống có version, nguồn, license và attribution ổn định.
- Client resolve đường dẫn placeholder tương đối theo API origin; API phục vụ asset này qua static-file middleware.
- Learner-facing DTO/session/profile không phát URL có `ImageRightsCleared=false`; chúng dùng placeholder cho đến khi admin thay bằng asset đã xác minh. Admin vẫn thấy metadata legacy để xử lý.

## Dữ liệu

`Pets` giữ projection current để đọc nhanh: URL, public ID, version, source, license, attribution, rights flag và thời điểm đổi. `PetImageAssets` là lịch sử version, gồm checksum SHA-256, MIME, dung lượng, trạng thái và thời điểm supersede.

Migration `AddPetImageLifecycle` không ghi đè URL cũ:

- URL rỗng được chuyển sang placeholder và gắn `SYSTEM_DEFAULT`/`WORDSOUL_INTERNAL`/rights-cleared.
- URL legacy được giữ nguyên, gắn `LEGACY_UNKNOWN`/`UNKNOWN`/rights chưa xác minh để không tuyên bố quyền giả.
- Mỗi pet hiện hữu nhận version lịch sử `ACTIVE` số 1.

## Trạng thái và lỗi

| Trường hợp | Kết quả |
|---|---|
| File sai loại/dung lượng/nội dung | HTTP 422 `PET_IMAGE_INVALID`; current image giữ nguyên |
| Thiếu nguồn quyền | HTTP 422 `PET_IMAGE_RIGHTS_REQUIRED`; không gọi provider |
| Provider lỗi | HTTP 502 `PET_IMAGE_UPLOAD_FAILED`; current image giữ nguyên |
| DB commit lỗi sau upload | Request lỗi; object mới được compensation; current image bền vững không đổi |
| Không cung cấp ảnh khi tạo | Dùng placeholder version 1 |
| Thay ảnh thành công | Version mới `ACTIVE`; bản trước `SUPERSEDED` |

## Ranh giới M12 còn mở

Đây là compatibility slice an toàn trên Cloudinary adapter hiện tại, không tuyên bố hoàn tất pipeline M12. Presigned upload, staging antivirus, CDN/cold-storage retention, distributed orphan worker và runtime rights verification vẫn thuộc M12-T022–M12-T025/M12-T044. Compensation thất bại được cảnh báo và để worker orphan tương lai đối soát; không được xóa ảnh đang tham chiếu để “dọn sạch” đồng bộ.

## Kiểm thử nghiệm thu

- Policy test: PNG hợp lệ; MIME giả; file quá 2 MB.
- Service test: provider lỗi không đổi ảnh/không save; DB lỗi xóa đúng upload mới; pet không ảnh dùng placeholder có lịch sử version 1.
- Catalog regression tiếp tục chứng minh mutation relation fail-closed.
- EF migration/script phải tạo projection, history, unique version và một-current-image constraint.

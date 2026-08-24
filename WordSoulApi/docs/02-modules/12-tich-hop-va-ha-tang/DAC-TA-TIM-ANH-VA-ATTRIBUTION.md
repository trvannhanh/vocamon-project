# Đặc tả tìm ảnh và attribution M12

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M12-IMAGE-SEARCH-ATTRIBUTION-1.0` |
| Task | M12-T015 |
| Đầu vào | M12-ASSET-CATALOG-1.0 (M12-T021), M12-ASSET-RIGHTS-LEDGER-1.0 (M12-T044-A) |
| Phạm vi | Đặc tả giao thức tìm kiếm hình ảnh minh họa từ các kho ảnh miễn phí bản quyền (Unsplash/Pexels API), bắt buộc lưu trữ thông tin tác giả, giấy phép (License) và liên kết nguồn gốc |
| Tự kiểm | C-G03, REL-04 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa việc tìm kiếm và quản lý bản quyền hình ảnh minh họa trong hệ thống học liệu.

- **Bắt Buộc Minh Bạch Bản Quyền (`Mandatory Attribution Invariant`)**:
  - Mọi hình ảnh lấy từ bên ngoài BẮT BUỘC lưu kèm metadata: `AuthorName`, `AuthorProfileUrl`, `SourcePlatform`, `LicenseType` (ví dụ: Unsplash License, CC0), `OriginalDownloadUrl`.
  - Nghiêm cấm sử dụng ảnh không rõ nguồn gốc hoặc thiếu thông tin bản quyền.
- **Tải Về Và Lưu Trữ Cục Bộ (`Asset Ingestion & Local Mirroring`)**:
  - Hình ảnh được chọn phải được tải về, tối ưu định dạng WebP, lưu vào S3/MinIO và cấp `AssetId` nội bộ; không hotlink trực tiếp từ server bên ngoài trong môi trường học.

## 2. Luồng Tìm Kiếm & Nhập Ảnh Bản Quyền (Image Attribution Pipeline)

```mermaid
graph TD
    Query[Keyword Search Query] --> Provider[Unsplash/Pexels API]
    Provider --> Filter[Filter SafeSearch & License = Free Commercial]
    Filter --> Candidates[Display 5 Candidate Thumbnails with Attribution]
    Candidates --> Select[Creator Selects Image]
    Select --> Ingest[Download -> Convert WebP -> Save S3 -> Record Rights Ledger]
    Ingest --> Ledger[M12 AssetRightsLedger: RightsCleared = true]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `IA-G01`: 100% hình ảnh nhập vào hệ thống đều có bản ghi tương ứng trong `AssetRightsLedger`.
- `IA-G02`: Hình ảnh không có thông tin `AuthorName` hoặc `LicenseType` bị chặn không cho liên kết với mục từ.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `IA15-01` | Tìm kiếm ảnh cho từ khóa "mountain" | Trả về danh sách ảnh kèm đầy đủ tên tác giả, link profile và loại license. |
| `IA15-02` | Người dùng chọn 1 ảnh để gán cho mục từ | Ảnh được mirror về CDN nội bộ, gán `AssetId` và ghi sổ bản quyền. |
| `IA15-03` | Nguồn ảnh bị xóa hoặc tác giả thu hồi giấy phép | Hệ thống nhận tín hiệu webhook và tự động un-publish ảnh theo SLA <= 60s. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M12-IA-F01` | Cần cấu hình Access Key cho `UnsplashApiClient` | Quản lý qua Vault/Secret Manager | M12-T040 |

## 5. Tự kiểm M12-T015
- Đã hoàn thành đặc tả `M12-IMAGE-SEARCH-ATTRIBUTION-1.0`.
- Chốt quy trình bắt buộc attribution, chuyển đổi WebP và ghi sổ bản quyền.
- Ghi nhận 2 Regression Gates (`IA-G01`–`IA-G02`) và 3 Test Cases (`IA15-01`–`IA15-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới đặc tả tìm ảnh và attribution M12-T015 | WSA-7K2 |

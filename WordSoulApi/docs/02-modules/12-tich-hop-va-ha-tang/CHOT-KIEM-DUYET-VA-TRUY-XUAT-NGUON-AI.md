# Chốt kiểm duyệt và truy xuất nguồn AI M12

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M12-AI-PROVENANCE-MODERATION-1.0` |
| Task | M12-T013 |
| Đầu vào | M12-AI-QUALITY-GUARD-1.0 (M12-T012), M11-AUDIT-EVENT-1.0 (M11-T031) |
| Phạm vi | Đặc tả gắn siêu dữ liệu nguồn gốc (Provenance Metadata) cho toàn bộ nội dung AI, tích hợp quy trình kiểm duyệt bắt buộc (Human-in-the-loop) và ghi nhật ký kiểm toán |
| Tự kiểm | C-G03 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa cơ chế truy vết nguồn gốc và ràng buộc kiểm duyệt cho nội dung AI.

- **Bất Biến Truy Xuất Nguồn Gốc (`AI Provenance Invariant`)**:
  - Mọi trường dữ liệu sinh bởi AI (định nghĩa, ví dụ, giải thích ngữ pháp) BẮT BUỘC lưu kèm metadata: `ModelName`, `ModelVersion`, `PromptTemplateId`, `GeneratedAtUtc`, `GenerationCostTokens`.
  - Không được phép xóa hoặc làm giả cờ `IsAiGenerated = true` khi lưu vào kho dữ liệu tạm.
- **Bắt Buộc Kiểm Duyệt Bởi Con Người (`Human-in-the-loop Invariant`)**:
  - Tuyệt đối CẤM tự động xuất bản (Auto-publish) mục từ AI sang trạng thái `PUBLISHED`.
  - Mục từ chỉ được xuất bản sau khi có chữ ký duyệt của ContentAdmin (`ApprovedByUserId`) kèm cờ bản quyền `RightsCleared == true`.

## 2. Mô hình Siêu Dữ Liệu Nguồn Gốc (AI Provenance Schema)

```mermaid
graph TD
    AI[AI Engine] --> Envelope[AiContentEnvelope]
    Envelope --> Field1[Content: Meaning, IPA, Examples]
    Envelope --> Field2[Provenance: Model, Version, PromptHash, Cost]
    Envelope --> Field3[ModerationState: PENDING_HUMAN_REVIEW]
    Field3 --> Human[Content Admin Dashboard]
    Human -->|Approve & Verify Rights| Publish[Publish with RightsCleared = true]
    Human -->|Reject| Archive[Archive to RejectedAIStore]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `PM-G01`: 100% bản ghi do AI tạo đều chứa đầy đủ trường `ProvenanceMetadata`.
- `PM-G02`: Cố gắng xuất bản trực tiếp không qua kiểm duyệt bị HTTP 403 Forbidden.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `PM13-01` | Tạo mục từ AI thành công | Payload chứa đủ model, promptHash, tokenCount và trạng thái `PENDING_REVIEW`. |
| `PM13-02` | ContentAdmin chỉnh sửa câu ví dụ AI và bấm duyệt | Ghi nhận cả bản gốc AI và bản sửa của Admin trong `ContentRevisionHistory`. |
| `PM13-03` | Người dùng thường cố kích hoạt publish nội dung AI | Hệ thống chặn quyền với mã lỗi `UNAUTHORIZED_AI_PUBLISH`. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M12-PM-F01` | Thêm bảng `AiGenerationLogs` trong CSDL để lưu trữ token cost | Hỗ trợ đối soát chi phí | M12-T013 |

## 5. Tự kiểm M12-T013
- Đã hoàn thành đặc tả `M12-AI-PROVENANCE-MODERATION-1.0`.
- Chốt cấu trúc Provenance metadata, Human-in-the-loop và cấm auto-publish.
- Ghi nhận 2 Regression Gates (`PM-G01`–`PM-G02`) và 3 Test Cases (`PM13-01`–`PM13-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới chốt kiểm duyệt và truy xuất nguồn AI M12-T013 | WSA-7K2 |

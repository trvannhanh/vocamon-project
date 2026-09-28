# Thiết kế bước biên tập kết quả AI

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M02-AI-CONTENT-EDITOR-FLOW-1.1` |
| Task | `M02-T026` |
| Đầu vào | `C0-T003`, `M02-T006`, `M02-T024`, `M02-T025` |
| Phạm vi | Staging, biên tập, duyệt hoặc từ chối nội dung AI trước khi materialize vào kho từ vựng |
| Runtime | API .NET, EF Core, admin Next.js `/ai-content` |
| Phiên bản | 1.1 — 2026-09-28 |

## 1. Invariant

1. Nội dung AI luôn vào staging với trạng thái `PendingReview`; preview, edit và approve không trực tiếp tạo `Vocabulary`.
2. Snapshot gốc, SHA-256 và metadata provider/model/prompt/quality policy không được sửa. Mỗi mutation moderation `edit`/`approve`/`reject` tạo revision append-only.
3. Người tạo nội dung không được tự sửa hoặc tự duyệt. Chỉ tài khoản `Admin`/`SuperAdmin` đang hoạt động được moderation.
4. Edit và approve bắt buộc có `ExpectedRevision`; stale request và RowVersion race đều trả `409 AI_CONTENT_REVISION_CONFLICT`, không ghi đè âm thầm.
5. Chỉ bản ghi `PendingReview` được edit/approve/reject. `Approved` và `Rejected` là terminal trong workflow này.
6. Approve bắt buộc xác nhận `RightsCleared` và kiểm tra lại snapshot hiện tại phía server. Approval chỉ cấp quyền cho request gốc materialize một lần ở bước riêng; persistence vocabulary, link provenance và set chạy trong transaction `Serializable` khi consume nội dung AI.
7. Reject bắt buộc có lý do. Bản rejected không có `VocabularyId` và không thể publish.

## 2. Trường nội dung và dữ liệu audit

Snapshot biên tập dùng đúng contract runtime `AiGeneratedVocabularyDto`:

- `Word`, `Meaning`, `Pronunciation`, `PartOfSpeech`, `CefrLevel`;
- `Description`, `ExampleSentence`.

Tất cả trường trên là bắt buộc. `Word` tối đa 80 ký tự theo schema staging. `PartOfSpeech` và CEFR phải thuộc allowlist; output tiếp tục qua `AiVocabularyQualityPolicy`. Server chuẩn hóa trim/casing trước khi lưu. Ba POS `determiner`, `auxiliaryverb`, `particle` được ánh xạ tường minh khi materialize, không rơi về `Noun`.

Response moderation trả thêm:

- `Origin = AI_GENERATED`, `IsHumanEdited`, người và thời điểm sửa gần nhất;
- trạng thái, revision hiện tại, rights clearance và reviewer;
- provenance model/contract/prompt/quality policy;
- audit trail revision gồm action, actor, thời điểm, rights clearance và reason/notes.

Migration `20260925134822_AddAiContentRevisionReason` thêm cột `Reason nvarchar(500) null` mà không sửa lịch sử migration.

## 3. API và workbench

| Thao tác | Endpoint | Guard chính |
|---|---|---|
| Lấy hàng chờ | `GET /api/admin/ai-content/pending` | Admin/SuperAdmin |
| Lưu revision | `PUT /api/admin/ai-content/{id}` | pending, reviewer độc lập, expected revision, đủ trường |
| Duyệt | `POST /api/admin/ai-content/{id}/approve` | pending, reviewer độc lập, expected revision, rights cleared, server revalidation |
| Từ chối | `POST /api/admin/ai-content/{id}/reject` | pending, expected revision, lý do bắt buộc |

Workbench `/ai-content` hiển thị hàng chờ, form từng trường, provenance chỉ đọc, audit trail và quyết định moderation. Bản nháp được giữ khi API trả 409; người dùng phải sao chép hoặc refresh để rebase thủ công. Khi form đang dirty, approve/reject bị khóa để tránh quyết định trên revision cũ.

## 4. Máy trạng thái

```mermaid
stateDiagram-v2
    [*] --> PendingReview: AI preview thành công
    PendingReview --> PendingReview: edit + append revision
    PendingReview --> Approved: reviewer độc lập + rights cleared
    PendingReview --> Rejected: lý do bắt buộc
    Approved --> [*]: request gốc materialize một lần
    Rejected --> [*]: không materialize
```

## 5. Nghiệm thu

- `GATE-M02-026-01`: thiếu trường bắt buộc, quá giới hạn schema, POS/CEFR sai hoặc JSON/hash/revision snapshot không khớp đều bị chặn trước approval.
- `GATE-M02-026-02`: edit giữ nguyên snapshot/provenance gốc và ghi actor/time/revision mới.
- `GATE-M02-026-03`: stale revision trả 409; terminal record không thể mutate lại.
- `GATE-M02-026-04`: self-edit/self-approval bị chặn; reject lưu lý do và không publish.
- `GATE-M02-026-05`: admin production build có route `/ai-content`; lint riêng các file thay đổi đạt.
- `GATE-M02-026-06`: content record trùng trong một request bị chặn; race consume được kiểm tra lại bên trong transaction và failure rollback vocabulary chưa liên kết.

Unit tests bao phủ provenance staging, thiếu provenance, edit/approve, role, rights clearance, separation of duties, validation trường, reject reason, terminal guard, server-side revalidation, duplicate ID và concurrent-consumption conflict trước commit. Full .NET đạt 949/949; kiểm tra SQL Server đa tiến trình/staging tiếp tục ở `M02-T045`/`C0-T002`. Migration được EF CLI nhận diện và sinh đúng SQL; áp dụng LocalDB phải chạy dưới tài khoản Windows sở hữu instance.

## 6. Ranh giới còn lại

- TTL, blacklist và chính sách tái sinh thuộc `M02-T027`.
- Metrics chất lượng/chi phí thuộc `M02-T028`.
- Staging/live provider evidence vẫn phụ thuộc `C0-T002`; fake/local verification không đóng release gate này.
- Không tự động publish hoặc thay đổi nội dung đã materialize.
- D-506 chỉ supersede thời điểm enforcement D-053 cho lát local M02-T026. Correctness hiện dùng expected revision + RowVersion; `M02-T026-A` sở hữu expectedVersionDigest, soft lease 15 phút, presence và structural diff, là dependency bắt buộc trước `M02-T045`/release. Workbench hiện yêu cầu refresh/rebase thủ công khi 409.

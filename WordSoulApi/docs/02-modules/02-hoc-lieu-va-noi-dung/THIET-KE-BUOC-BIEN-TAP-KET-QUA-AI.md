# Thiết kế bước biên tập kết quả AI

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M02-AI-CONTENT-EDITOR-FLOW-1.2` |
| Task | `M02-T026`, `M02-T026-A` |
| Đầu vào | `C0-T003`, `M02-T006`, `M02-T024`, `M02-T025` |
| Phạm vi | Staging, biên tập, duyệt hoặc từ chối nội dung AI trước khi materialize vào kho từ vựng |
| Runtime | API .NET, EF Core, admin Next.js `/ai-content` |
| Phiên bản | 1.2 — 2026-09-28 |

## 1. Invariant

1. Nội dung AI luôn vào staging với trạng thái `PendingReview`; preview, edit và approve không trực tiếp tạo `Vocabulary`.
2. Snapshot gốc, SHA-256 và metadata provider/model/prompt/quality policy không được sửa. Mỗi mutation moderation `edit`/`approve`/`reject` tạo revision append-only.
3. Người tạo nội dung không được tự sửa hoặc tự duyệt. Chỉ tài khoản `Admin`/`SuperAdmin` đang hoạt động được moderation.
4. Mọi mutation moderation bắt buộc có `ExpectedRevision`, `ExpectedVersionDigest` và lease token hợp lệ khi Redis hoạt động. Stale request và RowVersion race đều trả `409 AI_CONTENT_VERSION_CONFLICT` kèm structural diff ba chiều; không ghi đè hoặc auto-merge âm thầm.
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
- trạng thái, revision hiện tại, `VersionDigest`, rights clearance và reviewer;
- provenance model/contract/prompt/quality policy;
- audit trail revision gồm action, actor, thời điểm, rights clearance và reason/notes.

Migration `20260925134822_AddAiContentRevisionReason` thêm lý do revision. Migration tăng dần `20260928044219_AddAiContentCollaboration` thêm `AiContentRebaseCommitRecords` và chi tiết audit force-release; không sửa lịch sử migration.

## 3. API và workbench

| Thao tác | Endpoint | Guard chính |
|---|---|---|
| Lấy hàng chờ | `GET /api/admin/ai-content/pending` | Admin/SuperAdmin |
| Lưu revision | `PUT /api/admin/ai-content/{id}` | pending, reviewer độc lập, digest CAS, lease, đủ trường |
| Duyệt | `POST /api/admin/ai-content/{id}/approve` | pending, reviewer độc lập, digest CAS, lease, rights cleared, server revalidation |
| Từ chối | `POST /api/admin/ai-content/{id}/reject` | pending, digest CAS, lease, lý do bắt buộc |
| Lấy/cấp/gia hạn/nhả lease | `GET/POST /api/admin/ai-content/{id}/collaboration/*` | Admin/SuperAdmin, token theo phiên trình duyệt, TTL 15 phút |
| Force release | `POST /api/admin/ai-content/{id}/collaboration/force-release` | chỉ SuperAdmin, lý do 10–500 ký tự, audit requested/outcome |

Workbench `/ai-content` acquire lease khi reviewer độc lập chọn bản ghi, heartbeat mỗi 60 giây, giải phóng bằng request `keepalive`, nhận presence qua SignalR và polling dự phòng. Tab không có đúng token luôn chỉ đọc, kể cả cùng tài khoản; người tạo bản ghi không tự giữ lease. Khi Redis lỗi, UI vẫn cho mutation qua SQL CAS. Response 409 mở structural diff để người dùng chọn từng trường, rồi commit rebase với lineage digest được server xác minh và lưu audit bất biến. Khi form đang dirty, approve/reject bị khóa để tránh quyết định trên revision cũ.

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
- `GATE-M02-026-07`: lease Redis TTL 15 phút, heartbeat 60 giây, token không lộ cho tab/người xem khác; Redis lỗi suy giảm sang SQL digest/RowVersion CAS.
- `GATE-M02-026-08`: GET presence không tự broadcast; SignalR chỉ là invalidation trung lập, không tạo feedback loop hoặc làm mutation đã commit thất bại.
- `GATE-M02-026-09`: conflict ID gắn xác định với record/base/current digest; rebase giả mạo bị chặn và resolved diff được lưu bền vững.
- `GATE-M02-026-10`: force-release chỉ SuperAdmin, lưu lý do và phân biệt audit `RELEASED`, `NOOP`, `FAILED` theo kết quả Redis thật.

Unit tests bao phủ provenance staging, digest conflict/diff, rebase hợp lệ và giả mạo, token isolation cùng tài khoản, Lua acquire/heartbeat TTL, release đúng/sai token, Redis degraded, force-release audit và SignalR feedback-loop guard. Full .NET đạt 979/979; admin scoped lint, TypeScript và production build 25/25 route đạt. EF không có model drift và sinh được idempotent SQL. LocalDB apply và Redis/SignalR/browser đa tiến trình thật tiếp tục ở `M02-T045`/`C0-T002` vì sandbox không sở hữu LocalDB và không có Redis runtime.

## 6. Ranh giới còn lại

- TTL, blacklist và chính sách tái sinh thuộc `M02-T027`.
- Metrics chất lượng/chi phí thuộc `M02-T028`.
- Staging/live provider evidence vẫn phụ thuộc `C0-T002`; fake/local verification không đóng release gate này.
- Không tự động publish hoặc thay đổi nội dung đã materialize.
- `M02-T026-A` đã hiện thực D-053 cho AI content editor bằng digest CAS + RowVersion, soft lease Redis 15 phút, SignalR presence, structural diff/manual rebase và durable rebase audit. Bằng chứng Redis/SignalR/browser đa tiến trình thật vẫn thuộc `M02-T045`/`C0-T002`; local fallback không đóng release gate.

# Bộ nghiệm thu xuyên chức năng M02

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M02-CROSS-FUNCTIONAL-ACCEPTANCE-1.0` |
| Task | `M02-T045` |
| Phụ thuộc | `C0-T003`; `M02-T010`, `M02-T014`, `M02-T023-A`, `M02-T026-A`, `M02-T028`, `M02-T034`, `M02-T041`, `M02-T044` |
| Phạm vi | API, learner web và admin web chạy local; provider ngoài được thay bằng fake/disabled |
| Cổng thực thi | `Suite=M02CrossFunctional` |
| Phiên bản | 1.0 — 2026-09-28 |

## 1. Trạng thái local

M02 đã có cổng test độc lập ban đầu, gom các kiểm tra hiện thực cho tạo bộ, kiểm tra quyền, AI preview, staging, cộng tác biên tập, duyệt/từ chối, materialize một lần, thư viện người học, metrics/chi phí và cấu hình thưởng. Cổng chưa đủ để đóng task cho tới khi các khoảng trống ở mục 5 có test thực thi. Lệnh chuẩn:

```powershell
dotnet test WordSoul.Tests/WordSoul.Tests.csproj --no-restore --filter "Suite=M02CrossFunctional&Determinism!=Statistical"
```

Baseline hiện tại ngày 2026-10-02: `183/183` test deterministic đạt (`179` unit + `4` integration), không dùng network hoặc credential. Đây là bằng chứng đang mở rộng, chưa phải kết luận nghiệm thu cuối.

## 2. Ma trận chức năng và rủi ro

| Miền | Thành công | Lỗi/quyền | Gửi lặp/đồng thời | Dữ liệu/truy vết | Bằng chứng tự động |
|---|---|---|---|---|---|
| Tạo và sửa bộ | Bộ hợp lệ được tạo/cập nhật, mapping trả đúng | Chặn tiêu đề rỗng, mục trùng/quá giới hạn, thiếu mục, không phải owner | Mutation chỉ commit qua unit of work | Set và item được đọc lại theo DTO chuẩn | `VocabularySetServiceTests` |
| Xuất bản và thêm thư viện | Owner xuất bản; learner thêm bộ public hoặc bộ private của chính mình | Chặn non-owner, set không tồn tại, public lặp và private của người khác | Add lặp bị từ chối; remove thiếu là no-op xác định | Quan hệ thư viện được lưu/xóa mà không xóa lịch sử học | `VocabularySetServiceTests`, `UserVocabularySetServiceTests` |
| Tìm kiếm và trạng thái thu hồi | Discovery chỉ trả bộ public còn active; owner vẫn thấy bộ đã thu hồi trong thư viện | Anonymous/non-owner không thấy bộ recalled; không thể thêm hoặc mở phiên mới | Phiên đang chạy được trả trước recall gate; lịch sử/quan hệ không bị xóa | DTO giữ `IsActive=false` và tiến trình cũ để UI giải thích trạng thái | `VocabularySetRepositoryTests`, `UserVocabularySetServiceTests`, `LearningSessionServiceTests` |
| AI preview và tái sử dụng | Batch tối đa 20, reuse đúng sense, partial result giữ đủ item | Chặn input sai, ambiguity, provider mismatch/failure và rejection block trước egress | Canonical duplicate chỉ lookup/gọi provider một lần; request semantic đồng thời dùng chung kết quả | Provenance/status/reason per item; chỉ success đúng identity được cache/stage | `VocabularySetServiceTests` |
| Staging và kiểm duyệt | Stage, edit, approve/reject theo revision append-only | Chặn self-review, thiếu rights/reason, dữ liệu sai, terminal mutation | Digest CAS/RowVersion trả conflict ổn định; consume concurrent không tạo/link dở dang | Snapshot gốc bất biến, revision và governance audit được giữ | `AiContentModerationServiceTests`, `AiContentModerationControllerTests` |
| Cộng tác biên tập | Lease 15 phút, heartbeat và release đúng token | Tab khác không thấy token; Redis lỗi suy giảm sang SQL CAS; force release chỉ SuperAdmin | Lua acquire/renew/release nguyên tử; rebase giả bị từ chối | Conflict/rebase/force-release ghi audit đúng outcome | `AiContentCollaborationServiceTests`, `AiContentModerationServiceTests`, `AiContentModerationControllerTests` |
| TTL và từ chối tái sinh | Pending quá hạn chuyển `Expired`; terminal quá retention được purge | Rejection block còn tồn tại sau purge | Cleanup theo batch; race correctness dựa RowVersion | Audit expire/purge và byte count aggregate, không lưu content cá nhân | `AiStagingGovernanceServiceTests` |
| Khiếu nại quyết định nội dung | Owner submit, bổ sung evidence; admin queue/detail/assign/decision | Chặn non-owner, reviewer không độc lập, category/resolution sai, quá cửa sổ 14 ngày | Unique record/revision, exact replay và expected-version CAS | Event append-only giữ actor/state/detail, không FK staging; approval chưa republish | `ContentDecisionAppealServiceTests` |
| Chỉ số và ngân sách AI | DAR/HER/quality/safety và chi phí được tính theo mẫu số đã chốt | Budget hết chặn trước provider; cửa sổ báo cáo sai bị từ chối | Một ngân sách tháng chung; cảnh báo 80% chỉ ghi một lần | Ledger aggregate không chứa user/content/raw payload | `AiMetricsServiceTests`, `AiUsageBudgetServiceTests` |
| Thu hồi mục từ khỏi catalog | Catalog chỉ chọn item `Published`, đủ dữ liệu và đúng attribution | Draft/recalled/custom/ineligible bị loại fail-closed | Thứ tự curated xác định, không suy diễn asset thiếu | Metadata nguồn/checksum/variant được kiểm tra | `PronunciationStarterCatalogTests` |
| Cấu hình thưởng | Chọn pet từ cấu hình hợp lệ và trả snapshot versioned | Trọng số 0, pet inactive hoặc mixed version bị chặn fail-closed | Kết quả luôn thuộc set cấu hình; snapshot không phụ thuộc client | Version, digest, roll và snapshot đủ để kiểm toán | `SetRewardPetServiceTests` |

## 3. Cấp bằng chứng

| Cấp | Nội dung | Trạng thái |
|---|---|---|
| `L1` | Unit/service/controller test deterministic, không network | Đạt qua `Suite=M02CrossFunctional` |
| `L2` | Full .NET regression và EF model/migration checks | Hiện đạt: .NET `1020/1020` (`931` unit + `89` integration); EF no-drift và sinh idempotent script; chạy lại sau khi khép coverage |
| `L3` | Learner/admin lint, typecheck và production build | Baseline đạt: learner `36/36` + build; admin scoped lint/typecheck + build `25/25` route; chạy lại trước khi đóng |
| `L4` | SQL Server LocalDB thật, Redis/SignalR đa tiến trình, browser đa tab, provider/billing/staging trace | Chưa đạt trong sandbox; thuộc release gate `C0-T002` |

## 4. Gate chạy lại

1. Chạy suite M02 và toàn bộ solution; không test nào yêu cầu Azure, Gemini, Redis hoặc credential.
2. EF không có pending model changes và sinh được idempotent migration script.
3. Learner chạy test/build; admin chạy lint phạm vi M02, typecheck và production build.
4. Secret/diff scan không đưa credential, raw provider payload hoặc thay đổi ngoài batch vào commit.
5. LocalDB migration phải do tài khoản Windows sở hữu instance chạy; thất bại do sandbox không được diễn giải thành migration lỗi.

## 5. Khoảng trống phát hành

- `C0-T002` vẫn chặn provider thật và staging/live release. Test local không được dùng để tự đóng gate này.
- Redis/SignalR/browser đa tab thật cần execution trace cho lease takeover, disconnect, reconnect, force-release và rebase giữa nhiều tiến trình.
- LocalDB migration cần chạy dưới tài khoản sở hữu instance `Nhanh\tranv`; đây là giới hạn tài khoản sandbox, không phải dependency của `C0-T002`. SQL Server staging đa tiến trình vẫn cần execution trace release riêng.
- Billing receipt, cảnh báo M11 và propagation cache/worker distributed cần bằng chứng runtime riêng.
- Chưa được đóng local: T010/T014/T023-A còn thiếu nối runtime đầy đủ. T034 đã có foundation API/service/persistence cho submit, queue/detail, assign, evidence và decision với CAS/audit độc lập staging, nhưng còn recall appeal, restore publish/cache, deadline worker/withdraw, M10/M11/outbox và tải/SLA. Reward-pet mutation của T044 đã có durable monotonic version, SQL Server per-set lock + expected-version CAS, replay theo operation ID, audit giữ qua xóa set với DropRate trước/sau, CORS/admin retry khóa nguyên command và test relational. Nhánh RewardConfigCode/Gold cũ đã được D-512 thay thế cho scope hiện hành, không còn là blocker giả. Discovery/recalled-set đã có test repository/service, completion của phiên cũ giữ lịch sử nhưng chặn toàn bộ reward. Đây là thiếu implementation/test local cần xử lý trong task, không phải khoảng trống L4 được phép hoãn.

## 6. Quy tắc đóng task

`M02-T045` chỉ được đóng khi `L1`–`L3` đạt và toàn bộ khoảng trống local trong mục 5 có bằng chứng thực thi. Các khoảng trống release `L4` vẫn được giữ riêng ở `C0-T002`. Việc đóng task không cho phép bật provider thật, tự động công khai nội dung AI hoặc bỏ qua kiểm tra quyền, rights clearance, CAS và audit.

Kết quả baseline ngày 2026-10-02 (không phải kết luận đóng task):

- `Suite=M02CrossFunctional&Determinism!=Statistical`: baseline cũ `143/143`; hiện đạt `183/183` (`179` unit + `4` integration) sau discovery/recalled-set, appeal lifecycle foundation, policy asset/reward, chặn reward khi hoàn tất phiên trên set recalled và durable reward mutation.
- Toàn solution: `931` unit + `89` integration = `1020/1020` đạt.
- Learner: `36/36` test và production build đạt; chỉ còn cảnh báo Rollup/chunk size không chặn.
- Admin: `tsc --noEmit`, scoped lint trang AI content và production build `25/25` route đạt; trang vocabulary detail vẫn còn debt lint cũ ngoài lát appeal.
- EF: không có pending model changes; sinh script idempotent thành công.
- LocalDB apply không chạy trong sandbox vì instance thuộc tài khoản Windows `Nhanh\tranv`; đây là giới hạn môi trường, không phải lỗi migration.

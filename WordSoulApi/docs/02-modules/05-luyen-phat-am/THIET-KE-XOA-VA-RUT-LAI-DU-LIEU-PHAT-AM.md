# Thiết kế xóa và rút lại dữ liệu phát âm M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-VOICE-DATA-ERASURE-WITHDRAWAL-1.1` |
| Task | M05-T039 |
| Đầu vào | `M05-VOICE-DATA-LIFECYCLE-MAP-1.1` (D-393), `M01-ACCOUNT-DELETION-REQUEST-1.0` (D-148), `M01-ANONYMIZATION-DELETION-MATRIX-1.1` (D-149) |
| Phạm vi | Rút consent xử lý giọng nói; dừng lần đánh giá đang chạy; xử lý dữ liệu M05 khi tài khoản bị xóa vĩnh viễn; trạng thái, thời hạn, idempotency và nghĩa vụ nhà cung cấp |
| Ngoài phạm vi | Triển khai worker xóa tài khoản M01, legal-hold engine M11 và provider live khi C0-T002 chưa đạt |
| Phiên bản | 1.1 — 2026-08-28 |

## 1. Quyết định và invariant

Ba hành động sau có nghĩa khác nhau và không được nhập làm một:

1. **Rút consent giọng nói** có hiệu lực ngay sau khi bản ghi `Withdrawn` được commit. Hành động này chặn lần đánh giá mới và hủy lần đang xử lý, nhưng không tự xóa lịch sử điểm chuẩn hóa đã hoàn tất.
2. **Xóa lịch sử phát âm** là yêu cầu riêng. API cho yêu cầu này chưa thuộc lát hiện tại; khi được triển khai phải dùng cùng quy tắc trạng thái, thời hạn và idempotency ở tài liệu này.
3. **Xóa tài khoản vĩnh viễn** xảy ra sau grace period do M01 sở hữu. M05 hard-delete dữ liệu còn liên kết với người dùng; chỉ aggregate đã tách định danh hoặc audit tối thiểu có căn cứ mới được giữ.

Invariant bắt buộc:

- M05 không lưu raw audio ở browser sau khi kết thúc phiên, API disk, SQL, blob storage, log hoặc audit. Vì vậy không tồn tại tác vụ “quét S3 staging” cho audio phát âm.
- Rút consent không biến lần đang chạy thành điểm `0`/`Wrong`, không cập nhật streak, thống kê học thuật, SRS, XP, quest hoặc achievement.
- Lần đang chạy bị rút consent kết thúc `TechnicalFailure` với `FailureCode = VOICE_CONSENT_WITHDRAWN`; mọi score, classification, phoneme feedback và quality flags phải `null`.
- Salted hash ổn định vẫn là dữ liệu giả danh nếu còn khả năng nối lại. M05 không giữ lịch sử phát âm theo `SHA256(UserId + Salt)` để gọi là ẩn danh.
- Mọi yêu cầu xóa có một `ErasureRequestId` bất biến. Replay cùng ID không xóa hai lần; payload khác cùng ID trả conflict.

## 2. Trạng thái và thời hạn

### 2.1. Rút consent

| Trạng thái | Điều kiện vào | Hành động | Deadline |
|---|---|---|---|
| `VOICE_ACTIVE` | Quyết định gần nhất của policy hiện hành là `Granted` | Cho phép mở micro và gửi assessment | — |
| `WITHDRAWAL_COMMITTED` | Append bản ghi `Withdrawn` thành công | Chặn upload/assessment mới; phát tín hiệu hủy các operation của user | Hiệu lực API <= 1 giây |
| `ACTIVE_OPERATIONS_CANCELLING` | Có assessment đang giữ buffer/provider call | Hủy linked token; provider adapter phải tôn trọng cancellation | Không vượt provider timeout; mục tiêu local <= 1 giây |
| `QUIESCED` | Không còn operation M05 đang chạy | Giải phóng buffer/stream; không ghi kết quả học thuật | Trước khi response withdraw hoàn tất |
| `RECONSENTED` | Có bản ghi `Granted` mới đúng policy | Cho phép các lần mới; không hồi sinh request cũ | Sau hành động rõ ràng của user |

`RecordConsentAsync(..., granted: false)` commit quyết định trước, hủy operation trong registry dùng chung và chờ khóa theo user về trạng thái yên trước khi trả response. Client cũng phải dừng `MediaRecorder`, mọi track và xóa blob đang giữ.

### 2.2. Xóa tài khoản vĩnh viễn

| Trạng thái | Chủ sở hữu | Ý nghĩa / hành động | Deadline |
|---|---|---|---|
| `PENDING_GRACE` | M01 | Yêu cầu hợp lệ, có `RequestedAtUtc` và `DeletionDeadlineUtc`; chưa xóa dữ liệu | 30 ngày theo M01 |
| `CANCELLED` | M01 | Hủy trong grace period | Consent giọng nói không tự grant lại; cần hành động consent mới |
| `ERASURE_READY` | M01 | Hết grace period, không legal hold | Phát command/event có `ErasureRequestId`, user và deadline |
| `M05_ERASURE_RUNNING` | M05 | Hủy operation, xóa dữ liệu liên kết, kiểm tra residue | Bắt đầu <= 1 phút sau khi nhận; hoàn tất <= 24 giờ |
| `M05_ERASURE_COMPLETED` | M05 | Ghi receipt chỉ gồm request ID, outcome, thời điểm và số lượng theo loại | Terminal, replay-safe |
| `M05_ERASURE_FAILED_RETRYABLE` | M05 | Lỗi tạm thời; không báo hoàn tất giả | Retry có backoff bằng cùng request ID, vẫn trong deadline |
| `BLOCKED_LEGAL_HOLD` | M01/M11 | Chỉ giữ đúng dataset/phạm vi có căn cứ | Có lý do, chủ sở hữu và `ReviewAtUtc`; không vô thời hạn |

M01 sở hữu trạng thái tổng thể và deadline. M05 chỉ xác nhận hoàn tất sau khi transaction xóa và residue check thành công. Worker/orchestrator M01 hiện chưa được triển khai; do đó luồng xóa tài khoản chưa được coi là runtime-complete.

## 3. Ma trận xử lý dữ liệu M05

| Dữ liệu | Khi rút consent | Khi xóa tài khoản vĩnh viễn | Dữ liệu được giữ và lý do |
|---|---|---|---|
| Browser blob / MediaStream | Dừng track, revoke URL, giải phóng blob | Không còn dữ liệu server để xóa | Không giữ |
| API multipart buffer / provider request body | Hủy operation, dispose stream/buffer | Không còn dữ liệu bền vững để xóa | Không giữ |
| Provider audio/transcript tạm | Gửi cancellation nếu provider hỗ trợ; theo retention-delete contract | Gửi deletion request nếu provider có lưu ngoài dự kiến; reconcile trạng thái ngoài hệ thống | Chỉ giữ external deletion receipt không chứa nội dung |
| `PronunciationAttempt` và fingerprint | Giữ attempt đã hoàn tất; attempt đang chạy chuyển technical failure không có score | `HARD_DELETE` toàn bộ row gắn user | Không giữ lịch sử theo pseudonymous user key |
| `VoiceConsentRecord` | Append `Withdrawn`, giữ chuỗi quyết định để thực thi policy | `HARD_DELETE` row gắn user sau khi receipt xóa tối thiểu được ghi | Receipt không chứa quyết định/audio; dùng để chứng minh job đã chạy |
| Support access grant | Thu hồi quyền đang hiệu lực | `HARD_DELETE` | Audit bảo mật tối thiểu do M11 sở hữu |
| Skill profile/evidence M04 | Không thay đổi bởi withdrawal; attempt bị hủy không phát evidence | `HARD_DELETE` row gắn user | Chỉ aggregate thống kê đã tách định danh thật sự |
| Inbox/quarantine chứa `AudioAttemptId` | Không tạo event cho attempt bị hủy | Xóa row nối được tới tập attempt của user; receipt chỉ ghi số lượng | Không giữ attempt ID/digest có thể nối lại |
| History access audit | Giữ để điều tra truy cập và chuỗi hash | M11 redact/giả danh actor/subject theo retention có căn cứ | Event code, thời điểm, mục đích và integrity hash; không có audio |
| Reward/quest/progress outcome ở M04/M06/M07 | Không phát outcome từ attempt bị hủy | Module sở hữu tự xử lý theo cùng `ErasureRequestId` | Chỉ ledger/audit có nghĩa vụ giữ, đã redact định danh |
| Application/security log | Không ghi audio, transcript, reference text hoặc provider payload | Redact/delete subject trực tiếp theo M11 | Có thể giữ event code, request ID, thời điểm và lý do theo retention M11 |

Quan hệ EF hiện tại cascade attempt, consent, support grant, skill profile và skill evidence theo `User`. Inbox/quarantine và history-access audit không có FK cascade nên residue handler phải xử lý tường minh; cascade không thay thế orchestration, residue check và receipt idempotent.

## 4. Biên provider và lỗi

- Provider live chỉ bật sau C0-T002 và bằng chứng: no training, retention phù hợp, cancellation/deletion API, khu vực xử lý và danh sách subprocessor.
- Nếu cancellation không được provider xác nhận, trạng thái ngoài hệ thống là `PENDING_PROVIDER_CONFIRMATION`; worker retry/reconcile nhưng không lưu lại audio để gửi lần hai.
- Provider timeout, unavailable hoặc malformed sau withdrawal vẫn được chuẩn hóa thành `VOICE_CONSENT_WITHDRAWN` nếu cancellation xuất phát từ withdrawal.
- Log chỉ dùng `AudioAttemptId`/`ErasureRequestId`, mã lỗi và timestamp; cấm raw response, token, audio, transcript và PII.

## 5. Gate và case nghiệm thu

| Gate | Điều kiện đạt |
|---|---|
| `VDE-G01` | Withdraw commit trước khi chặn request mới; response chỉ trả khi operation của user đã quiesce |
| `VDE-G02` | Attempt bị hủy không có score/outcome và trả `403 VOICE_CONSENT_REQUIRED` cho lần mới |
| `VDE-G03` | Zero raw-audio persistence được kiểm tra ở model/schema/log; không có tác vụ S3 audio giả |
| `VDE-G04` | Account erasure có request ID, trạng thái, deadline, retry và receipt idempotent |
| `VDE-G05` | Dữ liệu user-linked M05 bị hard-delete; aggregate/audit giữ lại đã tách định danh và có lý do/retention |
| `VDE-G06` | Provider deletion/cancellation có trạng thái reconcile; live vẫn khóa khi thiếu evidence |

| Case | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `VDE39-01` | Withdraw khi provider đang xử lý | Operation bị cancel; attempt là technical failure `VOICE_CONSENT_WITHDRAWN`, không score/outcome |
| `VDE39-02` | Upload sau withdrawal | `403 VOICE_CONSENT_REQUIRED`; provider không được gọi |
| `VDE39-03` | Withdraw khi không có operation | Append decision và trả trạng thái mới, không cần cleanup storage |
| `VDE39-04` | Replay account erasure cùng request ID | Trả receipt cũ/tiếp tục job cũ, không tạo job thứ hai |
| `VDE39-05` | Xóa tài khoản sau deadline | Không còn attempt, consent, access grant, skill row gắn user; residue guard đạt |
| `VDE39-06` | Có legal hold hợp lệ | Chỉ dataset được nêu bị giữ; receipt có reason, owner và review deadline |
| `VDE39-07` | Provider deletion chưa xác nhận | Job không báo completed; chuyển retry/reconcile mà không lưu raw audio |

## 6. Hiện trạng triển khai

- Đã có runtime cancellation theo user bằng singleton operation registry. Withdrawal hủy assessment đang chạy, chờ quiesce và không ghi provider result.
- Đã có unit regression `Consent_withdrawal_cancels_active_assessment_without_persisting_provider_result`.
- Zero raw-audio persistence và schema guard đã có từ M05-T038.
- Chưa có account deletion worker/event/receipt và provider deletion reconciliation. Đây là điều kiện release của phần account erasure, không phải bằng chứng đã hoàn thành runtime.

## 7. Lịch sử

| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Đặc tả ban đầu dựa trên S3 staging và pseudonymous score history | WSA-7K2 |
| 2026-08-28 | 1.1 | Đồng bộ zero raw-audio persistence; tách withdrawal/account erasure; thêm trạng thái, deadline, idempotency, dataset matrix và runtime cancellation | WSA-7K2 |

# Bàn giao module M04 — Ôn tập ngắt quãng và tiến độ

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M04-HANDOFF-1.0` |
| Task | M04-T046 |
| Phạm vi | Chỉ mục chuẩn cuối giai đoạn cho quyết định, công thức, luồng, contract liên module, bằng chứng local và giới hạn phát hành M04 |
| Phiên bản | 1.0 — 2026-08-26 |

## 1. Thứ tự nguồn chuẩn

Khi tài liệu cũ dùng ví dụ hoặc thuật ngữ khác nhau, áp dụng thứ tự sau:

1. 25 quyết định đã chốt trong [QUYET-DINH-MO.md](QUYET-DINH-MO.md).
2. Contract chuyên biệt được liên kết trong tài liệu này.
3. Invariant đã có code/test trong [bộ nghiệm thu xuyên chức năng](BO-NGHIEM-THU-XUYEN-CHUC-NANG.md).
4. `TASK-BACKLOG.md` và `PHAN-TICH-CHUYEN-SAU.md` chỉ giữ bối cảnh lập kế hoạch, không ghi đè quyết định hoặc contract cuối.

Ba điểm đã được hợp nhất khi bàn giao:

- SRS dùng 6 grade nội bộ `q = 0..5`; bốn nhãn chỉ là cách diễn giải learner-facing.
- “Đánh dấu đã biết” cần kiểm tra nhanh và khởi tạo bảo thủ ở `REVIEWING`, không cấp `MASTERED` tức thời.
- `SrsMaxIntervalDays` là hard cap toàn cục; policy chỉ được đặt cap theo trạng thái/độ tin cậy thấp hơn hard cap đó.

## 2. Chỉ mục 25 quyết định

| Quyết định | Nội dung khóa | Contract/task truy vết |
|---|---|---|
| M04-D001 | Tiến độ theo từng nghĩa/cách dùng | `M04-USER-SENSE-UNIT-1.0` / M04-T002 |
| M04-D002 | Chỉ bằng chứng hợp lệ tạo hồ sơ | `M04-INIT-PROFILE-CONDITIONS-1.0` / M04-T003 |
| M04-D003 | Mark known cần quick recall, không mastered ngay | `M04-RESET-MARK-KNOWN-1.0` / M04-T005 |
| M04-D004 | Reset giữ lịch sử và tạo adjustment | `M04-RESET-MARK-KNOWN-1.0`, `M04-IMMUTABLE-HISTORY-COMPENSATING-ADJUSTMENT-1.0` |
| M04-D005 | Initial recall là bằng chứng nhớ chính | `M04-VALID-EVIDENCE-RULES-1.0` / M04-T010 |
| M04-D006 | 6 grade nội bộ, 4 nhãn diễn giải | `M04-QUALITY-RATING-POLICY-1.0`, `M04-STANDARD-GRADING-EXAMPLES-1.0` |
| M04-D007 | Tốc độ chỉ điều chỉnh nhẹ theo ngữ cảnh | `M04-RESPONSE-SPEED-THRESHOLDS-1.0` / M04-T012 |
| M04-D008 | Hint/retry giới hạn grade, không thay initial recall | `M04-HINT-RETRY-IMPACT-1.0` / M04-T013 |
| M04-D009 | Mastered cần nhiều bằng chứng cách nhau theo thời gian | `M04-MEMORY-STATES-DEFINITIONS-1.0` / M04-T015 |
| M04-D010 | Bằng chứng quên có thể đưa mastered về relearning | `M04-SRS-INTERVAL-CALCULATION-1.0` / M04-T016 |
| M04-D011 | Retention target phải hiệu chuẩn và version hóa | `M04-POLICY-QUALITY-METRICS-1.0` / M04-T043 |
| M04-D012 | Hard cap interval cấu hình; cap cụ thể không vượt trần | `M04-POLICY-PARAMETER-CATALOG-1.0` / M04-T039 |
| M04-D013 | Due theo instant UTC, hiển thị theo ngày địa phương | `M04-SCHEDULE-TIMEZONE-1.0` / M04-T017 |
| M04-D014 | Đổi timezone không tính lại instant cũ | `M04-SCHEDULE-TIMEZONE-1.0` / M04-T017 |
| M04-D015 | Ưu tiên kết hợp retention, trạng thái và overdue | `M04-REVIEW-PRIORITY-SCORE-1.0` / M04-T021 |
| M04-D016 | M03 quyết định cap phiên; M04 không hard-cap ngày | `M04-BACKLOG-MANAGEMENT-1.0` / M04-T022 |
| M04-D017 | Mục trong phiên mở được reservation và loại khỏi queue mới | `M04-REVIEW-QUEUE-HANDOFF-1.0` / M04-T023 |
| M04-D018 | Learner xem nhãn diễn giải, không xem xác suất chắc chắn | `M04-RETENTION-SCORE-CALCULATION-1.0`, `M04-SCHEDULE-EXPLANATION-1.0` |
| M04-D019 | Phát âm tách hoàn toàn khỏi memory/SRS | `M04-PRONUNCIATION-MEMORY-IMPACT-1.0` / M04-T030 |
| M04-D020 | Tiến độ bộ theo phiên bản hiện tại, giữ lịch sử phiên bản học | `M04-VOCAB-SET-PROGRESS-SUMMARY-1.0` / M04-T031 |
| M04-D021 | Một hồ sơ nghĩa toàn cục đóng góp cho nhiều bộ | `M04-VOCAB-SET-PROGRESS-SUMMARY-1.0`, `M04-USER-PROGRESS-METRICS-1.0` |
| M04-D022 | Bỏ bộ không xóa hồ sơ/lịch sử toàn cục | `M04-DUE-ITEM-SELECTION-CRITERIA-1.0` / M04-T020 |
| M04-D023 | Policy mới chỉ áp cho evidence mới; không rewrite âm thầm | `M04-POLICY-VERSION-MIGRATION-STRATEGY-1.0` / M04-T042 |
| M04-D024 | Thử nghiệm cần cohort ổn định, mô phỏng và guardrail | `M04-POLICY-SIMULATION-ENGINE-1.0`, `M04-POLICY-QUALITY-METRICS-1.0` |
| M04-D025 | Lịch sử theo vòng đời tài khoản, xóa thì bỏ liên kết nhận dạng | `M04-REVIEW-LOG-SCHEMA-1.0`, `M04-REVIEW-LOG-AUTHORIZATION-1.0` |

Đủ 25/25 mã `M04-D001`–`M04-D025`; không còn quyết định M04 ở trạng thái mở.

## 3. Công thức và luồng chuẩn

| Boundary | Quy tắc chuẩn | Nguồn |
|---|---|---|
| Grade | Số nguyên `q ∈ [0,5]`; `q < 3` là recall failure | [Chính sách điểm](CHUAN-HOA-CHINH-SACH-DIEM-CHAT-LUONG.md) |
| SM-2 | Lần 1 = 1 ngày, lần 2 = 6 ngày, sau đó nhân EF; EF và interval luôn bị kẹp | [Tính khoảng ôn](CHUAN-HOA-TINH-KHOANG-ON-VA-THAM-SO.md) |
| Retention | `R(t) = exp(-t/S)`, `S = IntervalDays × EF / 2.50`; chỉ số nội bộ | [Điểm duy trì](CHUAN-HOA-DIEM-DUY-TRI.md) |
| Priority | `P = (1-R)×100 + StateBonus + OverdueDays×2`; giảm dần theo P, tie-break EF rồi ID | [Điểm ưu tiên](THIET-KE-DIEM-UU-TIEN-DANH-SACH-ON.md) |
| Time | So sánh due bằng UTC instant; timezone chỉ đổi grouping/display | [Thời điểm và múi giờ](CHUAN-HOA-THOI-DIEM-ON-VA-MUI-GIO.md) |
| History | Append-only before/after; sửa sai bằng compensating adjustment | [Lịch sử ôn](CHUAN-HOA-BAN-GHI-LICH-SU-ON.md), [điều chỉnh bù](THIET-KE-LICH-SU-BAT-BIEN-VA-DIEU-CHINH-BU.md) |
| Policy recovery | Config lỗi fallback safe default; warning >25% relapse, rollback >35% relapse hoặc >5% error; không xóa history | [Phục hồi cấu hình](THIET-KE-PHUC-HOI-KHI-CHINH-SACH-LOI.md), [rollback policy](THIET-KE-CANH-BAO-VA-PHUC-HOI-CHINH-SACH.md) |

Luồng lõi: M03 phát bằng chứng hợp lệ → M04 claim idempotency → ghi history → tính grade/SRS bằng policy snapshot → commit state và history → tạo snapshot queue/tín hiệu downstream. Replay trả durable result cũ; out-of-order không được ghi đè state mới hơn.

## 4. Bàn giao liên module

| Consumer | Đầu vào nhận từ M04 | Contract chính | Điều consumer phải giữ |
|---|---|---|---|
| M03 | Queue snapshot tối đa 30 mục, token, reservation 15 phút, thứ tự/lý do, backlog flag | `M04-REVIEW-QUEUE-HANDOFF-1.0` | Replay cùng token không đổi danh sách; mục recalled và mục đang reserved không được tạo phiên trùng |
| M05 | Consumer requirement cho kết quả phát âm đủ điều kiện và disposition `PROFILE_ONLY` | `M05-PRONUNCIATION-PROGRESS-HANDOFF-1.1`, `M04-PRONUNCIATION-IDEMPOTENCY-1.1` | Chỉ publish normalized completed result qua durable outbox consumer-neutral; không gọi trực tiếp M04, không phát technical failure thành grade 0 |
| M09 | `UserProgressPublicSummaryEvent`: mastered count và streak tổng hợp | `M04-DATA-EXPORT-M09-M11-1.0` | Không nhận review log, danh sách nghĩa hoặc chi tiết hành vi cá nhân |
| M10 | Schedule snapshot, due/overdue count, next due UTC và cancel signal | `M04-REVIEW-SCHEDULE-CHANGED-SIGNAL-1.0`, `M04-REVIEW-REMINDER-HANDOFF-M10-1.0`, `M04-STALE-SCHEDULE-SIGNAL-HANDLING-1.0` | M10 sở hữu consent/channel/quiet hours; drop snapshot cũ và hủy phantom reminder khi due = 0 |
| M11 | Policy catalog/version, validation/simulation, health metrics, rollback alert và audit query | `M04-POLICY-PARAMETER-CATALOG-1.0`, `M04-POLICY-QUALITY-METRICS-1.0`, `M04-POLICY-ALERT-ROLLBACK-ENGINE-1.0`, `M04-DATA-EXPORT-M09-M11-1.0` | Quyền tối thiểu, immutable version/audit, không coi dashboard hoặc config presence là runtime evidence |

## 5. Trạng thái implementation và giới hạn phát hành

Đã có bằng chứng local:

- grading/SRS, fallback config, initial recall, history, replay và concurrency;
- decision policy deterministic cho queue handoff, schedule signal và policy recovery;
- pronunciation evidence/profile/inbox/quarantine với guard không đổi memory/SRS;
- suite `M04CrossFunctional`: 82 unit + 19 integration; full regression: 412 unit + 47 integration.

Chưa được tuyên bố đã chạy distributed/staging/live:

- Redis reservation và active schedule snapshot;
- M03/M09/M10 outbox, message bus, scheduler và end-to-end delivery;
- M11 policy approval/simulation/alert adapter và operational audit;
- provider/live release liên quan phát âm.

Các phần trên là contract đầu vào đầy đủ để module nhận triển khai, nhưng chỉ được nâng trạng thái runtime khi có adapter, contract test xuyên transport và staging/live trace tương ứng. `C0-T002` vẫn là release/runtime gate, không bị đóng bởi bộ test local M04.

## 6. Checklist tiếp nhận

- M03/M05/M09/M10/M11 dùng đúng Contract ID và schema version, không sao chép ví dụ cũ thành source of truth.
- Mọi consumer có idempotency, out-of-order rule, UTC và failure behavior trước khi bật transport.
- Không payload nào chứa credential, raw provider payload, audio, PII thừa hoặc review history ngoài purpose được duyệt.
- Thay đổi policy/contract tạo version mới; không sửa history hoặc reinterpret cohort cũ âm thầm.
- Bằng chứng local không được ghi nhãn staging/live evidence.

## 7. Lịch sử

| Ngày | Phiên bản | Thay đổi |
|---|---|---|
| 2026-08-26 | 1.0 | Hợp nhất 25 quyết định, công thức, contract liên module, bằng chứng local và giới hạn phát hành M04 |

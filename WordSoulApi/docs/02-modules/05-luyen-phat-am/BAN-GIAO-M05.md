# Gói bàn giao module M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-HANDOFF-1.0` |
| Task | `M05-T043` |
| Baseline nghiệm thu | `M05-CROSS-FUNCTIONAL-ACCEPTANCE-1.0` |
| Bên nhận | M04, M06, M07, M11, M12 |
| Phiên bản | 1.0 — 2026-08-28 |

## 1. Baseline được bàn giao

M05 đã có vertical slice local cho learner web + API bằng fake provider: chọn từ đủ điều kiện, audio mẫu có provenance, consent, recorder/audio guard, assessment provider-neutral, kết quả/feedback chuẩn hóa, idempotency/quota, lịch sử/stats/trend, quyền hỗ trợ có grant, withdrawal cancellation và metric low-cardinality.

Các giới hạn vẫn giữ nguyên:

- `C0-T002` chặn provider thật, staging và live; local test không thay thế execution trace.
- Không lưu raw audio hoặc raw provider payload; không có S3/object/presigned URL cho learner voice.
- Assessment không cấp XP, sửa SRS, quest hoặc achievement trực tiếp.
- Durable outbox/inbox M04/M06/M07, account-erasure worker M01 và distributed alert/exporter M11/M12 chưa phải runtime đã bật.

## 2. Truy vết 24 quyết định M05

| Quyết định | Kết luận hiện hành | Contract/implementation chứng minh | Release gap còn lại |
|---|---|---|---|
| `M05-D001` | en-US/en-GB; mỗi attempt gắn đúng variant | M05-T006–T008, D-439/D-441 | Chất lượng provider thật theo accent |
| `M05-D002` | Chọn accent trước lượt/theo phiên; chưa lưu preferred accent hồ sơ | D-441, learner accent selector | Contract settings M01 nếu cần lưu mặc định |
| `M05-D003` | Chỉ content có quyền/scope; từ chưa học không tạo memory progress | M05-T002–T005, D-384/D-438 | Durable M04 handoff vẫn tắt |
| `M05-D004` | Priority versioned, giải thích được, có cooldown | M05-T003, D-385 | Hiệu chuẩn production |
| `M05-D005` | Zero durable raw-audio persistence | M05-T038, D-393, EF schema invariant | Vendor retention evidence |
| `M05-D006` | Không lưu raw provider payload | M05-T018/T038, D-393 | Vendor diagnostics phải giữ nguyên ranh giới |
| `M05-D007` | Buffer thả sau request; normalized history theo account lifecycle | M05-T038/T039, D-393/D-394 | M01 erasure worker/receipt |
| `M05-D008` | Policy/version/cohort tách biệt; fairness fail closed | M05-T021/T025/T032, D-415/D-419/D-429 | Cohort thật tối thiểu 100 cặp |
| `M05-D009` | Component/phoneme policy thắng overall khi mâu thuẫn | M05-T021/T024, D-415/D-418 | Calibration provider thật |
| `M05-D010` | 10 scored attempts/user+vocabulary/UTC day | M05-T028, repository quota tests | Distributed quota nếu scale-out |
| `M05-D011` | Replay/reference anomaly chỉ tạo quality rejection, không kết luận gian lận | M05-T015/T020/T034 | Detector/calibration L4 |
| `M05-D012` | Tối đa hai âm yếu đáng tin cậy | M05-T023, D-417 | Forced-alignment evidence cho thêm từ |
| `M05-D013` | Near-miss chỉ cập nhật pronunciation profile | M05-T035, D-431/D-434 | Durable outbox/inbox M04 |
| `M05-D014` | Sai phát âm không giảm memory/SRS | M05-T035 + M04 regressions, D-434 | Transport vẫn phải giữ `PROFILE_ONLY` |
| `M05-D015` | M05 phát normalized result; M07 tự quyết định progress | M05-T036, D-442 | M07 inbox/consumer runtime |
| `M05-D016` | M06 sở hữu first-pass entitlement/ledger | M05-T037, D-443 | M06 consumer/outcome projection |
| `M05-D017` | Streak MASTERED toàn cục, một nghĩa/ngày, versioned | M05-T029 persistence tests | Schema event streak nếu bật reward theo streak |
| `M05-D018` | Không provider retry ngầm; network replay cùng ID, technical failure dùng lượt mới | M05-T019/T027, idempotency tests | Retry/circuit distributed M12 |
| `M05-D019` | Pause assessment, giữ nghe mẫu/tự luyện, không fallback score | M05-T041, D-445 | Distributed evaluator/canary |
| `M05-D020` | Minor cần guardian/legal consent trước egress | M05-T009/T038, D-391/D-393 | M01 guardian evidence; chưa có thì live fail closed |
| `M05-D021` | Hỗ trợ chỉ đọc normalized/redacted với permission+grant+audit | M05-T033, D-430 | M11 support UI/runtime integration |
| `M05-D022` | Trend ngắt segment khi accent/policy/provider version đổi | M05-T032, D-429 | Equivalence study trước nối segment |
| `M05-D023` | 50 scored/user/UTC day và 10/user+vocabulary/day; cost thiếu receipt là unknown | M05-T028/T040, D-444 | Billing receipt/pricing/exporter |
| `M05-D024` | Xóa lịch sử normalized theo workflow xác nhận/idempotent | M05-T039, D-394 | M01 worker, deadline và receipt runtime |

## 3. Gói đầu vào cho module nhận

| Bên nhận | Đầu vào M05 bàn giao | Ownership bắt buộc của bên nhận | Trạng thái |
|---|---|---|---|
| M04 | `PronunciationResultReleasedV1`, event/key/digest, score/classification/accent/policy/provider version | Inbox/evidence/profile `PROFILE_ONLY`; cấm memory/SRS mutation | Consumer/persistence regression có; transport tắt |
| M06 | Cùng result event; không amount/package/balance; reward outcome contract hai chiều | Entitlement unique, effective-time policy, ledger và `PronunciationRewardOutcomeV1` | Contract chốt; consumer/outcome runtime chưa có |
| M07 | Cùng result event kể cả điểm dưới quest threshold | Inbox, business day, threshold snapshot, anti-grind, progress/DLQ | Catalog/contract chốt; consumer runtime chưa có |
| M11 | 13 metric/cause taxonomy, 11 alert, pause/recovery state, permission/grant/audit và redaction rules | Exporter/dashboard, alert evaluation/incident, kill switch, support UI với least privilege | In-process metrics/force-pause có; distributed ops chưa có |
| M12 | Provider-neutral request/result, 3s timeout, confidence/quality failure, memory-only audio, consent, quota và provider feature gate | Adapter/format adaptation, provider credential, vendor terms, circuit/bulkhead, billing receipt và external data-flow evidence | Fake provider local có; provider thật bị C0-T002 chặn |

Payload bàn giao liên module không chứa audio/URI audio, reference snapshot, fingerprint, phoneme/provider raw payload, IP, device, secret, pet hoặc reward amount.

## 4. Thứ tự kích hoạt runtime sau bàn giao

1. Hoàn tất M01 guardian/erasure runtime và M12 vendor/secret/retention evidence.
2. Triển khai atomic M05 outbox cho event đã chốt; mỗi consumer dùng inbox/digest riêng.
3. Chạy contract, concurrency, crash/replay và reconciliation tests M04/M06/M07; không nối tạm bằng direct service call.
4. Kết nối M11 exporter/alert/incident và M12 circuit/billing source; chạy device/provider/fairness `L4`.
5. Chỉ sau `C0-T002` và quyết định phát hành riêng mới bật provider/reward/quest bằng feature flag độc lập.

## 5. Chỉ mục kiểm chứng

- [Bộ nghiệm thu xuyên chức năng M05](BO-NGHIEM-THU-XUYEN-CHUC-NANG-M05.md)
- [Bàn giao M05 → M04](BAN-GIAO-TAC-DONG-SANG-M04.md)
- [Bàn giao M05 → M06](BAN-GIAO-THUONG-SANG-M06.md)
- [Bàn giao M05 → M07](BAN-GIAO-MUC-TIEU-SANG-M07.md)
- [Chỉ số chất lượng/độ trễ/chi phí](XAC-DINH-CHI-SO-CHAT-LUONG-DO-TRE-VA-CHI-PHI.md)
- [Cảnh báo và suy giảm](THIET-KE-CANH-BAO-VA-SUY-GIAM-CHUC-NANG.md)
- [Vòng đời dữ liệu giọng nói](LAP-BAN-DO-VONG-DOI-DU-LIEU-GIONG-NOI.md)

Gói bàn giao hoàn chỉnh ở mức contract + local implementation. Từ “hoàn chỉnh” không đồng nghĩa transport, provider thật, staging hoặc live đã hoạt động.

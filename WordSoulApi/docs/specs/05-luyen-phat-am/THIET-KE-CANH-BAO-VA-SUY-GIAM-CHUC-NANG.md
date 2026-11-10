# Cảnh báo và suy giảm chức năng phát âm M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-ALERT-DEGRADATION-1.0` |
| Task | M05-T041 |
| Đầu vào | `M05-FAIRNESS-EVALUATION-CRITERIA-1.0` (D-419), `M05-QUALITY-LATENCY-COST-METRICS-1.0` (D-444), `M11-ALERT-ESCALATION-1.0`, `M12-FAIL-1.0` |
| Phạm vi | Alert catalog, owner/timer/escalation, state machine tạm dừng assessment, hành vi learner và recovery gate |
| Phiên bản | 1.0 — 2026-08-28 |

## 1. Invariant suy giảm an toàn

- Assessment có thể bị tắt độc lập; danh sách luyện, nghe mẫu, slow playback và tự ghi/nghe lại vẫn dùng được.
- Khi assessment tắt hoặc provider lỗi, hệ thống trả technical-unavailable rõ ràng. Cấm tạo score `0`, `Wrong`, classification, streak, SRS, XP, quest, achievement hoặc “điểm fallback”.
- Không dùng Web Speech API/client heuristic làm nguồn điểm thay thế. Client-side self-practice chỉ là trải nghiệm không chấm.
- Không tự nới score/confidence/fairness threshold để làm metric xanh. Thay đổi policy cần version/quyết định riêng và không hồi tố.
- Alert delivery lỗi không được làm chậm request học; incident source giữ trạng thái `pending/unknown` và retry qua M11.
- Tự động phục hồi cần probe và cửa sổ ổn định; một request thành công không đủ đóng incident hoặc mở toàn bộ traffic.

## 2. Trạng thái năng lực assessment

| State | Cho gọi provider | Hành vi learner | Điều kiện chuyển |
|---|---:|---|---|
| `HEALTHY` | Có, theo quota/release gate | Chấm bình thường | Metric fresh, threshold đạt |
| `OBSERVE` | Có | Chấm bình thường; operator theo dõi | Warning threshold một cửa sổ |
| `DEGRADED` | Có giới hạn/canary | Có thể retry; không side effect từ lỗi | P2 hoặc critical threshold một cửa sổ; giảm concurrency, không tăng retry |
| `PAUSED` | Không | Vẫn nghe mẫu/tự luyện; upload nhận `PRONUNCIATION_UNAVAILABLE` | P1, budget 100%, security/consent evidence mất, telemetry critical stale, hoặc P2 hai cửa sổ liên tiếp |
| `PROBING` | Chỉ synthetic/controlled probes, không user score | Learner vẫn ở paused | Break duration hết và owner cho phép probe |
| `RECOVERING` | Canary tối đa 5% eligible traffic | Kết quả hợp lệ mới được phát; failure vẫn technical | 3 probe liên tiếp đạt + 2 cửa sổ 5m dưới warning |

`RECOVERING → HEALTHY` cần owner resolve incident và 15 phút ổn định. Bất kỳ critical failure nào đưa về `PAUSED`. Force-pause luôn thắng auto-recovery. Provider live vẫn bị C0-T002 chặn dù state local là healthy.

## 3. Alert catalog và trách nhiệm

| Alert ID | Trigger từ D-444 | Severity | Owner đầu tiên | Detect/dispatch | Ack/escalation | Auto action |
|---|---|---|---|---|---|---|
| `M05_PROVIDER_ERROR_CRITICAL` | system error >=10%, n>=20/5m | P2 | M05 service owner | <=1m / <=5m | Ack 30m; quá hạn lên engineering lead | Hai cửa sổ liên tiếp → `PAUSED` |
| `M05_PROVIDER_TIMEOUT_CRITICAL` | timeout >=5%, n>=20/5m hoặc hard timeout breach | P2 | M12 integration owner | <=1m / <=5m | Ack 30m; phối hợp M05 | Hai cửa sổ liên tiếp → `PAUSED` |
| `M05_PROVIDER_LATENCY_HIGH` | p95 >2.0s warning; >2.8s critical | P3/P2 | M12 integration owner | <=1m / 1h hoặc 5m | P2 ack 30m | `OBSERVE`; critical lặp → `DEGRADED` |
| `M05_VALID_YIELD_LOW` | valid yield <80%, n>=50/15m | P3 | M05 product/quality owner | <=15m / 1h digest | Review trong ngày | Không auto-pause nếu nguyên nhân input |
| `M05_INPUT_QUALITY_SPIKE` | input reject >35%, n>=50/15m | P3 | M05 UX/content owner | <=15m / 1h | Review trong ngày | Giữ assessment; cải thiện hướng dẫn/recorder qua release riêng |
| `M05_POLICY_REJECT_CRITICAL` | policy reject >10%, n>=50/15m | P2 | M05 model-quality owner | <=15m / <=5m | Ack 30m | `DEGRADED`; pause cohort/provider nếu lặp |
| `M05_FAIRNESS_ANOMALY` | fairness evaluator `Fail` theo D-419 | P2 | M05 quality + privacy owner | Theo batch / <=5m | Ack 30m; review dataset | Pause provider/cohort phát hành; cấm auto chỉnh điểm |
| `M05_COST_BUDGET_WARN` | forecast/actual >=80% | P3 | M12 cost owner | Daily / <=1h | Finance review | `OBSERVE`; không đổi điểm |
| `M05_COST_BUDGET_EXHAUSTED` | >=100% hoặc vendor quota exhausted | P1 | M12 cost owner + M05 owner | <=1m / <=60s | Ack 15m; M11 level-2 | `PAUSED` ngay |
| `M05_TELEMETRY_UNKNOWN` | critical source/coverage stale >2 F0 windows | P2 | M11 observability owner | <=2m / <=5m | Ack 30m | Live provider fail-closed `PAUSED`; fake local tách riêng |
| `M05_PROVIDER_SECURITY_HOLD` | credential/retention/consent evidence invalid | P1 | Security/privacy owner | Ngay / <=60s | Ack 15m | Force `PAUSED`, rotate/revoke; không auto-recover |

M11 dedupe theo `alertId + provider + environment + metricVersion` trong 15 phút. Payload chỉ có incident ID, state, threshold version, numerator/denominator/percentile, provider alias và timestamps; không có PII/audio/reference/error text.

## 4. Hành vi API và learner

| Năng lực | `PAUSED` | Không được làm |
|---|---|---|
| Practice list / eligible word | Vẫn trả dữ liệu đã duyệt | Không ẩn toàn bộ bài học |
| Model audio 1.0x/0.75x | Vẫn phát và ghi telemetry playback riêng | Không yêu cầu voice consent/provider assessment |
| Recorder local / replay | Có thể dùng nếu consent/micro hợp lệ; blob vẫn memory-only | Không tự upload nền hoặc giữ blob sau phiên |
| Assessment upload | Từ chối trước reserve/provider với 503 `PRONUNCIATION_UNAVAILABLE` | Không ghi attempt giả hay tiêu quota |
| History/stats | Vẫn đọc dữ liệu cũ, gắn policy/provider version | Không chèn điểm 0 để lấp khoảng trống |
| Reward/progress/quest | Không có event mới từ request bị pause/lỗi | Không cấp bù hoặc reset streak |

Runtime hiện có `Pronunciation:Enabled=false` làm force-pause ở API trước reserve/provider. `RecordModelPlaybackAsync` độc lập nên nghe mẫu vẫn hoạt động; unit regression khóa hành vi này. Learner proactive banner/capability-status endpoint và distributed state chưa có.

## 5. Recovery và bằng chứng

1. Owner ghi nguyên nhân, phạm vi, threshold version và remediation vào incident M11.
2. Xác nhận metric source fresh, billing/consent/security evidence còn hiệu lực và không có residue/outbox ambiguity.
3. Chạy probe không chứa PII/raw audio người dùng; dùng fixture được phép và tách khỏi learning stats/cost report production nếu synthetic.
4. Ba probe liên tiếp đạt mới vào `RECOVERING`; canary tối đa 5%, không tăng retries.
5. Hai cửa sổ 5 phút dưới warning và không fairness/security violation mới đề nghị resolve.
6. Owner resolve, ghi recovery timestamp và theo dõi 15 phút; fail quay lại `PAUSED` bằng cùng incident correlation.

## 6. Gate và case nghiệm thu

| Gate | Điều kiện đạt |
|---|---|
| `ADG-G01` | Mọi alert có trigger/version/severity/owner/detect/dispatch/ack/escalation/action |
| `ADG-G02` | Pause chặn trước reserve/provider nhưng không chặn practice list/model playback |
| `ADG-G03` | Paused/degraded/system failure không tạo score/outcome/side effect/quota consumption |
| `ADG-G04` | Input-quality spike không tự pause hoặc bị gọi là lỗi hệ thống |
| `ADG-G05` | Security/budget/telemetry critical fail-closed; không dùng client score fallback |
| `ADG-G06` | Recovery cần probe/canary/stable windows và owner resolve; force-pause không auto-clear |

| Case | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `ADG41-01` | Force-pause rồi gọi assessment | 503 unavailable; provider/reservation không được gọi |
| `ADG41-02` | Force-pause rồi nghe mẫu | Playback thành công; không attempt/quota/provider call |
| `ADG41-03` | Provider lỗi hai critical windows | Alert P2 dedupe; state `PAUSED`; không score giả |
| `ADG41-04` | Input reject 40% nhưng system error thấp | P3 UX alert; không auto-pause |
| `ADG41-05` | Billing source mất | Cost unknown/partial; telemetry alert, không hiển thị $0 |
| `ADG41-06` | Budget đạt 100% | P1 trong 60s và force pause assessment |
| `ADG41-07` | Một probe thành công sau pause | Vẫn `PROBING`, chưa mở user traffic |
| `ADG41-08` | Recovery canary phát sinh critical failure | Trở lại `PAUSED`, giữ cùng incident correlation |
| `ADG41-09` | Web Speech API khả dụng khi cloud pause | Chỉ self-practice; cấm tạo score hoặc learning event |
| `ADG41-10` | Alert sink lỗi | Assessment path không chờ; incident delivery pending/unknown được retry |

## 7. Hiện trạng và giới hạn

- Đã có force-pause API và regression bảo đảm model playback vẫn dùng được, provider/reservation không chạy và không có fake result.
- Đã có metric source local từ T040; chưa có exporter, alert evaluator, incident dispatcher, distributed circuit state hay capability-status endpoint.
- M11 alert engine và M12 budget/circuit runtime còn thiếu; vì vậy auto-transition/dispatch/recovery là release gate, không được mô tả như bằng chứng live.

## 8. Lịch sử

| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-28 | 1.0 | Chốt alert ownership/timers, degradation state, learner behavior và recovery gate | WSA-7K2 |

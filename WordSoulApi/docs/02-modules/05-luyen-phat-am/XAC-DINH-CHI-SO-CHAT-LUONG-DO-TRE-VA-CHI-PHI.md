# Chỉ số chất lượng, độ trễ và chi phí phát âm M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-QUALITY-LATENCY-COST-METRICS-1.0` |
| Task | M05-T040 |
| Đầu vào | `M05-PROVIDER-LATENCY-FAILURE-HANDLER-1.0` (D-413), `M05-UNRELIABLE-RESULT-DETECTION-1.0` (D-414), quota M05-T028, `M11-METRIC-DICT-1.0`, `M12-USAGE-COST-BUDGET-TRACKING-1.0` |
| Phạm vi | Công thức, nguồn, cửa sổ, dimension, ngưỡng và trạng thái dữ liệu cho chất lượng đầu vào, lỗi hệ thống, latency, usage và chi phí assessment |
| Phiên bản | 1.0 — 2026-08-28 |

## 1. Nguyên tắc

- Metric là tín hiệu vận hành, không phải business truth và không tự sửa điểm người học.
- `user_actionable_input`, `policy_rejected`, `system`, `cancelled` và `quota_control` là các cause class khác nhau. Không gọi đầu vào không đạt là “lỗi người dùng”.
- Retry cùng `AudioAttemptId` không tăng attempt denominator; mỗi provider invocation thực sự vẫn tăng call/usage/cost để nhìn thấy retry amplification.
- `0`, `noData`, `unknown`, `partial` và `stale` khác nhau. Thiếu billing receipt/pricing không được ghi chi phí bằng `0`.
- Mọi time/window dùng UTC. Metric không mang user ID, vocabulary ID, attempt ID, reference text, IP, thiết bị, audio, transcript hoặc free-text error.
- So sánh provider chỉ hợp lệ khi cùng accent, assessment policy, eligibility và pricing version; cohort không tương thích phải tách.

## 2. Taxonomy outcome và cause

| Cause class | Ví dụ | System error? | Valid attempt? | Tính quota? |
|---|---|---:|---:|---:|
| `valid` | Attempt `Completed`, score/provider result hợp lệ | Không | Có | Có sau khi hoàn tất |
| `user_actionable_input` | silence, too quiet, clipping, excessive noise, truncated | Không | Không | Không |
| `policy_rejected` | confidence dưới policy, word mismatch, kết quả chưa đủ tin cậy | Không | Không | Không |
| `system` | timeout, unavailable, 5xx, malformed provider result, persistence failure | Có | Không | Không |
| `cancelled` | request disconnect, consent withdrawal | Không | Không | Không |
| `quota_control` | 429 trước provider | Không | Không | Không; ghi riêng demand bị chặn |

Lỗi format/MIME/magic-byte/size/duration bị chặn trước provider thuộc `user_actionable_input`. Authentication, authorization, consent và vocabulary ownership bị từ chối là security/policy boundary, không nằm trong quality denominator.

## 3. Metric catalog

Ký hiệu cửa sổ `[start, end)`. Distinct attempt dùng server-owned `(UserId, AudioAttemptId)` ở source nhưng không xuất user ID thành label.

| Metric ID v1 | Công thức chính xác | Cửa sổ / freshness | Dimension allowlist | Ngưỡng ban đầu |
|---|---|---|---|---|
| `M05-ATTEMPT-VALID-YIELD-1` | `distinct completed valid attempts / distinct reserved terminal attempts`; loại cancelled, processing chưa hết reservation và exact replay | Sliding 15m + tumbling 1h; F1 <= 15m | environment, accent, policy, provider/version | Theo dõi < 80%; nghiêm trọng < 65%, denominator >= 50 |
| `M05-INPUT-REJECT-RATE-1` | `distinct terminal attempts cause=user_actionable_input / distinct reserved terminal attempts excluding cancelled/system` | 15m/1h; F1 | environment, normalized quality flag, media family | Theo dõi > 20%; nghiêm trọng > 35%, denominator >= 50 |
| `M05-POLICY-REJECT-RATE-1` | `distinct policy_rejected attempts / distinct provider responses eligible for reliability evaluation` | 15m/1h + daily; F1/F3 | accent, assessment policy, provider/version, reason allowlist | Theo dõi > 5%; nghiêm trọng > 10%, denominator >= 50 |
| `M05-SYSTEM-ERROR-RATE-1` | `distinct terminal attempts cause=system / distinct provider-invoked terminal attempts excluding cancelled` | Sliding 5m/15m; F0 <= 1m | environment, provider/version, error code allowlist | Theo dõi >= 5%; nghiêm trọng >= 10%, denominator >= 20 |
| `M05-PROVIDER-TIMEOUT-RATE-1` | `provider calls outcome=timeout / all provider calls excluding caller/consent cancellation` | Sliding 5m; F0 | environment, provider/version | Theo dõi >= 2%; nghiêm trọng >= 5%, calls >= 20 |
| `M05-PROVIDER-LATENCY-1` | p50/p95/p99 của `providerCallEnd - providerCallStart`; tách outcome, không trộn cancelled | Sliding 5m + 1h; F0/F1 | environment, provider/version, outcome | p95 theo dõi > 2.0s; nghiêm trọng > 2.8s; hard timeout 3.0s |
| `M05-E2E-LATENCY-1` | p50/p95/p99 của `responseEnd - requestAccepted`, gồm validate/reserve/provider/persist; HTTP reject tách outcome | Sliding 5m + 1h; F0/F1 | environment, terminal outcome | p95 theo dõi > 3.0s; nghiêm trọng > 4.0s, requests >= 20 |
| `M05-CALL-AMPLIFICATION-1` | `provider call count / distinct provider-invoked AudioAttemptId`; 1.0 khi không retry | 1h/daily; F2 | provider/version, retry policy | Theo dõi > 1.10; nghiêm trọng > giới hạn retry policy |
| `M05-SUBMITTED-AUDIO-SECONDS-1` | Tổng duration giây đã gửi provider; không suy là billed usage | 1h/daily/monthly; F2/F3 | environment, provider/version, outcome | Forecast tháng >= 80% quota theo dõi; >= 100% nghiêm trọng |
| `M05-BILLED-COST-USD-1` | Tổng `billedUsd` từ provider usage receipt, dedupe bởi provider request/receipt ID; bind pricing version | Daily/monthly; F3 | provider/version, pricing version, environment | 80% monthly budget theo dõi; 100% nghiêm trọng/kill gate |
| `M05-COST-PER-VALID-ATTEMPT-1` | `sum billedUsd for all calls in cohort / distinct completed valid attempts`; numerator gồm retry, system và rejected calls vì chúng vẫn tiêu tiền | Daily + rolling 7d/monthly; F3 | provider/version, pricing version, accent, policy | Theo dõi khi > `TargetUsdPerValidAttempt` versioned trong 2 daily windows; nghiêm trọng khi monthly forecast >= 100% budget |
| `M05-COST-COVERAGE-1` | `provider calls có usage receipt + pricing version / all billable provider calls` | Daily; F3 | provider/version | < 99% => cost metric `partial`; denominator 0 => `noData` |
| `M05-QUOTA-BLOCK-RATE-1` | `distinct request bị 429 / distinct eligible upload demand`; replay cùng ID count một | 1h/daily; F2 | quota policy, scope (`USER_DAILY`/`VOCABULARY_DAILY`) | Theo dõi > 10%; không phân loại system failure |

Ngưỡng ban đầu là guardrail vận hành, không phải bằng chứng provider/fairness. Sau staging phải hiệu chỉnh bằng baseline tối thiểu 7 ngày; đổi công thức hoặc ngưỡng tạo metric/threshold version mới, không viết lại lịch sử.

## 4. Nguồn runtime và mapping

| Instrument/source | Dữ liệu | Metric nhận | Hiện trạng |
|---|---|---|---|
| `wordsoul.pronunciation.provider.calls` counter | provider/version/outcome | call count, timeout rate, amplification | Đã emit local |
| `wordsoul.pronunciation.provider.duration` histogram ms | provider/version/outcome | provider latency | Đã emit local |
| `wordsoul.pronunciation.provider.audio` counter seconds | provider/version/outcome | submitted audio seconds | Đã emit local; không gọi là billed usage |
| `wordsoul.pronunciation.attempts` counter | provider/version/policy/outcome/cause class | valid yield, input/system/policy rates | Đã emit cho reserved terminal attempts |
| `PronunciationAttempt` projection | status/failure/quality/policy/provider/time | reconcile và daily aggregate | Có; không chứa raw audio/provider payload |
| API request telemetry | accepted/end/status/boundary reject | E2E latency và pre-reservation input/quota demand | Chưa có M05-specific instrument |
| M12 provider usage receipt + pricing snapshot | billed units/USD/request identity | billed cost, cost/valid, coverage | Chưa có; live provider vẫn khóa bởi C0-T002 |

Exporter/dashboard không được suy `no listener` thành `0`. Runtime meter là non-blocking signal; nếu exporter lỗi, assessment vẫn chạy và dashboard chuyển `unknown/partial` theo M11.

## 5. Aggregation, quality và privacy

- Cardinality labels chỉ dùng allowlist trong catalog. Failure exception type/free text phải map sang mã hữu hạn trước khi emit.
- Dashboard giữ numerator, denominator, percentile sample count, `asOf`, `dataThrough`, metric version và source coverage.
- Duplicate attempt/replay dedupe trong aggregate; provider call retry không dedupe khỏi usage/cost.
- Processing reservation hết hạn không thành valid/failure cho đến khi reconciler đưa về terminal; nếu coverage thiếu, result là `partial`.
- Environment `Development/Test` tách khỏi staging/production; fake-provider cost không đi vào financial metric.
- Cohort học thuật hoặc fairness có mẫu nhỏ phải theo k-anonymity M11; operational provider health không cần user cohort và không được drill-down user.

## 6. Gate và case nghiệm thu

| Gate | Điều kiện đạt |
|---|---|
| `MLC-G01` | Mọi metric có ID/version, exact formula, source, window, dimensions, freshness và threshold |
| `MLC-G02` | User-actionable input, policy rejection, system, cancellation và quota không bị trộn |
| `MLC-G03` | Retry cùng attempt không tăng attempt denominator nhưng mọi provider call vẫn tính usage/cost |
| `MLC-G04` | Cost thiếu receipt/pricing là partial/unknown, không phải 0/free |
| `MLC-G05` | Không có PII/raw audio/reference/attempt ID ở metric label |
| `MLC-G06` | Local meter emit provider call/latency/audio seconds và terminal attempt outcome; metric failure không chặn business flow |

| Case | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `MLC40-01` | Provider timeout | Tăng system error + timeout call; không tăng valid/input error |
| `MLC40-02` | Audio excessive noise | Tăng user-actionable input; không tăng system error |
| `MLC40-03` | Consent withdrawal giữa provider call | Provider call outcome cancelled, attempt cause cancelled; loại khỏi error/valid denominator |
| `MLC40-04` | Exact replay result | Không tăng attempt/provider usage lần hai |
| `MLC40-05` | Một attempt gọi provider hai lần theo retry policy | Attempt denominator một, provider usage/cost hai, amplification = 2 |
| `MLC40-06` | 20 calls, 2 technical failures | System error rate 10%, chạm ngưỡng nghiêm trọng |
| `MLC40-07` | Có cost cho 99/100 billable calls | Cost coverage 99%, metric fresh nếu các quality check khác đạt |
| `MLC40-08` | Không có billing receipt | Cost `unknown/partial`; cấm hiển thị `$0` |
| `MLC40-09` | Meter tags chứa user/attempt/reference | Test/schema guard từ chối |
| `MLC40-10` | Fake provider local | Có latency/quality telemetry môi trường test; loại khỏi production financial report |

## 7. Hiện trạng và giới hạn

- Runtime đã emit bốn instrument bằng `System.Diagnostics.Metrics`; unit test khóa tên instrument và cấm label định danh.
- Default provider timeout đã đồng bộ 3 giây với D-413. Circuit breaker/exporter/dashboard chưa được bật; M05-T041 tiếp nhận alert và degradation.
- Pre-reservation boundary reject và E2E latency chưa có instrument riêng.
- Billing receipt, pricing snapshot và monthly speech budget runtime chưa tồn tại. `M05-BILLED-COST-USD-1` và cost/valid giữ `unavailable`, không giả lập bằng giá Azure hay fake provider.

## 8. Lịch sử

| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-28 | 1.0 | Chốt catalog quality/latency/cost, cause taxonomy, threshold và runtime meters cardinality thấp | WSA-7K2 |

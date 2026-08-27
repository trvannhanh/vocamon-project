# Bàn giao mục tiêu phát âm sang M07

Contract `M05-PRONUNCIATION-QUEST-HANDOFF-1.0` áp dụng cho `M05-T036` và mở rộng catalog nguồn M07 bằng kết quả phát âm đã phát hành.

## Ownership và sự kiện duy nhất

- M05 sở hữu lần thử, chấm điểm, classification và quyết định kết quả có đủ điều kiện phát hành theo M05-T034.
- Một `AudioAttemptId` chỉ tạo tối đa một `PronunciationResultReleasedV1`. Event này trung lập theo consumer và được fan-out cho M04, M07 hoặc consumer được cấp phép khác; M05 không tạo bản sao riêng cho từng module.
- `DeduplicationKey` chuẩn là `m05:pronunciation-result:{AudioAttemptId:D}:v1`. Consumer identity không nằm trong key của producer.
- M05 không gọi `IDailyQuestService`, không chọn quest, không tăng tiến độ, không mở khóa achievement và không cấp thưởng.
- M07 sở hữu inbox, chu kỳ ngày, eligibility của quest, threshold, trần chống cày, progress và trạng thái hoàn thành.

## Điều kiện phát event

M05 áp dụng cùng publication gate của `M05-PRONUNCIATION-PROGRESS-HANDOFF-1.1`: chỉ attempt `Completed` có bộ điểm chuẩn hóa, classification, accent, policy và provider metadata hợp lệ mới có event.

M05 vẫn phát kết quả đủ điều kiện dù điểm thấp hơn ngưỡng quest. Technical failure, substandard audio không có điểm, timeout, confidence thấp, request hủy hoặc payload provider malformed tạo 0 event. M05 không biến các nhánh này thành điểm 0.

## Payload M07 được phép dùng

M07 chỉ dùng các trường sau từ envelope chung:

| Trường | Mục đích tại M07 |
|---|---|
| `EventId`, `AudioAttemptId`, `DeduplicationKey` | Inbox claim và chống đếm lặp |
| `UserId`, `VocabularyId` | Xác định owner và đơn vị luyện |
| `OccurredAtUtc` | Gắn chu kỳ ngày theo policy M07 |
| `PronunciationScore`, `Classification`, `ResultCode` | Đánh giá target theo snapshot quest |
| `TargetAccent` | Giải thích/cohort; không tự thay threshold |
| `AssessmentPolicyVersion`, `PublicationPolicyVersion` | Truy vết semantic của kết quả |
| `Provider`, `ProviderVersion` | Đối soát; không dùng làm credential |
| `EligibilityReasonCode` | Bắt buộc `ELIGIBLE_NORMALIZED_RESULT` |

Không chuyển audio, URI audio, reference snapshot, fingerprint, phoneme/provider payload, IP, thiết bị, pet hoặc dữ liệu thưởng.

## Quy tắc tính tiến độ tại M07

1. Validate schema/source/deduplication key và claim unique `(ConsumerId, EventId)` cùng `(ConsumerId, Source, AudioAttemptId, EventType)`.
2. Resolve quest snapshot thuộc business day của `OccurredAtUtc`; không dùng thời điểm nhận message để đổi ngày.
3. Áp policy M07. Baseline hiện hành cho quest phát âm là `PronunciationScore >= 80`; M07 có thể yêu cầu `MASTERED`/85 theo target snapshot mà không yêu cầu M05 phát event khác.
4. Mỗi event đủ điều kiện tăng tối đa một đơn vị trên mỗi quest phù hợp; clamp tại target và áp trần chống cày.
5. Ghi inbox/progress log/progress/state transition trong một transaction rồi mới acknowledge.

Kết quả dưới threshold vẫn được inbox ghi nhận với disposition `NOT_COUNTED_THRESHOLD`, không cộng tiến độ và không bị coi là lỗi delivery.

## Retry, DLQ và replay

- Publisher dùng at-least-once; retry giữ nguyên event ID, key, payload và digest.
- Exact duplicate trả ack thành công, không cộng tiến độ lần hai. Cùng identity nhưng digest khác bị quarantine `IDEMPOTENCY_CONFLICT`.
- Lỗi transient của M07 được retry bằng cùng message. Lỗi schema/payload permanent đi DLQ với reason code và metadata giới hạn; không lưu stack trace/raw payload có thể chứa dữ liệu nhạy cảm.
- Replay chỉ đọc message gốc từ durable outbox/DLQ, giữ nguyên identity. Không dựng event mới từ attempt hoặc từ log.
- Event đến muộn áp dụng grace-period/policy M07; không được chuyển sang ngày nhận để tạo tiến độ sai.

## Regression gates

- `PQH-G01`: một attempt phát hành đúng một event trung lập theo consumer; fan-out không tạo event ID mới.
- `PQH-G02`: M05 không gọi hoặc sửa repository/service M07.
- `PQH-G03`: ba delivery giống nhau chỉ tăng mỗi quest tối đa một lần.
- `PQH-G04`: điểm dưới threshold được xử lý thành công nhưng không tăng progress.
- `PQH-G05`: lỗi transient replay cùng identity; conflict/permanent error không mutation progress.
- `PQH-G06`: payload/log/DLQ không chứa audio, raw provider payload, fingerprint, secret hoặc reward data.

## Test cases cho implementation runtime

| Case | Kết quả bắt buộc |
|---|---|
| Attempt hợp lệ điểm 88 | Một event; M07 tự xác định quest phù hợp và cộng tối đa một đơn vị |
| Attempt hợp lệ điểm 79 | Event được ack với `NOT_COUNTED_THRESHOLD`; progress giữ nguyên |
| Technical failure/low confidence | Không có event và không có M07 mutation |
| Gửi cùng event ba lần | Một inbox claim/progress log; progress chỉ tăng một lần |
| Cùng attempt khác digest | Quarantine, không cộng progress |
| DB M07 lỗi tạm thời | Retry/replay cùng event ID và deduplication key |
| Event đến qua nửa đêm | Dùng `OccurredAtUtc` và late-arrival policy, không tính sang ngày nhận |
| Kiểm tra side effect | M05 không sửa quest/achievement/reward; M07 không sửa attempt |

## Trạng thái runtime

Contract và consumer-neutral deduplication key đã được chốt. Durable outbox producer và M07 inbox/consumer chưa được bật trong task thiết kế này; không được nối tạm bằng lời gọi trực tiếp `DailyQuestService`. Runtime chỉ bật sau khi producer, consumer và contract tests đạt cùng transport decision.

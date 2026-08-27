# Bàn giao tác động phát âm sang M04

Contract `M05-PRONUNCIATION-PROGRESS-HANDOFF-1.1` áp dụng cho `M05-T035`, là đầu vào của `M04-T028` và dùng envelope chung với M05-T036.

## Mục tiêu và ranh giới ownership

- M05 sở hữu lần thử, kết quả phát âm chuẩn hóa và quyết định kết quả có đủ điều kiện phát hành hay không.
- M05 chỉ ghi sự kiện vào outbox trong cùng transaction chốt kết quả; M05 không gọi service/repository M04 và không sửa `UserVocabularyProgress`, trạng thái nhớ, SRS, lịch ôn hoặc chỉ số M04.
- M04 sở hữu việc tiêu thụ, chống lặp, hồ sơ kỹ năng phát âm và lý do/chính sách tác động đã áp dụng.
- Lát này chỉ cho phép tác động `PROFILE_ONLY`. Phát âm không đổi `MemoryState`, `EasinessFactor`, `Interval`, `RepetitionCount`, `NextReviewTime` hoặc retention score.
- Bàn giao này không cấp XP, thưởng, quest hoặc achievement. Các consumer đó thuộc M05-T036/M05-T037.

## Điều kiện phát hành

M05 chỉ tạo `PronunciationResultReleasedV1` khi tất cả điều kiện sau đúng:

1. Lần thử ở trạng thái `Completed`, có `CompletedAtUtc` và có kết quả chuẩn hóa cuối cùng.
2. Điểm thành phần và điểm tổng nằm trong `[0, 100]`; classification thuộc catalog đã phiên bản hóa.
3. Có `TargetAccent`, assessment policy version, publication policy version, provider và provider version.
4. Kết quả đã qua gate của M05-T034 và có reason `ELIGIBLE_NORMALIZED_RESULT`.

Không phát sự kiện cho `Processing`, `TechnicalFailure`, request bị hủy, provider timeout/unavailable, payload malformed, confidence thấp hoặc kết quả thiếu trường bắt buộc. Việc không phát hành không được chuyển thành điểm 0 hay bằng chứng tiến độ.

## Envelope sự kiện

| Trường | Quy tắc |
|---|---|
| `EventId` | GUID bất biến, sinh đúng một lần và lưu trong outbox |
| `EventType` | `PronunciationResultReleasedV1` |
| `SchemaVersion` | `1.0` |
| `OccurredAtUtc` | Thời điểm kết quả được chốt, UTC |
| `Source` | `M05` |
| `AudioAttemptId` | Operation ID do client tạo và M05 đã xác minh idempotency |
| `DeduplicationKey` | `m05:pronunciation-result:{AudioAttemptId:D}:v1`; trung lập theo consumer để cùng event có thể fan-out |
| `UserId`, `VocabularyId` | Định danh server-side của owner và từ |
| `TargetAccent` | Biến thể đã dùng khi chấm |
| `AccuracyScore`, `FluencyScore`, `CompletenessScore`, `PronunciationScore` | Điểm chuẩn hóa cuối cùng |
| `Classification`, `ResultCode`, `ScoreCapReason` | Kết quả và lý do chuẩn hóa; cap reason có thể rỗng |
| `AssessmentPolicyVersion` | Phiên bản quy tắc chấm/phân loại |
| `PublicationPolicyVersion` | Phiên bản gate cho phép phát hành |
| `Provider`, `ProviderVersion` | Nhãn cohort; không chứa credential hay payload provider |
| `EligibilityReasonCode` | Luôn là `ELIGIBLE_NORMALIZED_RESULT` ở schema v1 |

Payload không chứa audio, URI audio, reference text snapshot, fingerprint, quality flags thô, phoneme JSON, provider payload, IP, thiết bị, pet hoặc dữ liệu thưởng.

## Outbox và retry phía M05

- Kết quả `Completed` và outbox message phải commit trong cùng database transaction. Không được commit kết quả rồi publish trực tiếp qua HTTP/message bus.
- Có unique constraint trên `AudioAttemptId`/`DeduplicationKey` cho event type này. Retry finalization không tạo event thứ hai.
- M04 và M07 dùng inbox/consumer ID độc lập; fan-out không làm M05 tạo thêm event ID hoặc payload riêng cho từng consumer.
- Publisher dùng at-least-once delivery. Mọi lần retry giữ nguyên `EventId`, `DeduplicationKey`, payload và payload digest; chỉ metadata delivery được thay đổi.
- Timeout hoặc outcome publish không rõ không được tạo event mới. Message giữ trạng thái pending/unknown để reconcile và gửi lại bản ghi cũ.
- Chỉ đánh dấu `PublishedAtUtc` sau acknowledgement của transport. Lỗi được lưu bằng mã kỹ thuật đã làm sạch, không lưu exception chứa secret hoặc payload.

## Consumer idempotent phía M04

M04 xử lý trong một transaction:

1. Xác minh schema, source, trường bắt buộc và digest.
2. Claim unique `(ConsumerId, EventId)` và unique `(Source, AudioAttemptId, EventType)`.
3. Append bằng chứng phát âm bất biến.
4. Cập nhật projection hồ sơ kỹ năng phát âm độc lập nếu event mới hơn theo `(OccurredAtUtc, EventId)`.
5. Ghi `ImpactDisposition`, `ImpactReasonCode` và `ImpactPolicyVersion`.
6. Commit rồi mới acknowledge message.

Duplicate chính xác trả success/ack mà không cập nhật profile lần hai. Cùng source attempt nhưng payload digest khác là `IDEMPOTENCY_CONFLICT`, bị quarantine và không sửa profile. Schema không hỗ trợ hoặc payload thiếu bị từ chối/DLQ và không được ghi là đã xử lý thành công.

## Tác động M04 v1

| Trường ghi bởi M04 | Giá trị/quy tắc |
|---|---|
| `ImpactDisposition` | `PROFILE_ONLY` |
| `ImpactReasonCode` | `PRONUNCIATION_EVIDENCE_RECORDED` |
| `ImpactPolicyVersion` | Phiên bản policy M04 đang áp dụng, không sao chép mù từ M05 |
| `SkillVariantKey` | `(TargetAccent, AssessmentPolicyVersion, Provider, ProviderVersion)` |
| `LastEvidenceAtUtc` | Chỉ tiến theo thứ tự `(OccurredAtUtc, EventId)` |

Kết quả khác `SkillVariantKey` không được cộng/trung bình trực tiếp. Event đến trễ vẫn được lưu bằng chứng nhưng không ghi đè projection mới hơn. Việc thay đổi SRS từ bằng chứng phát âm cần một quyết định và policy version riêng ngoài contract v1.

## Regression gates

- `PPH-G01`: kết quả hợp lệ và outbox được commit atomically; technical failure tạo 0 event.
- `PPH-G02`: retry publish giữ nguyên event ID, deduplication key và payload digest.
- `PPH-G03`: gửi cùng event ba lần chỉ tạo một evidence và một lần cập nhật profile.
- `PPH-G04`: duplicate khác payload bị quarantine; không thay đổi M04.
- `PPH-G05`: consumer ghi đủ disposition/reason/policy version và không đổi bất kỳ trường SRS/memory nào.
- `PPH-G06`: payload và log không chứa audio, raw provider data, fingerprint hoặc reward data.

## Test cases cho implementation

| Case | Kết quả bắt buộc |
|---|---|
| Completed hợp lệ | Một outbox event cùng transaction với attempt |
| Timeout/low confidence/cancelled | Không có outbox event và không có M04 mutation |
| Publisher mất acknowledgement | Gửi lại cùng event, không sinh event mới |
| Consumer nhận duplicate | Ack idempotent, profile không đổi lần hai |
| Cùng attempt nhưng digest khác | Quarantine `IDEMPOTENCY_CONFLICT` |
| Event cũ đến sau event mới | Lưu evidence, không lùi projection |
| Policy/provider/accent đổi | Tạo cohort kỹ năng riêng |
| Kiểm tra side effect | Memory/SRS/XP/quest/achievement không đổi |

## Trình tự implementation tiếp theo

1. M05 bổ sung durable outbox và ghi event atomically tại điểm chốt attempt.
2. M04-T028 tạo evidence store và profile projection.
3. M04-T029 tạo inbox claim, quarantine/reconcile và consumer idempotent; phần này đã triển khai nhưng chưa tự bật transport.
4. Worker/transport được bật sau khi cả producer và consumer contract test đạt; chưa có durable outbox producer thì không được gọi trực tiếp M04 để “tạm thời”.

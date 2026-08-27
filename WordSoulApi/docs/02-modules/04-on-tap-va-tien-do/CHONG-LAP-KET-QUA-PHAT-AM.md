# Chống lặp kết quả phát âm tại consumer M04

Contract `M04-PRONUNCIATION-IDEMPOTENCY-1.1` áp dụng cho `M04-T029` và hiện thực phần consumer của `M05-PRONUNCIATION-PROGRESS-HANDOFF-1.1`.

## Identity và digest

- Consumer ID cố định là `m04-pronunciation-skill-profile-v1`.
- Một delivery được claim đồng thời theo `(ConsumerId, EventId)` và `(ConsumerId, Source, AudioAttemptId, EventType)`.
- `DeduplicationKey` bắt buộc có dạng consumer-neutral `m05:pronunciation-result:{AudioAttemptId:D}:v1`; `ConsumerId` trong inbox mới phân tách M04 với consumer khác.
- SHA-256 digest được tính từ toàn bộ envelope chuẩn hóa, gồm identity, deduplication key, điểm, classification và các version; không lưu raw payload.
- Cùng hai identity và cùng digest là exact replay. Một identity khớp nhưng identity còn lại hoặc digest khác là `IDEMPOTENCY_CONFLICT`.

## Durable state

`PronunciationSkillInboxClaim` được ghi trong cùng transaction `Serializable` với evidence và projection. Exact replay chỉ tăng `DeliveryCount`/`LastSeenAtUtc`, trả profile hiện có và không append evidence lần hai.

`PronunciationSkillQuarantineRecord` chỉ lưu envelope metadata đã giới hạn, digest, reason code và trạng thái reconcile. Bảng này không chứa audio, reference text, fingerprint, phoneme/provider payload, exception text, credential hoặc dữ liệu thưởng.

| Nhánh | Kết quả consumer | Ack | Mutation học thuật |
|---|---|---|---|
| Message mới hợp lệ | `APPLIED` | Có | Append một evidence và cập nhật profile phát âm |
| Exact replay | `REPLAYED` | Có | Không |
| Identity/digest conflict | `QUARANTINED / IDEMPOTENCY_CONFLICT` | Không | Không |
| Schema/source không hỗ trợ | `REJECTED / SCHEMA_UNSUPPORTED` | Không | Không |
| Deduplication key sai | `REJECTED / DEDUPLICATION_KEY_INVALID` | Không | Không |
| Payload/technical result không hợp lệ | `REJECTED / PAYLOAD_INVALID` | Không | Không |

Message bị reject/quarantine được chuyển DLQ bởi transport sau này; consumer không tự retry và không báo đã xử lý thành công.

## Reconcile

Reconcile chỉ nhận `EventId`, `AudioAttemptId` và digest, rồi đối chiếu inbox claim cùng evidence durable:

- `APPLIED`: cả claim và evidence khớp chính xác; có thể acknowledge.
- `CONFLICT`: có identity durable nhưng không khớp toàn bộ; quarantine chuyển `CONFIRMED_CONFLICT`, không sửa profile.
- `NOT_FOUND`: chưa có durable effect; quarantine giữ mở để operator/transport quyết định redelivery cùng message gốc.

Reconcile không nhận raw payload và không tự tạo evidence. Không có thao tác nào trong inbox, quarantine hoặc reconcile truy cập `UserVocabularyProgress`, SRS, XP, quest hay achievement.

## Runtime boundary

`IPronunciationSkillMessageConsumer` đã đăng ký DI để worker tương lai gọi. Message bus vẫn chưa bật; M05 không được gọi trực tiếp service M04. Việc bật transport chỉ diễn ra sau durable outbox producer và contract test end-to-end.

## Nghiệm thu

- Ba delivery giống nhau tạo một claim, một evidence, một profile và trả ack an toàn.
- Cùng attempt hoặc event nhưng digest khác tạo quarantine; profile/evidence không đổi.
- Schema, deduplication key hoặc technical result sai không tạo inbox/evidence/profile.
- Reconcile trả `APPLIED`, `CONFLICT` hoặc `NOT_FOUND` từ durable truth và cập nhật trạng thái quarantine xác định.
- Migration tăng dần tạo inbox/quarantine cùng unique indexes; không rewrite migration cũ.

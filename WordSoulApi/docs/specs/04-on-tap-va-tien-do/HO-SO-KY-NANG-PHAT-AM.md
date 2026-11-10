# Hồ sơ kỹ năng phát âm độc lập

Contract `M04-PRONUNCIATION-SKILL-PROFILE-1.0` áp dụng cho `M04-T028` và hiện thực đầu vào `M05-PRONUNCIATION-PROGRESS-HANDOFF-1.1`.

## Ranh giới đã triển khai

- `PronunciationSkillEvidence` là bằng chứng append-only nhận từ `PronunciationResultReleasedV1`.
- `PronunciationSkillProfile` là projection theo đúng cohort `(UserId, VocabularyId, TargetAccent, AssessmentPolicyVersion, Provider, ProviderVersion)`.
- Consumer chỉ ghi `PROFILE_ONLY`, reason `PRONUNCIATION_EVIDENCE_RECORDED`; baseline T028 dùng `m04-pronunciation-profile-v1`, runtime từ M04-T030 dùng `m04-pronunciation-memory-impact-v1` mà không rewrite evidence cũ.
- Không entity/repository/service nào trong luồng consumer truy cập hoặc cập nhật `UserVocabularyProgress`.
- Method SRS cũ có thể tăng `EasinessFactor` hoặc kéo `NextReviewTime` từ phát âm đã bị loại bỏ.
- Ba cột `PronunciationPerfectStreak`, `PronunciationWrongCount`, `LastPronunciationAt` đã được loại khỏi bảng tiến độ nhớ. Dữ liệu luyện hiển thị bởi M05 được tổng hợp từ `PronunciationAttempts`, không đọc ngược profile M04.

## Dữ liệu profile

Mỗi cohort lưu tổng evidence, số `MASTERED`, `GOOD`, `NEEDS_PRACTICE`, `SUBSTANDARD`, chuỗi mastered hiện tại, kết quả mới nhất và impact policy version. Không cộng/trung bình trực tiếp hai cohort khác accent, assessment policy hoặc provider/version.

Evidence lưu điểm chuẩn hóa, classification, result code, các version cần truy vết, impact reason và SHA-256 payload digest. Không lưu audio, reference snapshot, fingerprint, phoneme JSON, provider payload hoặc dữ liệu thưởng.

## Thứ tự và replay

- Projection được dựng lại từ evidence theo `(OccurredAtUtc, EventId)`, vì vậy event đến trễ được lưu nhưng không ghi đè kết quả mới hơn.
- `EventId` và `AudioAttemptId` có unique index. Replay chính xác trả profile hiện có và không tăng bộ đếm.
- Cùng identity nhưng digest khác trả `IDEMPOTENCY_CONFLICT` và không sửa profile.
- Transaction `Serializable` bao phủ claim identity, append evidence và cập nhật projection.

Các invariant trên là nền an toàn cần thiết của model. M04-T029 đã hoàn thiện claim, quarantine và reconcile tại ranh giới consumer theo [M04-PRONUNCIATION-IDEMPOTENCY-1.1](CHONG-LAP-KET-QUA-PHAT-AM.md).

## Trạng thái tích hợp

Application handler `IPronunciationSkillProfileService` đã sẵn sàng để worker/transport gọi. Message bus chưa được bật và M05 chưa được phép gọi trực tiếp service M04; cho tới khi durable outbox producer và transport hoàn tất, không có side effect liên module ở runtime.

## Nghiệm thu

- Event hợp lệ tạo một evidence và một profile đúng cohort.
- Accent khác tạo profile khác.
- Event đến trễ không lùi last result hoặc streak hiện tại.
- Replay không tăng evidence/profile; identity khác digest bị từ chối.
- Snapshot `MemoryState`, `EasinessFactor`, `Interval`, `Repetition`, `LastGrade`, `NextReviewTime`, retention và correct/wrong count không đổi sau consume.
- Schema evidence không có audio, reference snapshot hoặc provider payload.

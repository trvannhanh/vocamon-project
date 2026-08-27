# Bàn giao thưởng phát âm sang M06

Contract `M05-PRONUNCIATION-REWARD-HANDOFF-1.0` áp dụng cho `M05-T037` và mở rộng nguồn thưởng M06 bằng bằng chứng phát âm đã qua publication gate.

## Mục tiêu và ranh giới ownership

- M05 sở hữu attempt, kết quả chuẩn hóa, streak phát âm và quyết định kết quả có đủ điều kiện phát hành theo M05-T034.
- M05 không sở hữu số dư, ledger, hạn mức kinh tế, thành phần gói thưởng hoặc phép cộng tài sản. Không được gọi trực tiếp service/repository M06 trong transaction chấm điểm.
- M06 sở hữu kiểm tra nguồn/tài khoản, entitlement thưởng, lựa chọn gói phiên bản, daily cap, ledger và outcome cuối cùng.
- Client không được gửi amount, currency, package code, policy version hoặc trạng thái đã được thưởng.
- AP vẫn đóng băng theo D-011 và không được xuất hiện trong gói thưởng phát âm.

## Đầu vào M06

M06 nhận `PronunciationResultReleasedV1` đã định nghĩa tại `M05-PRONUNCIATION-PROGRESS-HANDOFF-1.1`. Đây là cùng business event được fan-out cho M04/M07; M05 không phát bản sao riêng chỉ để yêu cầu thưởng.

M06 chỉ xét event khi:

1. `Source == M05`, schema/event type được hỗ trợ và payload digest hợp lệ.
2. Event có `EligibilityReasonCode == ELIGIBLE_NORMALIZED_RESULT` và đủ metadata publication/assessment policy.
3. Kết quả đạt predicate G-D07 đã được snapshot. Baseline `pronunciation-score-v1` yêu cầu `PronunciationScore >= 75`, `AccuracyScore >= 70` và `CompletenessScore >= 80`; classification vẫn phải thuộc catalog hợp lệ nhưng riêng nhãn `GOOD` không đủ để suy ra eligibility. Technical failure, substandard audio, invalid/cancelled hoặc kết quả không phát hành không tạo reward outcome.
4. `UserId`, `VocabularyId`, `AudioAttemptId`, `OccurredAtUtc` và các policy version đều hợp lệ.

Streak là bằng chứng học tập do M05 sở hữu. Reward rule dựa trên streak chỉ được bật sau khi transport schema mang snapshot `ConsecutiveMasteredCount`, `StreakDisposition` và `StreakPolicyVersion` bất biến. Schema v1 hiện tại chưa mang ba trường này, vì vậy runtime v1 chỉ xét phần thưởng lần đạt đầu tiên; không được query ngược M05, suy đoán streak hoặc cấp bù streak.

## Quy tắc entitlement lần đạt đầu tiên

- Ngày nghiệp vụ là ngày UTC của `OccurredAtUtc`, không phải ngày M06 nhận message.
- Scope entitlement v1 là `(UserId, VocabularyId, BusinessDateUtc, RewardPolicyCode, RewardPolicyVersion)`.
- Chỉ event đạt đầu tiên claim được scope. Event đạt tiếp theo trong cùng scope nhận `ALREADY_REWARDED_SCOPE` và không tạo ledger entry.
- Claim entitlement và ghi toàn bộ ledger component phải nằm trong một transaction. Unique constraint ở database là nguồn bảo vệ cạnh tranh; không dùng mô hình `AnyAsync` rồi mới insert như bảo vệ duy nhất.
- Exact replay của cùng `EventId` trả lại outcome đã lưu. Cùng identity nhưng digest khác là `IDEMPOTENCY_CONFLICT`, bị quarantine và không thay đổi entitlement hay số dư.
- Event đến trễ dùng policy/version có hiệu lực tại `OccurredAtUtc`; không hồi tố theo cấu hình hiện tại.

## Chọn gói và ghi ledger

M06 ánh xạ bằng chứng đủ điều kiện sang `RewardPolicyCode = PRONUNCIATION_FIRST_PASS` và snapshot `RewardPolicyVersion`/`RewardConfigCode`/`RewardConfigVersion` theo effective-time catalog của M06. M05 không truyền amount hoặc currency.

M06 thực hiện theo thứ tự:

1. Claim inbox theo `(ConsumerId, EventId)` và xác minh digest/source/schema.
2. Xác minh tài khoản còn đủ điều kiện nhận tài sản.
3. Resolve policy/package version tại `OccurredAtUtc`; không có mapping hợp lệ thì fail-closed.
4. Claim entitlement lần đạt đầu tiên bằng unique constraint.
5. Áp daily cap và ghi các component của gói atomically vào ledger.
6. Lưu immutable reward outcome rồi commit trước khi acknowledge.

Không được fallback sang gói thưởng tùy ý nếu việc đó làm đổi ý nghĩa kinh tế đã snapshot. Timeout hoặc outcome chưa rõ giữ trạng thái pending/reconcile; không cấp bù mù.

## Outcome trả về M05

M06 phát `PronunciationRewardOutcomeV1` với các trường tối thiểu:

| Trường | Quy tắc |
|---|---|
| `OutcomeEventId` | GUID bất biến của outcome |
| `SourceEventId`, `AudioAttemptId` | Liên kết đúng event/attempt nguồn |
| `UserId`, `VocabularyId` | Phải khớp event nguồn |
| `OutcomeCode` | Một mã trong catalog dưới đây |
| `RewardPolicyCode`, `RewardPolicyVersion` | Policy M06 đã dùng |
| `RewardTransactionId` | Có khi ledger đã commit; không phải balance |
| `OccurredAtUtc`, `CompletedAtUtc` | Thời điểm nguồn và thời điểm M06 chốt |

Catalog outcome v1:

| Mã | Ý nghĩa |
|---|---|
| `GRANTED` | Entitlement và ledger đã commit |
| `ALREADY_REWARDED_SCOPE` | Đã có event đạt trước trong cùng scope |
| `ACCOUNT_NOT_ELIGIBLE` | Tài khoản không được phép nhận mutation |
| `DAILY_CAP_REACHED` | Không còn thành phần nào có thể cấp sau cap |
| `POLICY_NOT_EFFECTIVE` | Không resolve được policy/package đúng effective time |
| `PENDING_RECONCILIATION` | Chưa biết effect cuối; không được hiển thị đã thưởng |
| `REJECTED_INVALID_SOURCE_EVENT` | Event không hợp lệ/schema-source-digest sai |

M05 lưu projection tối thiểu `RewardOutcomeCode`, `RewardOutcomeEventId`, `RewardTransactionId`, `RewardPolicyVersion` và thời điểm nhận. M05 không lưu balance, không dùng projection này làm ledger truth và không tự sửa outcome đã final. Exact replay được ack; outcome xung đột bị quarantine.

API/UI chỉ hiển thị trạng thái thưởng đã xác nhận từ outcome. Trước khi có outcome có thể hiển thị “đang xử lý”; không hiển thị amount dự đoán, điểm 0, XP giả hoặc số dư tự cộng.

## Retry, lỗi và đối soát

- M05 outbox publish at-least-once với cùng `EventId`, deduplication key và digest.
- M06 inbox, entitlement, ledger và outcome đều durable; consumer crash ở bất kỳ điểm nào phải replay an toàn.
- `PENDING_RECONCILIATION` chỉ được chuyển sang final sau khi đối chiếu ledger/entitlement bằng cùng operation identity.
- Re-drive DLQ giữ nguyên source event. Không tạo event ID mới để né idempotency.
- M05 không thay đổi attempt học thuật, streak hoặc classification do reward rejected/pending.

## Regression gates

- `PRH-G01`: cùng event gửi năm lần chỉ tạo một entitlement và tối đa một bộ ledger component.
- `PRH-G02`: hai event đạt cùng user/vocabulary/ngày/policy chỉ event thắng unique claim được cấp.
- `PRH-G03`: technical failure hoặc kết quả không qua publication gate tạo 0 reward mutation.
- `PRH-G04`: amount/package/currency từ client hoặc M05 bị từ chối; M06 resolve bằng policy versioned.
- `PRH-G05`: M05 chỉ lưu outcome code/reference; không lưu hoặc sửa balance và không trả XP/pet multiplier trong assessment response.
- `PRH-G06`: timeout/unknown không cấp bù mù; replay/reconcile giữ nguyên identity.
- `PRH-G07`: outcome rejected/pending không sửa điểm, streak, M04 progress, M07 quest hoặc achievement.

## Trạng thái runtime và trình tự triển khai

Contract đã chốt nhưng reward consumer/outcome projection chưa được bật trong task thiết kế này. `XpAwarded` legacy trên `PronunciationAttempt` phải tiếp tục bằng 0 và không phải nguồn sự thật thưởng.

Trình tự implementation tiếp theo:

1. Bổ sung durable M05 outbox producer cho `PronunciationResultReleasedV1`.
2. Bổ sung M06 inbox, entitlement unique, effective-time policy resolver và ledger transaction.
3. Bổ sung M06 outcome outbox cùng M05 outcome inbox/projection.
4. Chạy contract/concurrency/replay tests hai chiều trước khi bật transport.
5. Chỉ mở reward runtime bằng feature flag riêng; không nối tạm bằng direct service call.

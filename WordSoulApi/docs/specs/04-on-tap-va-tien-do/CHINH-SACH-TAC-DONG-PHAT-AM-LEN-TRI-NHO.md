# Chính sách tác động phát âm lên trí nhớ nghĩa

Contract `M04-PRONUNCIATION-MEMORY-IMPACT-1.0` áp dụng cho `M04-T030`, hiện thực quyết định M04-D019 và tiếp nhận M05-D013–M05-D014.

## Quyết định v1

Kỹ năng phát âm và trí nhớ nghĩa được tách hoàn toàn. Mọi classification phát âm đủ điều kiện (`MASTERED`, `GOOD`, `NEEDS_PRACTICE`, `SUBSTANDARD`) đều tạo quyết định:

| Trường | Giá trị |
|---|---|
| `PolicyVersion` | `m04-pronunciation-memory-impact-v1` |
| `ImpactDisposition` | `PROFILE_ONLY` |
| `ImpactReasonCode` | `PRONUNCIATION_EVIDENCE_RECORDED` |
| `MemoryImpactReasonCode` | `PRONUNCIATION_SEPARATE_SKILL` |
| `MemoryMutationAllowed` | `false` |
| `MaxIntervalDeltaDays` | `0` |
| `MaxEasinessFactorDelta` | `0` |

Vì vậy “gần đạt” không tăng lịch nhớ, “sai” không giảm trạng thái nhớ và “hoàn hảo” cũng không kéo dài lịch. Nhu cầu luyện thêm chỉ nằm trong profile phát âm.

## Runtime guard

`IPronunciationMemoryImpactPolicy` là dependency bắt buộc của consumer profile. Consumer lấy disposition/reason/version từ policy thay vì tự gán hoặc gọi SRS. Classification kỹ thuật/không phát hành bị từ chối trước repository và không thể được chuyển thành memory impact.

Runtime hiện không có method nhận quyết định phát âm để sửa `UserVocabularyProgress`; trần bằng 0 là invariant fail-closed, không phải cấu hình có thể bật nhầm. Nếu tương lai muốn tác động dương nhỏ, cần policy version và decision mới, mô phỏng học thuật, approval M11, migration/audit nếu có state mới và regression chứng minh không có nhánh phạt.

## Ranh giới dữ liệu

- Evidence/profile lưu policy version và lý do `PROFILE_ONLY` để truy vết.
- Response consumer công khai cả cờ mutation, hai cap và reason tách kỹ năng.
- Không ghi `MemoryState`, `EasinessFactor`, `Interval`, `Repetition`, `LastGrade`, `NextReviewTime`, retention hoặc correct/wrong count.
- Không cấp XP, quest, achievement hay reward từ policy này.

## Nghiệm thu

- Bốn classification hợp lệ đều trả cùng guard không mutation và cap bằng 0.
- Technical failure không có quyết định impact và không chạm repository.
- Integration snapshot xác nhận toàn bộ memory/SRS giữ nguyên sau consume.
- Policy version mới chỉ áp cho evidence mới; evidence cũ không bị rewrite.

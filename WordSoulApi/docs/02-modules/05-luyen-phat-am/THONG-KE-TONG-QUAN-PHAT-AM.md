# Thống kê tổng quan phát âm

Contract `M05-PRONUNCIATION-STATS-1.0` áp dụng cho `M05-T031`.

## Phạm vi dữ liệu

- Chủ tài khoản được xác định từ phiên đăng nhập; client không truyền `UserId`.
- Kết quả học thuật hợp lệ phải có trạng thái `Completed`, `Result` và `PronunciationScore`.
- `TechnicalFailure` được đếm riêng, không đi vào phân bố kết quả, điểm trung bình hoặc danh sách từ cần cải thiện.
- Lượt `Completed` thiếu kết quả chuẩn hóa được đếm trong `ExcludedIncompleteResults` và không đi vào chỉ số học thuật.
- Một cohort tương thích là bộ khóa chính xác `(TargetAccent, PolicyVersion, Provider, ProviderVersion)`. Không cộng điểm, tỷ lệ hoặc phân bố giữa hai cohort khác khóa.
- Cohort được chọn mặc định là cohort có `LastAttemptAt` mới nhất. API vẫn trả danh sách cohort riêng để client giải thích nguồn dữ liệu.

## Công thức

Với một cohort có tập lượt hợp lệ `A`:

| Chỉ số | Công thức |
|---|---|
| `TotalAttempts` | `count(A)` |
| `PerfectCount` | `count(a ∈ A: Result = Perfect)` |
| `NearMissCount` | `count(a ∈ A: Result = NearMiss)` |
| `WrongCount` | `count(a ∈ A: Result = Wrong)` |
| `DistinctWordsPracticed` | `count(distinct VocabularyId trong A)` |
| `AveragePronunciationScore` | `round(sum(PronunciationScore) / count(A), 1)` |
| `PerfectRate` | `round(PerfectCount / TotalAttempts × 100, 1)` |

`TotalScoredAttemptsAcrossCohorts` chỉ là tổng số lượt đủ điều kiện. Tên trường phải thể hiện rõ đây không phải một cohort so sánh được; không suy tỷ lệ hay điểm trung bình toàn cục từ tổng này.

## Mẫu ít và từ cần cải thiện

- `NoData`: không có lượt đủ điều kiện; trả `NO_SCORABLE_DATA`, không tạo tỷ lệ 0% giả.
- `Limited`: cohort có 1–4 lượt; trả `LIMITED_SAMPLE`. Các số đếm mô tả vẫn hiển thị nhưng không tạo danh sách từ cần cải thiện.
- `Sufficient`: cohort có ít nhất 5 lượt.
- Từ cần cải thiện chỉ xét cohort `Sufficient`, yêu cầu ít nhất 2 lượt cho cùng `VocabularyId` và ít nhất một lượt không `Perfect`.
- `NonPerfectRate = round(NonPerfectCount / AttemptCount × 100, 1)`. Xếp tối đa 5 từ theo tỷ lệ này giảm dần, điểm trung bình tăng dần, rồi `VocabularyId` tăng dần để ổn định.

## Ranh giới

Contract này không nối xu hướng qua các cohort. Quy tắc segment và boundary nằm trong [M05-PRONUNCIATION-TREND-1.0](XU-HUONG-KHI-CHINH-SACH-DOI.md). Không chỉ số nào trong contract được dùng để cấp XP, cập nhật SRS, quest hoặc achievement.

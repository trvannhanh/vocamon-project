# Xu hướng phát âm khi chính sách đổi

Contract `M05-PRONUNCIATION-TREND-1.0` áp dụng cho `M05-T032`.

## Cửa sổ và dữ liệu đầu vào

- Endpoint owner-scoped nhận `windowDays` từ 7 đến 90, mặc định 30.
- Cửa sổ là `[FromUtc, ToExclusiveUtc)` theo ngày UTC; `ToExclusiveUtc` là đầu ngày kế tiếp.
- Chỉ dùng lượt `Completed` có cả `Result` và `PronunciationScore`. Lỗi kỹ thuật, lượt đang xử lý và kết quả thiếu không tạo điểm trend.
- Nguồn được sắp theo `AttemptTime`, sau đó `Id` để kết quả ổn định khi hai lượt cùng thời điểm.

## Segment và boundary

Khóa cohort là `(TargetAccent, PolicyVersion, Provider, ProviderVersion)`. Duyệt các lượt theo thời gian và tạo segment mới khi bất kỳ thành phần nào đổi. Nếu khóa A chuyển sang B rồi quay lại A, lần A sau vẫn là segment mới; không nối qua B.

Boundary ghi thời điểm, segment trước/sau và một hoặc nhiều lý do:

- `ACCENT_CHANGED`
- `POLICY_CHANGED`
- `PROVIDER_CHANGED`
- `PROVIDER_VERSION_CHANGED`

Khi chưa có registry bằng chứng tương đương, mọi boundary trả `ComparisonAllowed=false` và `ComparisonStatus=UNVERIFIED_EQUIVALENCE`. Không tính delta, không nối đường biểu đồ và không diễn giải tốt hơn/xấu hơn xuyên boundary. Một thay đổi chỉ được phép so sánh sau này khi có evidence versioned chứng minh tương đương; task này không tự suy tương đương từ tên hoặc khoảng điểm.

## Điểm xu hướng

Mỗi segment được bucket theo ngày UTC. Với tập lượt hợp lệ `D` của một ngày:

| Chỉ số | Công thức |
|---|---|
| `AttemptCount` | `count(D)` |
| `AveragePronunciationScore` | `round(sum(PronunciationScore) / count(D), 1)` |
| `PerfectRate` | `round(count(Result=Perfect) / count(D) × 100, 1)` |

Segment 1–4 lượt là `Limited` với `LIMITED_SAMPLE`; từ 5 lượt là `Sufficient`. Toàn cửa sổ chỉ là `Sufficient` khi có ít nhất một segment đủ mẫu. Nếu có dữ liệu nhưng mọi segment đều ít, trả `LIMITED_COMPARABLE_SAMPLE`; không có dữ liệu trả `NO_SCORABLE_DATA`.

## Quy tắc hiển thị

- Mỗi segment phải có nhãn accent, policy và provider/version; chỉ nối các điểm trong cùng segment.
- Boundary phải được thể hiện bằng khoảng ngắt hoặc mốc đổi kèm lý do; không dùng một đường liên tục qua boundary.
- Learner widget chỉ vẽ các điểm của segment gần nhất và hiện thông báo khi cửa sổ có nhiều segment.
- Trend là thông tin mô tả cho người học, không cấp XP, cập nhật SRS, quest hoặc achievement.

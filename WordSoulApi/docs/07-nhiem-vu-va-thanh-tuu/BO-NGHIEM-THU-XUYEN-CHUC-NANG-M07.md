# Bộ nghiệm thu xuyên chức năng M07

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M07-CROSS-FUNCTIONAL-ACCEPTANCE-1.0` |
| Task | `M07-T045` |
| Phụ thuộc | `M07-T006`, `M07-T010`, `M07-T016`, `M07-T021`, `M07-T025`, `M07-T029`, `M07-T034`, `M07-T044` |
| Phạm vi | Nhiệm vụ ngày, sự kiện tiến độ, hoàn thành/đính chính/thưởng, thành tựu nhiều bậc, hồi tố, mùa vụ và lịch sử learner |
| Phiên bản | 1.0 — 2026-09-04 |

## Invariant nghiệm thu

- Chỉ sự kiện hợp lệ, đúng cửa sổ và chưa xử lý mới được thay đổi tiến độ; lỗi hoặc replay không được đếm thêm.
- Hoàn thành/mở khóa chỉ xảy ra một lần, không vượt ngưỡng và giữ timestamp cùng policy version.
- Ranh giới ngày/mùa dùng UTC server-side; sự kiện đến muộn và definition hết hiệu lực có kết quả xác định.
- Claim hoặc correction không được làm mất quyền do lỗi kỹ thuật; reward package chưa được M06 xác nhận phải giữ pending.
- Người dùng chỉ đọc/mutate dữ liệu của mình; quản trị quest/achievement yêu cầu `Admin` hoặc `SuperAdmin`.
- Nội dung ẩn không lộ condition/progress/tier; definition retired giữ lịch sử và không nhận tiến độ mới.
- Mọi record idempotency, unlock và initialization quan trọng có unique constraint hoặc transaction phù hợp.

## Ma trận rủi ro

| Miền | Thành công | Lỗi | Lặp | Đồng thời | Biên thời gian | Quyền | Phục hồi | Truy vết |
|---|---|---|---|---|---|---|---|---|
| Quest assignment/progress | Bundle và increment hợp lệ | Input/definition sai bị chặn | Event/assignment cũ không tăng lại | Transaction và counter clamp | Reset, grace và event muộn xác định | Learner scope theo user | Trạng thái pending/failure không mất quyền | Event/completion giữ ID, UTC, version |
| Completion/reward/correction | Hoàn thành và claim hợp lệ | Chưa hoàn thành hoặc package chưa sẵn sàng không claim giả | Unlock/claim chỉ một lần | Unique completion/unlock bảo vệ race | Deadline trả trạng thái rõ | Learner và admin role được kiểm tra bằng reflection | Technical error giữ entitlement; correction append-only | Completion, correction và reward status tách biệt |
| Achievement definition/init | Definition hợp lệ và batch phủ mọi learner | Tier/source/coverage sai fail-closed | Retry không tạo initialization trùng | Serializable + unique user/achievement | Effective window và retrospective cutoff UTC | Batch chỉ ở controller admin | Thiếu history thành `Indeterminate`, không giả 0 | Policy/source/window/reason được lưu |
| Learner achievement list | Progress/tier/status nhất quán | Percent được kẹp; retired không nhận progress | Soft-retire replay là no-op | FK Restrict ngăn xóa lịch sử | Upcoming/season-ended/retired tách riêng | Endpoint list/claim chỉ role User | Reward quá hạn vẫn available/pending | Reveal/lifecycle/progress/reward và policy version có trong DTO |

## Suite chạy lại

Các lớp liên quan mang trait `Suite=M07CrossFunctional`.

```powershell
dotnet test WordSoul.Tests/WordSoul.Tests.csproj --no-restore --filter "Suite=M07CrossFunctional"
dotnet test WordSoul.IntegrationTests/WordSoul.IntegrationTests.csproj --no-restore --filter "Suite=M07CrossFunctional"
dotnet test WordSoulApi.sln --no-restore
```

Suite gồm service/policy cho daily quest, correction, tier unlock, retrospective, initialization, hidden/seasonal và retirement; persistence kiểm tra unique history, initialization, definition mùa vụ và FK bảo toàn lịch sử. Không test nào gọi provider, mạng hoặc cần credential.

Kết quả ngày 2026-09-04:

- suite M07 đạt 42 unit và 5 integration test, không skip;
- full regression đạt 655 unit và 64 integration test, không skip;
- batch không thêm migration và không truy cập LocalDB.

## Ranh giới bằng chứng

Suite local chứng minh invariant application và constraint trên SQLite test database. Nó không thay thế kiểm thử tải phân tán, Redis/message transport, worker phục hồi thật, migration đã áp dụng trên LocalDB/staging hoặc execution trace vận hành. `C0-T002` vẫn là release gate cho staging/live.

# Bộ nghiệm thu xuyên chức năng M04

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M04-CROSS-FUNCTIONAL-ACCEPTANCE-1.0` |
| Task | M04-T045 |
| Đầu vào | M04-T009, M04-T014, M04-T019, M04-T023, M04-T030, M04-T038, M04-T044 |
| Phạm vi | Nghiệm thu local cho cập nhật tiến độ, chấm điểm, SRS, bàn giao hàng đợi, tín hiệu lịch ôn, cách ly phát âm và khả năng truy vết |
| Phiên bản | 1.0 — 2026-08-26 |

## 1. Mục tiêu

Bộ nghiệm thu gom các kiểm tra rời rạc của M04 thành một suite có thể chạy lại bằng trait `M04CrossFunctional`. Một thay đổi M04 chỉ được xem là đạt local acceptance khi đồng thời giữ được các invariant sau:

- kết quả học hợp lệ được chấm và tạo lịch SRS trong giới hạn;
- cấu hình lỗi quay về chính sách mặc định an toàn và phát log lỗi;
- replay không tạo thêm tác động và xung đột đồng thời không làm mất cập nhật;
- mọi mốc lịch sử dụng UTC, hàng đợi có thứ tự ổn định và tín hiệu cũ bị loại;
- thay đổi phiên bản/chính sách không xóa lịch sử;
- kết quả phát âm chỉ cập nhật hồ sơ phát âm, không đổi trí nhớ nghĩa hoặc lịch SRS;
- bằng chứng truy vết trước/sau cập nhật vẫn đọc được.

## 2. Ma trận nghiệm thu

| Nhóm | Thành công | Lỗi/biên | Lặp/đồng thời | UTC/thứ tự | Phiên bản/truy vết | Bằng chứng thực thi |
|---|---|---|---|---|---|---|
| Chấm điểm và SRS | Điểm 0–5 tạo EF/interval hợp lệ | Cấu hình ngoài giới hạn fallback về mặc định và log Error | Cập nhật lặp không tạo lịch sử dư | `NextReviewDate` giữ UTC | Policy version và before/after history được lưu | `M04CrossFunctionalAcceptanceTests`, `SRSAlgorithmTests`, `SRSServiceTests` |
| Ghi nhận nhớ ban đầu | Tín hiệu đúng/sai, thời gian, hint ánh xạ đúng grade | Timeout/sai ánh xạ grade 0 | Một kết quả không được ghi hai lần | Timestamp chuẩn UTC tại boundary lưu trữ | Raw signal và reason cho phép giải thích grade | `InitialRecallRecorderTests`, `LearningSessionServiceTests` |
| Cập nhật hồ sơ | Cả trạng thái và review history được commit | Transaction lỗi không để trạng thái nửa chừng | Unique constraint và optimistic concurrency ngăn lost update | Lịch ôn so sánh theo UTC | Có lịch sử trước/sau và algorithm version | `SessionVocabularyConcurrencyTests`, `LearningSessionServiceTests` |
| Bàn giao hàng đợi | Tối đa 30 mục, loại từ vừa recalled | Token sai/hết hạn bị từ chối | Replay trong reservation trả đúng snapshot cũ | Sắp theo due time rồi VocabularyId | Snapshot giữ token, thời điểm tạo và hết hạn | `ReviewQueueHandoffPolicy`, `M04CrossFunctionalAcceptanceTests` |
| Tín hiệu lịch ôn | Snapshot mới được kích hoạt | Snapshot cũ/cùng thời điểm bị `STALE_DROP` | Dedupe key ổn định theo user/phút | Chỉ nhận UTC; hàng đợi rỗng hủy reminder đang chờ | Quyết định có disposition rõ ràng | `ReviewScheduleSignalPolicy`, `M04CrossFunctionalAcceptanceTests` |
| Phục hồi chính sách | Chỉ số trong ngưỡng tiếp tục policy hiện tại | Relapse >35% hoặc error >5% rollback safe default và cảnh báo critical | Cùng đầu vào luôn cho cùng quyết định | Tỷ lệ không phụ thuộc múi giờ | Rollback luôn `PreserveHistory=true` | `SrsPolicyRecoveryPolicy`, `M04CrossFunctionalAcceptanceTests` |
| Phát âm | Event hợp lệ cập nhật profile/evidence riêng | Payload lỗi/conflict bị quarantine | Inbox và source attempt chống replay | Projection theo occurred-at UTC | Tách cohort accent/policy/provider và giữ evidence | `PronunciationSkillMessageConsumerTests`, `PronunciationSkillProfileRepositoryTests` |

## 3. Cách chạy

```powershell
dotnet build WordSoulApi.sln --no-restore
dotnet test WordSoul.Tests/WordSoul.Tests.csproj --no-build --filter "Suite=M04CrossFunctional"
dotnet test WordSoul.IntegrationTests/WordSoul.IntegrationTests.csproj --no-build --filter "Suite=M04CrossFunctional"
dotnet test WordSoul.Tests/WordSoul.Tests.csproj --no-build
dotnet test WordSoul.IntegrationTests/WordSoul.IntegrationTests.csproj --no-build
```

Kết quả chốt ngày 2026-08-26:

- build thành công, 0 lỗi; còn 5 cảnh báo nullable đã tồn tại trong `VocabularyServiceTests`;
- suite M04: 82 unit và 19 integration test đạt;
- regression đầy đủ: 412 unit và 47 integration test đạt, không skip.

## 4. Ranh giới bằng chứng

Ba policy `ReviewQueueHandoffPolicy`, `ReviewScheduleSignalPolicy` và `SrsPolicyRecoveryPolicy` là boundary quyết định thuần, deterministic và đã đăng ký DI. Chúng không tự bật Redis, message bus, scheduler, Slack hay transport M11.

Vì vậy tài liệu này chứng minh hành vi code local và regression hiện tại; không được dùng để tuyên bố đã có delivery exactly-once phân tán, staging trace hoặc live release evidence. Các bằng chứng đó chỉ được ghi nhận sau khi adapter/transport tương ứng được bật và chạy ở môi trường phát hành được phê duyệt.

## 5. Tự kiểm M04-T045

- Có case thành công, lỗi/biên, replay, đồng thời, UTC/thứ tự, phiên bản và truy vết.
- Các policy còn thiếu runtime đã có implementation deterministic và test tự động.
- Phát âm được xác nhận không gây side effect lên memory/SRS.
- Full regression đạt; không phát sinh migration và không sử dụng credential/provider ngoài.

## 6. Lịch sử

| Ngày | Phiên bản | Thay đổi |
|---|---|---|
| 2026-08-26 | 1.0 | Tạo suite và ma trận nghiệm thu xuyên chức năng M04, khóa ranh giới bằng chứng local so với staging/live |

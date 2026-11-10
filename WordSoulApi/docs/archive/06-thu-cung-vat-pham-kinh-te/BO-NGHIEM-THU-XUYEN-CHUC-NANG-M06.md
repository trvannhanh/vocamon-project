# Bộ nghiệm thu xuyên chức năng M06

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M06-CROSS-FUNCTIONAL-ACCEPTANCE-1.0` |
| Task | `M06-T046` |
| Phụ thuộc | `M06-T005`, `M06-T017`, `M06-T020`, `M06-T023`, `M06-T027`, `M06-T036`, `M06-T041`, `M06-T045` |
| Phạm vi | Catalog pet, cấp và xử lý pet trùng, XP/evolution, collection/active pet, snapshot/effect, cân bằng và giám sát kinh tế |
| Phiên bản | 1.0 — 2026-09-04 |

## 1. Invariant nghiệm thu

- Mutation phải lấy user/actor từ boundary tin cậy, kiểm tra ownership và fail-closed trước khi ghi.
- Mỗi command có operation/reference key phải trả lại kết quả cũ khi replay giống hệt và báo conflict khi cùng key nhưng khác payload.
- Unique index, revision hoặc transaction phải chặn lost update và trạng thái nửa chừng; rollback không được tự sửa lịch sử để che lỗi.
- Bù hoặc hoàn trả phải là biến động/liên kết mới; không sửa dòng gốc và không âm thầm giảm tài sản đã cấp.
- Snapshot đang chạy pin catalog, policy, release, composition và thời điểm; thay đổi pet sống không làm đổi lịch sử phiên/trận.
- Effect không được đổi correctness, score hay SRS; release cân bằng thiếu mô phỏng/phê duyệt hoặc vượt ngưỡng không được ghi.
- Metric và alert chỉ trả aggregate, có owner/window/action và không tự mutation tài sản.

## 2. Ma trận rủi ro

| Miền rủi ro | Thành công | Lỗi | Lặp | Đồng thời | Quyền | Bù/khôi phục | Truy vết |
|---|---|---|---|---|---|---|---|
| Catalog và cấp pet | Reward chọn snapshot hợp lệ; catch thành công tạo ownership | Catalog trùng/sai integrity hoặc catch fail không ghi pet | Cùng acquisition operation/fingerprint trả outcome cũ | Unique acquisition/ownership index chặn cấp đôi | User chỉ nhận pet trong reward/context server đã resolve | Pet đã sở hữu chuyển sang duplicate claim, không tự cộng bonus | Snapshot giữ catalog/reward policy, rarity và source |
| Pet trùng và progression | Star progress/material/variant và XP hợp lệ ghi ledger | Action, rarity, amount hoặc reference sai bị chặn trước commit | Resolution/XP replay trả ledger cũ; payload khác conflict | Unique operation/reference index và transaction chặn debit hai lần | Ownership/claim phải thuộc user; không lộ tồn tại của pet người khác | Ledger mới giữ before/after và claim gốc; rollback transaction khi lỗi | Ledger ID, policy version, source module/reference và timestamp được giữ |
| Evolution | Preview hợp lệ rồi evolution commit debit, form và history cùng nhau | Preview stale, thiếu vật liệu, sai target hoặc save lỗi không đổi pet | Cùng operation trả evolution cũ | Row version/transaction và unique operation chặn lost update | Non-owner nhận not-found và inventory không bị đọc | Save/conflict rollback; không sửa history đã commit | Preview token/fingerprint, form trước-sau, cost và policy được lưu |
| Collection và active pet | Favorite/order/active selection hợp lệ cập nhật projection | Foreign/missing ownership hoặc nhiều active legacy fail-closed | Selection replay/no-op không đổi projection lần hai | Filtered unique index bảo đảm tối đa một active pet mỗi user | Mọi mutation scope theo owner | Transaction rollback khi ownership/conflict lỗi; không tự sửa legacy | Operation giữ pet trước-sau, changed flag, revision, policy và UTC |
| Snapshot và effect | Phiên học/PvE/PvP dùng snapshot và composition đúng release | Thiếu slot, effect cấm, catalog hỏng hoặc emergency-disabled fail-closed | Replay dùng snapshot/version đã pin | Snapshot bất biến tách khỏi pet sống, không có cập nhật chéo | DTO tiêu thụ không lộ source/ownership nội bộ | Emergency disable trả tập effect rỗng; không đảo correctness/progress | Contract/release/composition/boundary version và applied effect được giữ |
| Cân bằng và kinh tế | Simulation đạt mới tạo release; metrics tách receipt/recipient/owner | Thiếu coverage/phê duyệt, lệch version hoặc vượt threshold không ghi | Emergency disable idempotent; version trùng bị từ chối | Version/effective time unique và tăng đơn điệu | API quản trị yêu cầu role; actor phê duyệt lấy server-side | Rollback plan là emergency disable hoặc điều tra/tạm dừng nguồn, không tự trừ tài sản | Release lưu simulation fingerprint/decision/actor/time; alert có owner/window/source/action |

## 3. Suite chạy lại

Các lớp liên quan được gắn trait `Suite=M06CrossFunctional`. Trait gom kiểm tra hành vi ở application policy/service và kiểm tra persistence SQLite, không thay thế full regression.

```powershell
dotnet test WordSoul.Tests/WordSoul.Tests.csproj --no-restore --filter "Suite=M06CrossFunctional"
dotnet test WordSoul.IntegrationTests/WordSoul.IntegrationTests.csproj --no-restore --filter "Suite=M06CrossFunctional"
dotnet test WordSoulApi.sln --no-restore
```

Kết quả ngày 2026-09-04:

- suite M06: 129 unit và 9 integration test đạt, không skip;
- test trọng tâm bao gồm `UserOwnedPetServiceTests`, `PetEffectCatalogServiceTests`, các boundary/balance/alert policy, model ownership/reward và persistence collection/snapshot;
- full regression đạt 623 unit và 59 integration, không skip; benchmark activity-log ngoài M06 có một lần vượt ngưỡng do timing rồi đạt khi chạy riêng và đạt trong lần full regression kế tiếp;
- không gọi provider/mạng, không dùng credential và không truy cập LocalDB thuộc tài khoản Windows khác.

## 4. Ranh giới bằng chứng

Suite chứng minh logic local, transaction/constraint trên test database và khả năng truy vết của schema hiện tại. Nó không chứng minh tải đồng thời phân tán, message transport/outbox thực tế, dashboard/alert delivery, quy trình vận hành nhiều người hoặc migration đã được áp dụng lên LocalDB/staging.

Migration LocalDB chỉ được áp dụng từ PowerShell của tài khoản sở hữu instance. Phát hành vẫn cần execution trace môi trường theo `C0-T002`; việc hoàn thành `M06-T046` không tự mở cổng staging/live.

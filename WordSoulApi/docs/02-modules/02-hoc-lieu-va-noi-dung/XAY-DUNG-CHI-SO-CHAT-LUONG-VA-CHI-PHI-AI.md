# Xây dựng chỉ số chất lượng và chi phí AI

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M02-AI-METRICS-COST-GOVERNANCE-1.1` |
| Task | `M02-T028` |
| Đầu vào | `C0-T003`, `M02-T026`, `M02-T027`, `M11`, `M12` |
| Phạm vi | Chỉ số chất lượng nội dung AI, sổ chi phí ước tính và ngân sách tháng |
| Phiên bản | 1.1 — 2026-09-28 |

## 1. Invariant

- Chỉ các draft đã kết thúc kiểm duyệt (`Approved` hoặc `Rejected`) tham gia mẫu số chất lượng. Vì vậy `DAR + HER + Quality rejection + Safety rejection = 100%` khi có draft đã kết thúc.
- Draft `PendingReview` và `Expired` được báo riêng, không làm giảm giả tạo các tỷ lệ chất lượng.
- Ngân sách là một trần chung cho toàn bộ provider AI trong tháng UTC. Hệ thống reserve chi phí ước tính trước khi gọi mạng và đối soát bằng token thực sau khi provider trả kết quả.
- Khi lần đầu chạm/crossing ≥ 80%, ledger ghi `AI_BUDGET_WARNING_80`. Request làm tổng dự kiến vượt trần 100% bị chặn trước provider bằng HTTP 429 `AI_MONTHLY_BUDGET_EXCEEDED`.
- Ledger và báo cáo không lưu user ID, prompt, headword, nội dung sinh, raw request hoặc raw provider response.
- Giá token hiện là ước tính có version, không phải hóa đơn của provider. Provider thật, billing receipt, kênh cảnh báo M11/Slack và bằng chứng runtime tiếp tục bị khóa bởi `C0-T002`.

## 2. Công thức và nguồn

| Chỉ số | Công thức | Nguồn | Chu kỳ/ngưỡng |
|---|---|---|---|
| DAR | approved không có revision `EDITED` / finalized | staging + revision append-only | tháng UTC; mục tiêu ≥ 70% |
| HER | approved có revision `EDITED` / finalized | staging + revision append-only | tháng UTC |
| Quality rejection | rejected không thuộc safety / finalized | moderation reason + policy governance | cảnh báo khi > 15% |
| Safety rejection | rejected bởi reason tạo rejection block / finalized | moderation reason + policy governance | báo riêng, không trộn quality |
| Chi phí ước tính | tổng final cost; reservation chưa kết thúc dùng reserved cost | `AiProviderUsageRecords` | tháng UTC; cảnh báo 80%, chặn 100% |

`finalized = approved + rejected`. Khoảng báo cáo phải là đúng một tháng UTC trọn vẹn; utilization không được tính trên khoảng tháng thiếu.
Draft được quy vào tháng theo `GeneratedAtUtc`; generation operation và chi phí được quy vào tháng theo `StartedAtUtc`/`PeriodMonth` của ledger.
DAR 70% là mục tiêu theo dõi, không phát alert riêng trong v1.1. HER và safety là chỉ số chẩn đoán; alert chất lượng chỉ dựa trên quality rejection > 15%.

## 3. Hiện thực

- `AiProviderUsageRecords` là ledger bền vững, chỉ chứa period, provider/model/prompt/policy/pricing version, số item, token, chi phí, trạng thái và thời điểm.
- Reservation chạy trong transaction `Serializable` và lấy SQL Server transaction-owned application lock theo tháng, tránh race/deadlock SUM→INSERT giữa các request đồng thời.
- Exception hoặc kết quả không có usage token giữ reservation làm ước tính bảo thủ; chỉ usage token dương mới được đối soát thành chi phí thực.
- `GET /api/admin/ai-content/metrics` chỉ cho `Admin,SuperAdmin`, mặc định trả tháng UTC hiện tại và cho phép query khoảng tháng hợp lệ.
- Trang admin `/ai-content` hiển thị bốn tỷ lệ, chi phí, ngân sách, utilization, alert; refresh sau approve/reject và có loading/error/retry riêng.
- Cấu hình không bí mật nằm dưới `AiMetrics`: `MonthlyBudgetMicroUsd`, `WarningThresholdPercent`, `ReservedTokensPerItemUpperBound`, `MicroUsdPerToken`, `PricingVersion`. Reservation dùng upper bound bảo thủ tối thiểu 20.000 token/item, lớn hơn giới hạn output provider hiện tại cộng input đã giới hạn; cấu hình thấp hơn bị fail-fast và không dùng estimate trung bình để quyết định admission.
- Giá trị mặc định là 500.000.000 microUSD (500 USD/tháng), cảnh báo 80%, 20.000 token/item, 1 microUSD/token và pricing version `UNVERIFIED_ESTIMATE_V1`.

Migration tăng dần: `20260928032146_AddAiMetricsCostGovernance`. Việc apply LocalDB phải chạy dưới tài khoản Windows sở hữu instance; sandbox chỉ xác nhận model và sinh SQL.

## 4. Gate và kiểm thử

- `GATE-M02-028-01`: request làm vượt 100% trả stable 429, có thời điểm thử lại đầu tháng sau và không gọi provider.
- `GATE-M02-028-02`: bốn tỷ lệ trên finalized drafts cân bằng 100% ± 0,01%.
- `TC-M02-028-01`: ledger hiện có 90%, reservation 20% từ provider bất kỳ bị block và để lại audit `BLOCKED`.
- `TC-M02-028-02`: 70 direct, 20 edited, 8 quality reject, 2 safety reject tạo đúng tỷ lệ và cảnh báo chất lượng không bật ở 10% tổng rejection chất lượng/an toàn đã tách.
- `TC-M02-028-03`: crossing 80% khi reserve hoặc reconcile chỉ ghi warning một lần bền vững; hạ dưới ngưỡng rồi crossing lại không tạo warning lặp.
- `TC-M02-028-04`: hoàn tất provider đối soát reserved token thành actual token; usage không xác định giữ estimate; entity không có trường user/content.

## 5. Giới hạn phát hành

- Local/Test dùng provider disabled/fake và không cần credential.
- `C0-T002` vẫn là gate bắt buộc trước khi bật provider thật hoặc xác nhận concurrency đa tiến trình, billing, alert transport và dashboard runtime.
- Budget override hoặc “sinh lẻ có phê duyệt đặc biệt” chưa có workflow quyền/audit đủ an toàn, nên v1.1 fail-closed cho mọi request khi trần đã hết.

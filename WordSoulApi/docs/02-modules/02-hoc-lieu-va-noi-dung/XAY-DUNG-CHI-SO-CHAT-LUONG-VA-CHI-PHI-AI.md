# Xây dựng chỉ số chất lượng và chi phí AI

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M02-AI-METRICS-COST-GOVERNANCE-1.0` |
| Task | `M02-T028` |
| Đầu vào | `C0-T002`, `M02-T026`, `M02-T027`, `M11`, `M12` |
| Phạm vi | Thiết lập các chỉ số KPI theo dõi chất lượng nội dung AI sinh ra (tỷ lệ duyệt, tỷ lệ chỉnh sửa, tỷ lệ từ chối) và quản trị ngân sách chi phí token/API |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **AI Quality Metric Definitions**:
   - **Tỷ lệ chấp nhận trực tiếp (Direct Approval Rate - DAR)**: $\frac{\text{Drafts Approved Without Edit}}{\text{Total Drafts Generated}} \times 100\%$ (Mục tiêu $\ge 70\%$).
   - **Tỷ lệ chỉnh sửa (Human Edit Rate - HER)**: $\frac{\text{Drafts Approved With Edits}}{\text{Total Drafts Generated}} \times 100\%$.
   - **Tỷ lệ từ chối an toàn/chất lượng (Rejection Rate - RR)**: $\frac{\text{Drafts Rejected}}{\text{Total Drafts Generated}} \times 100\%$ (Cảnh báo nếu $> 15\%$).
2. **Cost Budget Guard Invariant**: Quản lý tổng chi phí token AI hàng tháng (`MonthlyAiBudgetUsd`). Nếu mức tiêu thụ chạm ngưỡng cảnh báo 80%, hệ thống gửi thông báo tới ban quản trị; nếu chạm 100%, hệ thống tự động khóa tính năng sinh hàng loạt và chỉ cho phép sinh lẻ có phê duyệt đặc biệt.
3. **Zero PII in Metric Logs**: Báo cáo thống kê chỉ tổng hợp số liệu trừu tượng theo model/prompt version, tuyệt đối không đính kèm thông tin cá nhân người dùng.

---

## 2. Mô hình Chỉ số & Báo Cáo

```mermaid
pie title Phân bổ kết quả sinh AI (Tháng mẫu)
    "Chấp nhận ngay (DAR)" : 72
    "Được sửa và duyệt (HER)" : 18
    "Từ chối chất lượng (RR)" : 8
    "Từ chối an toàn (Safety)" : 2
```

### DTO Báo Cáo Quản Trị AI

```csharp
public class AiQualityAndCostMetricsDto
{
    public DateTime PeriodStartUtc { get; set; }
    public DateTime PeriodEndUtc { get; set; }
    public int TotalPromptsExecuted { get; set; }
    public int TotalTokensConsumed { get; set; }
    public decimal EstimatedCostUsd { get; set; }
    public decimal MonthlyBudgetCapUsd { get; set; } = 100.00m;
    public decimal BudgetUtilizationRatio => MonthlyBudgetCapUsd > 0 ? EstimatedCostUsd / MonthlyBudgetCapUsd : 0;
    
    public double DirectApprovalRate { get; set; }
    public double HumanEditRate { get; set; }
    public double QualityRejectionRate { get; set; }
    public double SafetyRejectionRate { get; set; }
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M02-028-01`**: Khi `BudgetUtilizationRatio >= 1.0`, API sinh hàng loạt (`GenerateAiBatch`) phải trả về lỗi `AI_MONTHLY_BUDGET_EXCEEDED` (HTTP 429) và không gọi tới LLM provider.
- **`GATE-M02-028-02`**: Chỉ số tỷ lệ phải thỏa mãn phương trình cân bằng: $DAR + HER + RR + SafetyRejection = 100\% \pm 0.01\%$.

### Test Cases
1. **`TC-M02-028-01` (Budget Cap Enforcement)**: Giả lập ngân sách còn 0.00 USD. Gửi yêu cầu sinh batch 10 từ. Kết quả mong đợi: Hệ thống từ chối với mã `AI_MONTHLY_BUDGET_EXCEEDED`.
2. **`TC-M02-028-02` (High Rejection Alert Trigger)**: Giả lập tỷ lệ từ chối $RR = 18\%$ trong 24 giờ. Kết quả mong đợi: Hệ thống phát sinh cảnh báo `AI_QUALITY_DEGRADATION_ALERT` tới kênh quản trị.
3. **`TC-M02-028-03` (DAR Metric Calculation)**: Trong 100 draft: 70 duyệt ngay, 20 sửa rồi duyệt, 10 từ chối. Kết quả mong đợi: $DAR = 70.0\%$, $HER = 20.0\%$, $RR = 10.0\%$.

---

## 4. Đối chiếu Hiện trạng và Findings

- Tích hợp với chính sách quản trị chi phí và quota trong `M12-SPEECH-QUOTA-DEGRADATION-1.0` (`M12-T020` / `D-382`).

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Mermaid Pie chart, DTO, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-404` | Ghi nhận hệ thống chỉ số chất lượng và cơ chế ngân sách trần AI |

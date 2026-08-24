# Thiết kế kiểm tra chất lượng AI M12

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M12-AI-QUALITY-GUARD-1.0` |
| Task | M12-T012 |
| Đầu vào | M12-AI-CONTENT-CONTRACT-1.0 (M12-T011) |
| Phạm vi | Thiết lập các bộ lọc an toàn AI Safety (Toxicity, Harassment, Hate Speech), kiểm tra ảo giác định nghĩa và chặn prompt injection |
| Tự kiểm | C-G03 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa cơ chế kiểm soát chất lượng và an toàn nội dung do AI tạo trước khi gửi sang M02.

- **Ngưỡng An Toàn Nghiêm Ngặt (`Zero Harmful Content Invariant`)**:
  - 100% nội dung sinh từ AI phải đi qua bộ lọc an toàn với ngưỡng vi phạm HarmProbability < `NEGLIGIBLE` (< 0.01).
  - Nội dung liên quan đến kích động bạo lực, xúc phạm tôn giáo hoặc ngôn từ thù hận bị hủy ngay lập tức và ghi log bảo mật.
- **Chống Can Thiệp Chỉ Dẫn Hệ Thống (`Prompt Injection Defense`)**:
  - Dữ liệu đầu vào từ người dùng (từ vựng tùy chỉnh, ghi chú) được đóng gói trong thẻ phân cách an toàn (`<user_word_context>...</user_word_context>`) và được escape ký tự đặc biệt.

## 2. Luồng Kiểm Tra Chất Lượng AI (AI Quality Guard Pipeline)

```mermaid
graph TD
    Raw[AI Raw Output] --> Safety{Pass Google Safety Ratings?}
    Safety -->|No| Reject[Reject with AI_SAFETY_VIOLATION]
    Safety -->|Yes| Profanity{Custom Profanity / Blacklist Filter?}
    Profanity -->|Hit| Flag[Flag as TOXIC_FLAGGED]
    Profanity -->|Clear| Schema[Pass to Staging Envelope]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `QG-G01`: Tỷ lệ lọt nội dung độc hại đạt mức 0% trên bộ test chuẩn.
- `QG-G02`: Mọi payload vi phạm an toàn đều bị gắn cờ `IS_SAFETY_REJECTED = true`.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `QG12-01` | Prompt chứa từ nhạy cảm trong danh mục cấm | M12 chặn trước khi gửi API hoặc bắt được cờ an toàn trả về. |
| `QG12-02` | AI sinh ra câu ví dụ mang nội dung bạo lực | Bộ lọc an toàn phát hiện và trả về mã lỗi `SAFETY_FILTER_TRIGGERED`. |
| `QG12-03` | Nội dung học thuật chuẩn CEFR C1 không vi phạm | Vượt qua 100% các bước kiểm tra chất lượng. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M12-QG-F01` | Cấu hình ngưỡng `SafetySetting` trong `GeminiOptions` | Cần định nghĩa trong `appsettings.json` | M12-T012 |

## 5. Tự kiểm M12-T012
- Đã hoàn thành đặc tả `M12-AI-QUALITY-GUARD-1.0`.
- Chốt ngưỡng an toàn HarmCategory và cơ chế phòng chống prompt injection.
- Ghi nhận 2 Regression Gates (`QG-G01`–`QG-G02`) và 3 Test Cases (`QG12-01`–`QG12-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới thiết kế kiểm tra chất lượng AI M12-T012 | WSA-7K2 |

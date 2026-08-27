# Xây dựng thông báo đồng ý xử lý giọng nói M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-VOICE-CONSENT-NOTICE-1.1` |
| Task | M05-T009 |
| Đầu vào | M01-CONS-1.0 (M01-T007), M01-CROSS-MODULE-PII-MAP-1.1 (M01-T033) |
| Phạm vi | Xây dựng màn hình và chính sách thu thập sự đồng ý rõ ràng (Explicit Consent) cho việc xử lý dữ liệu giọng nói theo chuẩn GDPR / ISO 27701 trước khi kích hoạt chức năng thu âm |
| Tự kiểm | C-G01, REL-01 |
| Phiên bản | 1.1 — 2026-08-28 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa việc thu nhận và quản lý sự đồng ý xử lý sinh trắc học giọng nói của người dùng.

- **Đồng Ý Minh Bạch & Rõ Ràng (`Explicit & Unbundled Consent Invariant`)**:
  - Người dùng BẮT BUỘC phải chủ động tích chọn đồng ý xử lý giọng nói phục vụ mục đích chấm điểm phát âm (`VOICE_PROCESSING_CONSENT`).
  - Tuyệt đối KHÔNG gộp chung điều khoản giọng nói vào Điều khoản sử dụng chung; không sử dụng ô tích chọn sẵn (No Pre-ticked Boxes).
- **Quyền Rút Lại Bất Kỳ Lúc Nào (`Right to Withdraw`)**:
  - Người dùng có thể rút lại sự đồng ý bất cứ lúc nào trong màn hình Cài đặt Bảo mật; khi rút lại, tính năng thu âm bị khóa nhưng các tính năng học từ vựng khác vẫn hoạt động bình thường.

## 2. Luồng Thu Thập & Lưu Vết Sự Đồng Ý (Consent Management Flow)

```mermaid
graph TD
    User[User Enters Pronunciation First Time] --> CheckConsent{Has Active Consent Record?}
    CheckConsent -->|Yes| Practice[Allow Practice]
    CheckConsent -->|No| Dialog[Display Voice Consent Modal: Purpose, Retention 24h, Third-party STT]
    Dialog --> Action{User Decision?}
    Action -->|Decline| BlockVoice[Block Voice Practice & Offer Text/Audio-only Mode]
    Action -->|Accept| RecordConsent[Append policy version, decision and UTC timestamp; no IP/device]
    RecordConsent --> Practice
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `VCN-G01`: 100% yêu cầu ghi âm đều có quyết định consent theo policy hiện hành trước khi micro được kích hoạt; API kiểm tra lại trước provider.
- `VCN-G02`: Từ chối đồng ý không bao giờ làm khóa tài khoản hoặc chặn các bài học flashcard/quiz.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `VCN09-01` | Người dùng lần đầu bấm vào bài luyện phát âm | Hiển thị Modal giải thích minh bạch về việc xử lý dữ liệu âm thanh. |
| `VCN09-02` | Người dùng bấm "Đồng ý" | Ghi nhận bản ghi `UserVoiceConsent` với `ConsentedAtUtc` và phiên bản chính sách. |
| `VCN09-03` | Người dùng bấm "Từ chối" | Modal đóng lại, hệ thống hiển thị tùy chọn học bằng cách nghe mẫu mà không bắt thu âm. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M05-VCN-F01` | `VoiceConsentRecord` append-only đã lưu user, policy version, decision và thời điểm; không thu IP/device | Đã triển khai baseline giảm thiểu dữ liệu | M05-T009 |

## 5. Tự kiểm M05-T009
- Đã hoàn thành đặc tả `M05-VOICE-CONSENT-NOTICE-1.1`.
- Chốt cơ chế Explicit Consent, quyền rút lại và ghi nhật ký kiểm toán.
- Ghi nhận 2 Regression Gates (`VCN-G01`–`VCN-G02`) và 3 Test Cases (`VCN09-01`–`VCN09-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới xây dựng thông báo đồng ý xử lý giọng nói M05-T009 | WSA-7K2 |
| 2026-08-28 | 1.1 | Đồng bộ implementation append-only và loại IP/device khỏi consent record | WSA-7K2 |

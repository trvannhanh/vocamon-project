# Thiết kế xóa và rút lại dữ liệu phát âm M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-VOICE-DATA-ERASURE-WITHDRAWAL-1.0` |
| Task | M05-T039 |
| Đầu vào | M05-VOICE-DATA-LIFECYCLE-MAP-1.0 (M05-T038), M01-ACCOUNT-DELETION-REQUEST-1.0 (M01-T035) |
| Phạm vi | Đặc tả quy trình rút lại quyền đồng ý xử lý giọng nói, xóa khẩn cấp toàn bộ tệp âm thanh đang chờ xử lý và ẩn danh hóa lịch sử điểm số phát âm khi tài khoản bị xóa |
| Tự kiểm | C-G01, REL-01, REL-07 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa việc thực thi quyền được lãng quên (Right to be Forgotten) và rút lại sự đồng ý giọng nói.

- **Rút Lại Đồng Ý Khẩn Cấp (`Immediate Consent Revocation Invariant`)**:
  - Khi người dùng bấm "Rút lại đồng ý xử lý giọng nói", hệ thống BẮT BUỘC:
    1. Vô hiệu hóa `UserVoiceConsent` ngay lập tức (SLA <= 1s).
    2. Quét và xóa ngay lập tức mọi tệp âm thanh tạm thời của `UserId` đó trong S3 Staging (SLA <= 60s).
    3. Hủy bỏ mọi tác vụ STT đang chờ xử lý.
- **Ẩn Danh Hóa Lịch Sử Khi Xóa Tài Khoản (`Anonymization on Account Deletion`)**:
  - Khi tài khoản chuyển sang trạng thái xóa vĩnh viễn (sau 30 ngày grace period), `UserId` trong `UserPronunciationLogs` được thay thế bằng chuỗi Salted SHA-256 ẩn danh để bảo toàn dữ liệu thống kê tổng thể mà không liên kết tới cá nhân.

## 2. Luồng Xử Lý Rút Lại Đồng Ý & Xóa Dữ Liệu (Erasure & Revocation Flow)

```mermaid
graph TD
    UserReq[User Triggers Voice Consent Withdrawal / Account Deletion] --> RevokeDb[Set ConsentStatus = REVOKED in DB]
    RevokeDb --> PublishEvent[Publish VoiceConsentRevokedIntegrationEvent]
    PublishEvent --> PurgeStaging[Worker: Scan S3 Staging for User VoiceAttemptIds -> Delete Objects]
    PublishEvent --> CancelSTT[Abort Pending STT Provider Requests]
    PublishEvent --> Audit[Write Audit Trail to M11 Audit Ledger ACT-M05-39-WITHDRAW]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `VDE-G01`: Mọi tệp âm thanh tạm của người dùng được xóa sạch khỏi S3 Staging trong vòng 60 giây sau khi rút lại đồng ý.
- `VDE-G02`: Sau khi rút lại đồng ý, mọi yêu cầu thu âm mới bị từ chối với mã lỗi `VOICE_CONSENT_REQUIRED`.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `VDE39-01` | Người dùng bấm nút "Rút lại đồng ý" trong màn hình Privacy | Bản ghi consent chuyển sang `REVOKED`, các file tạm trong staging bị xóa ngay lập tức. |
| `VDE39-02` | Người dùng đã rút lại đồng ý cố gắng gọi API thu âm | API trả về HTTP 403 `VOICE_CONSENT_REVOKED`. |
| `VDE39-03` | Tài khoản hoàn tất quy trình xóa tài khoản 30 ngày | Lịch sử điểm số được ẩn danh hóa `UserId = SHA256(UserId + Salt)`. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M05-VDE-F01` | Tạo `VoiceDataCleanupConsumer` lắng nghe `VoiceConsentRevokedIntegrationEvent` | Tự động hóa dọn dẹp hạ tầng | M05-T039 |

## 5. Tự kiểm M05-T039
- Đã hoàn thành đặc tả `M05-VOICE-DATA-ERASURE-WITHDRAWAL-1.0`.
- Chốt cơ chế rút lại đồng ý SLA <= 60s, dọn dẹp staging và ẩn danh hóa lịch sử.
- Ghi nhận 2 Regression Gates (`VDE-G01`–`VDE-G02`) và 3 Test Cases (`VDE39-01`–`VDE39-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới thiết kế xóa và rút lại dữ liệu phát âm M05-T039 | WSA-7K2 |

# Thiết kế kiểm tra và lưu tạm audio M12

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M12-AUDIO-BUFFER-SECURITY-1.0` |
| Task | M12-T019 |
| Đầu vào | M12-PRONUNCIATION-STT-CONTRACT-1.0 (M12-T018), M12-SECRET-INVENTORY-1.0 (M12-T040) |
| Phạm vi | Thiết kế vùng đệm lưu trữ tạm thời (Audio Staging Buffer) cho các file ghi âm giọng nói người dùng, mã hóa lưu trữ, kiểm tra định dạng và chính sách tự động xóa sau 24h |
| Tự kiểm | C-G01, REL-01 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa việc bảo vệ an toàn và quyền riêng tư cho các tệp âm thanh ghi âm giọng nói của người dùng.

- **Vùng Đệm Tạm Thời & Tự Động Xóa (`Ephemeral Storage & Auto-Purge Invariant`)**:
  - File ghi âm giọng nói chỉ được lưu tạm trong S3 Bucket cách ly (`wordsoul-voice-staging`).
  - Toàn bộ file có TTL tối đa 24 giờ và được S3 Lifecycle Rule tự động xóa sạch (Hard Delete).
- **Mã Hóa Lưu Trữ & Magic Byte Validation (`Encryption & Format Guard`)**:
  - 100% file ghi âm được mã hóa khi lưu (Server-Side Encryption AES-256 / SSE-S3).
  - Kiểm tra Magic Bytes đầu tệp để chặn các tệp thực thi độc hại giả dạng định dạng WAV/WebM/MP3.

## 2. Luồng Xử Lý Audio Staging Buffer (Audio Buffer Security Pipeline)

```mermaid
graph TD
    Client[Client App Voice Upload] --> Valid{Magic Bytes & Size <= 5MB?}
    Valid -->|Invalid / Over Size| Reject[Reject HTTP 400 INVALID_AUDIO_PAYLOAD]
    Valid -->|Valid| Encrypt[AES-256 Server-Side Encryption]
    Encrypt --> S3Temp[Store in wordsoul-voice-staging S3]
    S3Temp --> STT[Forward to M12 Pronunciation STT]
    STT --> Scored[Scored Successfully]
    Scored --> AsyncPurge[Queue for S3 Hard Deletion after assessment / 24h TTL]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `ABS-G01`: Không có file ghi âm giọng nói nào tồn tại trong Staging Buffer quá 24 giờ.
- `ABS-G02`: File upload sai định dạng MIME hoặc dung lượng > 5MB bị từ chối ngay lập tức.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `ABS19-01` | Người dùng tải lên file WAV 1.5MB hợp lệ | File được lưu tạm thành công kèm cờ mã hóa AES-256. |
| `ABS19-02` | Tải lên file .exe đổi tên đuôi thành .wav | Hệ thống phát hiện sai Magic Bytes và từ chối `INVALID_FILE_SIGNATURE`. |
| `ABS19-03` | Quét dọn tệp tạm sau 24 giờ | Worker xóa hoàn toàn các file staging đã hết hạn. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M12-ABS-F01` | Thiết lập S3 Bucket Lifecycle Policy `ExpirationInDays = 1` | Đảm bảo auto-purge | M12-T019 |

## 5. Tự kiểm M12-T019
- Đã hoàn thành đặc tả `M12-AUDIO-BUFFER-SECURITY-1.0`.
- Chốt cơ chế Staging Buffer, TTL 24h, mã hóa AES-256 và Magic Byte validation.
- Ghi nhận 2 Regression Gates (`ABS-G01`–`ABS-G02`) và 3 Test Cases (`ABS19-01`–`ABS19-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới thiết kế kiểm tra và lưu tạm audio M12-T019 | WSA-7K2 |

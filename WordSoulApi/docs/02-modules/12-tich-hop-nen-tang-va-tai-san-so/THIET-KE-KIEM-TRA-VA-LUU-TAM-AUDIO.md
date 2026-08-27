# Thiết kế kiểm tra và buffer audio M12

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M12-AUDIO-BUFFER-SECURITY-1.1` |
| Task | M12-T019 |
| Đầu vào | M12-PRONUNCIATION-STT-CONTRACT-1.0 (M12-T018), M05-VOICE-DATA-LIFECYCLE-MAP-1.1 (M05-T038) |
| Phạm vi | Buffer raw learner audio trong memory, validation trước provider và cấm durable staging cho lát phát âm an toàn |
| Phiên bản | 1.1 — 2026-08-28 |

## 1. Invariant

- Raw learner audio chỉ tồn tại trong browser/process memory cho một assessment request; không tạo S3/MinIO/blob/file/queue payload hoặc database column.
- API chấp nhận tối đa 2 MB và chỉ WebM/Opus, Ogg/Opus hoặc WAV khi MIME khớp magic bytes. Từ đơn dài 0,5–6 giây; cụm/câu dài 1–15 giây.
- Fingerprint phục vụ idempotency được lưu; raw bytes và raw provider response không được lưu/log.
- Retry mạng giữ cùng `AudioAttemptId` và payload fingerprint. Cùng ID khác payload trả `IDEMPOTENCY_CONFLICT`.
- Provider adapter nhận buffer sau consent/scope/format/quota gate. Fake provider không egress; live provider phụ thuộc C0-T002/D-010 và vendor retention evidence.

## 2. Pipeline

```mermaid
flowchart LR
    U[Multipart upload <= 2 MB] --> G{Consent, scope, MIME/magic, duration}
    G -->|invalid| R[Reject before provider]
    G -->|valid| M[Memory buffer + fingerprint]
    M --> P[Provider adapter]
    P --> N[Normalized result only]
    R --> D[Dispose buffer]
    P --> D
```

ASP.NET/framework có thể dùng buffering nội bộ ngoài application code. Production hosting phải cấu hình không spill request body nhạy cảm ra disk; nếu platform không bảo đảm được thì endpoint fail-closed hoặc dùng encrypted ephemeral volume với delete-on-close đã được kiểm thử và ghi thành phiên bản contract mới.

## 3. Regression gates

- `ABS-G01`: current EF model không có `AzureRawResponse`, raw audio/blob/path/URL field cho `PronunciationAttempt`.
- `ABS-G02`: MIME giả, quá 2 MB hoặc duration ngoài biên bị từ chối trước provider.
- `ABS-G03`: success, failure, cancellation và timeout đều không để lại durable raw audio/provider payload.
- `ABS-G04`: log chỉ chứa attempt ID, provider/status/latency/error code allowlist; không có audio/reference/body.

| Case | Kết quả bắt buộc |
|---|---|
| WAV/WebM/Ogg hợp lệ | Validate và chuyển buffer memory tới provider |
| File executable đổi đuôi | Reject do MIME/magic mismatch |
| Request quá giới hạn | Reject trước allocation/provider ở boundary sớm nhất khả thi |
| Provider timeout | Technical failure, không score và không raw payload persisted |
| Exact retry | Trả attempt cũ, provider không bị gọi lần hai |

## 4. Trạng thái runtime

Implementation safe slice dùng `MemoryStream`/`byte[]` và current EF model chỉ lưu metadata/kết quả chuẩn hóa. Không có bucket lifecycle cần vận hành. Azure adapter chưa được phép staging/live; fake provider là mặc định Development/Test.

## 5. Lịch sử

| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Bản nháp S3 staging mã hóa, TTL 24 giờ | WSA-7K2 |
| 2026-08-28 | 1.1 | Chuyển sang memory-only buffer, giới hạn 2 MB và cấm durable raw audio/provider payload | WSA-7K2 |

# Chuẩn hóa định dạng và dung lượng bản ghi

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-RECORDING-FORMAT-PAYLOAD-1.1` |
| Task | `M05-T013` |
| Đầu vào | `C0-T003`, `M05-T012`, `M12` (`M12-AUDIO-BUFFER-SECURITY-1.1`); release phụ thuộc `C0-T002` |
| Phạm vi | Chuẩn hóa định dạng nén âm thanh, tần số lấy mẫu (Sample Rate), số kênh (Channels), dung lượng tối đa và kiểm tra magic byte |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.1 — 2026-08-28 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Approved Audio Encodings**: Hệ thống hỗ trợ 3 định dạng nén chuẩn trình duyệt:
   - `audio/webm;codecs=opus` (Ưu tiên số 1 cho Web Chrome/Firefox/Edge).
   - `audio/ogg;codecs=opus` (container thay thế khi browser hỗ trợ).
   - `audio/wav` (fallback PCM; provider adapter có thể yêu cầu chuẩn hẹp hơn trước khi egress).
2. **Payload Size Cap**: Dung lượng tối đa của một tệp âm thanh gửi lên API không được vượt quá `MaxPayloadSizeBytes = 2,097,152` (2.0 MB).
3. **Magic Byte & MIME Enforcement**: Mọi tệp tải lên bắt buộc phải được kiểm tra tính hợp lệ của Header Magic Byte tại backend để loại bỏ giả mạo định dạng (Content-Type spoofing).

---

## 2. Thông Số Kỹ Thuật Chuẩn Hóa

| Tham số | Giá trị chuẩn hóa | Ghi chú |
|---|---|---|
| Sample Rate | 16,000 Hz (16 kHz) hoặc 48,000 Hz | Tối ưu cho AI Speech Recognition |
| Channels | 1 (Mono) | Tự động chuyển đổi mono trước khi gửi |
| Bitrate | 32 kbps – 64 kbps (Opus) | Đảm bảo chất lượng âm vị |
| Dung lượng tối đa | 2.0 MB | Đủ cho bản thu 15s |

```mermaid
flowchart TD
    ClientAudio[Audio Blob từ Client] --> CheckSize{Dung lượng <= 2MB?}
    CheckSize -- Không --> RejectSize[HTTP 413: PAYLOAD_TOO_LARGE]
    
    CheckSize -- Có --> CheckMime{MIME Type hợp lệ?}
    CheckMime -- Không --> RejectMime[HTTP 415: UNSUPPORTED_MEDIA_TYPE]
    
    CheckMime -- Có --> ServerCheck[Gửi lên API Gateway]
    ServerCheck --> MagicByteCheck{Header Magic Byte khớp?}
    MagicByteCheck -- Không --> RejectMagic[HTTP 400: INVALID_AUDIO_SIGNATURE]
    MagicByteCheck -- Có --> MemoryBuffer[Giữ trong process memory cho một request]
    MemoryBuffer --> Purge[Thả buffer khi hoàn tất, timeout, hủy hoặc rút consent]
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M05-013-01`**: Mọi file tải lên có dung lượng $> 2.0\text{ MB}$ phải bị từ chối ngay lập tức với HTTP 413.
- **`GATE-M05-013-02`**: Tệp văn bản hoặc binary giả dạng `audio/webm` phải bị phát hiện và chặn lại bởi hàm kiểm tra Magic Byte Header.

### Test Cases
1. **`TC-M05-013-01` (Valid WebM Upload)**: Gửi file WebM/Opus chuẩn 150KB. Kết quả mong đợi: HTTP 200, Magic Byte hợp lệ, chuyển tiếp tới STT pipeline.
2. **`TC-M05-013-02` (Exceeded Size Rejection)**: Gửi file audio 3.5MB. Kết quả mong đợi: HTTP 413 `Payload Too Large`.
3. **`TC-M05-013-03` (Magic Byte Spoofing Attack)**: Đổi tên file `payload.exe` thành `audio.webm` với header `audio/webm`. Kết quả mong đợi: HTTP 400 `INVALID_AUDIO_SIGNATURE`.

---

## 4. Đối chiếu Hiện trạng và Findings

- Ăn khớp với `M12-AUDIO-BUFFER-SECURITY-1.1` (`M12-T019` / `D-381`): zero durable raw-audio persistence, không object key hoặc presigned URL.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Bảng thông số, Mermaid, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-407` | WebM/Opus, Ogg/Opus hoặc WAV; MIME/magic khớp, <= 2 MB và memory-only |

## 6. Lịch sử

| Ngày | Phiên bản | Thay đổi |
|---|---|---|
| 2026-08-28 | 1.1 | Đồng bộ implementation: bỏ AAC/S3 staging, thêm Ogg và zero durable raw-audio persistence |

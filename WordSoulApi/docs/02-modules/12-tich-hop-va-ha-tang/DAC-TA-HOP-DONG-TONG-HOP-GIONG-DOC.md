# Đặc tả hợp đồng tổng hợp giọng đọc M12

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M12-TTS-INTEGRATION-CONTRACT-1.0` |
| Task | M12-T017 |
| Đầu vào | M12-ASSET-CATALOG-1.0 (M12-T021), M02-VOCAB-DICT-1.0 (M02-T001) |
| Phạm vi | Đặc tả giao tiếp với dịch vụ Text-to-Speech (Azure Neural Voice / Google TTS), chuẩn hóa tham số giọng đọc (Accent: US/UK, Gender: Neutral, Speed: 1.0x), mã hóa tệp âm thanh MP3 và khử trùng lặp |
| Tự kiểm | C-G01, C-G02 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa việc tổng hợp âm thanh giọng đọc chuẩn cho các mục từ vựng.

- **Khử Trùng Lặp Theo Mã Băm Nội Dung (`Audio Deduplication Invariant`)**:
  - Mã băm SHA-256 được tính toán dựa trên `SHA256(Text + VoiceName + Speed + Pitch)`.
  - Nếu tệp âm thanh tương ứng đã tồn tại trong S3 CDN, M12 trả về URL có sẵn mà không gọi lại TTS Provider.
- **Chuẩn Hóa Định Dạng Âm Thanh (`Audio Format Standardization`)**:
  - Định dạng xuất: `MP3`, bitrate `64 kbps mono`, sample rate `24 kHz` để tối ưu dung lượng tải trên mạng di động.

## 2. Luồng Tổng Hợp Giọng Đọc (TTS Synthesis Pipeline)

```mermaid
graph TD
    Req[TTS Synthesis Request: Text, Voice, Accent] --> Hash[Compute SHA-256 Checksum]
    Hash --> Check{Audio Exists in S3/CDN?}
    Check -->|Yes| FastRet[Return Existing Public Audio URL SLA < 5ms]
    Check -->|No| Provider[Call Azure/Google TTS API]
    Provider --> Opt[Validate MP3 & Normalize Volume]
    Opt --> Upload[Upload to Public S3 Audio Bucket]
    Upload --> Asset[Register AssetId & RightsCleared = true]
    Asset --> Ret[Return New Audio URL]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `TTS-G01`: 100% tệp âm thanh sinh ra có bitrate đúng chuẩn MP3 64kbps và dung lượng <= 250KB cho từ đơn.
- `TTS-G02`: Yêu cầu tổng hợp trùng lặp không tạo tệp mới trên S3.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `TTS17-01` | Yêu cầu sinh âm thanh cho từ "eloquent" (giọng US Female) | Nhận về URL âm thanh chuẩn, lưu metadata `VoiceName = en-US-JennyNeural`. |
| `TTS17-02` | Gọi lại chính xác request trên sau 1 phút | Hệ thống trả về URL cũ từ CDN, số lượt gọi TTS Provider không đổi. |
| `TTS17-03` | TTS Provider gặp lỗi 503 Service Unavailable | Trả về lỗi `TTS_SYNTHESIS_FAILED`, client chuyển sang fallback Web Speech API. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M12-TTS-F01` | Tạo `AzureTtsGatewayAdapter` trong Infrastructure | Tích hợp Azure Cognitive Services SDK | M12-T017 |

## 5. Tự kiểm M12-T017
- Đã hoàn thành đặc tả `M12-TTS-INTEGRATION-CONTRACT-1.0`.
- Chốt thuật toán SHA-256 deduplication, chuẩn định dạng MP3 64kbps và Azure Neural Voice settings.
- Ghi nhận 2 Regression Gates (`TTS-G01`–`TTS-G02`) và 3 Test Cases (`TTS17-01`–`TTS17-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới đặc tả hợp đồng tổng hợp giọng đọc M12-T017 | WSA-7K2 |

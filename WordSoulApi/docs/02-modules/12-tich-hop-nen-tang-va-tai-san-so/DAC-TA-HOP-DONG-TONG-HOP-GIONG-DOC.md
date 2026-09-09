# Đặc tả hợp đồng tổng hợp giọng đọc M12

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M12-TTS-INTEGRATION-CONTRACT-1.1` |
| Task | M12-T017 |
| Đầu vào | M12-ASSET-CATALOG-1.0 (M12-T021), M02-VOCAB-DICT-1.0 (M02-T001) |
| Phạm vi | Hợp đồng provider-neutral cho Text-to-Speech, Azure Neural Voice adapter đầu tiên, giọng US/UK allowlist, MP3 chuẩn hóa và khử trùng lặp |
| Tự kiểm | C-G01, C-G02 |
| Phiên bản | 1.1 — 2026-09-09 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa việc tổng hợp âm thanh giọng đọc chuẩn cho các mục từ vựng.

- **Khử Trùng Lặp Theo Mã Băm Nội Dung (`Audio Deduplication Invariant`)**:
  - Mã băm SHA-256 được tính từ text đã chuẩn hóa, `VoiceName`, `Speed`, `Pitch`, contract version và audio profile.
  - Nếu blob theo checksum đã tồn tại, M12 trả URL cùng metadata gốc mà không gọi lại TTS provider.
- **Chuẩn Hóa Định Dạng Âm Thanh (`Audio Format Standardization`)**:
  - Định dạng xuất: `MP3`, Azure-native `48 kbps mono`, sample rate `24 kHz`. Baseline 64 kbps cũ được thay vì Azure Speech SDK không có profile MP3 24 kHz/64 kbps; không khai metadata khác byte format thực tế.
  - Audio từ đơn tối đa 250 KB; magic bytes không phải MP3 hoặc vượt giới hạn không được lưu.
  - Voice allowlist hiện gồm `en-US-JennyNeural` và `en-GB-SoniaNeural`; speed `[0.5, 2.0]`, pitch `[-50%, +50%]`, text tối đa 500 ký tự và không có control character.

## 2. Luồng Tổng Hợp Giọng Đọc (TTS Synthesis Pipeline)

```mermaid
graph TD
    Req[TTS Synthesis Request: Text, Voice, Speed, Pitch] --> Validate[Validate input and voice allowlist]
    Validate --> Hash[Compute versioned SHA-256 checksum]
    Hash --> Check{Audio exists in Azure Blob?}
    Check -->|Yes| FastRet[Return Existing Public Audio URL SLA < 5ms]
    Check -->|No| Provider[Call Azure/Google TTS API]
    Provider --> Opt[Validate MP3 magic and word size]
    Opt --> Upload[Conditional create by checksum]
    Upload --> Asset[Return URL and safe metadata]
    Asset --> Ret[Return New Audio URL]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `TTS-G01`: Output dùng profile MP3 24 kHz/48 kbps mono và dung lượng <= 250KB cho từ đơn.
- `TTS-G02`: Yêu cầu tổng hợp trùng lặp không tạo blob mới và không gọi provider lần hai khi asset đã tồn tại.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `TTS17-01` | Yêu cầu sinh âm thanh cho từ "eloquent" (giọng US Female) | Nhận về URL âm thanh chuẩn, lưu metadata `VoiceName = en-US-JennyNeural`. |
| `TTS17-02` | Gọi lại request đồng nhất sau khi chuẩn hóa whitespace | Hệ thống trả URL/checksum/provider metadata cũ, số lượt gọi TTS provider không đổi. |
| `TTS17-03` | TTS Provider gặp lỗi 503 Service Unavailable | Trả về lỗi `TTS_SYNTHESIS_FAILED`, client chuyển sang fallback Web Speech API. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M12-TTS-F01` | Tạo `AzureTtsGatewayAdapter` trong Infrastructure | Tích hợp Azure Cognitive Services SDK | M12-T017 |

### 4.1. Hiện thực local 2026-09-09

- `ITtsSynthesisService` là boundary application; `ITtsAudioProvider` và `ITtsAssetStore` tách SDK/provider khỏi logic hợp đồng.
- `TtsSynthesisService` validate input, tính identity SHA-256, chống gọi trùng đồng thời bằng lock stripes hữu hạn, kiểm tra Blob trước provider và kiểm tra MP3 trước conditional upload.
- `AzureTtsAudioProvider` tạo SSML đã escape, dùng `Audio24Khz48KBitRateMonoMp3` và trả provider/version. `AzureBlobTtsAssetStore` dùng đường dẫn `tts/{requestChecksum}.mp3`, `If-None-Match: *` và metadata checksum/provider/contract để chống tạo asset lặp cả khi có race nhiều instance.
- `DisabledTtsSynthesisService` là mặc định no-egress. Azure provider/storage chỉ được đăng ký khi `TtsLiveEnabled=true` và `C0T002Satisfied=true`; credential không nằm trong contract, log hoặc Git.
- Luồng tạo học liệu dùng `AssetUrl` khi synthesis thành công; trạng thái disabled/technical failure để URL rỗng nhưng không chặn nội dung thủ công.
- Asset catalog/rights lifecycle đầy đủ vẫn thuộc M12-T021; staging/live provider evidence vẫn thuộc `C0-T002`.

## 5. Tự kiểm M12-T017
- Đã hoàn thành đặc tả và hiện thực local `M12-TTS-INTEGRATION-CONTRACT-1.1`.
- Chốt SHA-256 versioned deduplication, MP3 24 kHz/48 kbps mono đúng profile Azure, provider-neutral boundary và release gate.
- Ghi nhận 2 Regression Gates (`TTS-G01`–`TTS-G02`) và 3 Test Cases (`TTS17-01`–`TTS17-03`).
- Local đạt solution build, 819 unit và 85 integration; không test nào gọi Azure hoặc cần credential. Provider/Blob thật và SLA tiếp tục chờ `C0-T002`.

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới đặc tả hợp đồng tổng hợp giọng đọc M12-T017 | WSA-7K2 |
| 2026-09-09 | 1.1 | Hiện thực provider-neutral TTS, checksum/dedup, Azure adapters, no-egress default và sửa audio profile sang định dạng SDK hỗ trợ | Codex |

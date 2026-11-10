# Chuẩn hóa dữ liệu mẫu phát âm M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-AUDIO-MODEL-DATA-1.0` |
| Task | M05-T006 |
| Đầu vào | M02-VOCAB-DICT-1.0 (M02-T001), M12-TTS-INTEGRATION-CONTRACT-1.0 (M12-T017) |
| Phạm vi | Đặc tả cấu trúc dữ liệu âm thanh mẫu (Audio Sample Model DTO), lưu trữ biểu đồ dạng sóng (Waveform Peaks), nhịp đọc (Tempo) và đánh dấu trọng âm |
| Tự kiểm | C-G01, C-G02 |
| Phiên bản | 1.1 — 2026-08-27 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa mô hình dữ liệu âm thanh mẫu để hỗ trợ giao diện luyện phát âm trực quan.

- **Cấu Trúc Dữ Liệu Ngữ Âm Đầy Đủ (`Complete Phonetic Model Schema`)**:
  - Dữ liệu mẫu BẮT BUỘC bao gồm:
    - `AudioUrl`: Đường dẫn HTTPS tới tài sản gốc đã xác minh; giữ đúng MIME WAV/OGG, không đổi đuôi hoặc ép MP3.
    - `IpaTranscript`: Ký hiệu phiên âm chuẩn (ví dụ: `/kənˈvɪn.sɪŋ/`).
    - `PrimaryStressIndex`: Vị trí âm tiết mang trọng âm chính (1-indexed).
    - `WaveformPeaks`: Mảng 50 giá trị [0, 100] đại diện biên độ sóng âm để vẽ visualizer.
    - `DurationMs`: Tổng thời lượng mẫu âm thanh.
- **Provenance bắt buộc**: `DataVersion`, trang nguồn, SHA-1 tệp gốc, nguồn chứng minh accent và phiên bản thuật toán waveform phải đi cùng DTO.
- **Không suy đoán âm vị**: `Phonemes` chỉ có dữ liệu khi tồn tại forced-alignment evidence; chưa có thì trả danh sách rỗng, không chia đều thời lượng.
- **Tính Bất Biến Của Mẫu Gốc (`Immutable Reference Audio`)**:
  - Mẫu âm thanh gốc không được phép thay đổi giữa chừng khi người học đang trong phiên luyện.

## 2. Mô hình Dữ Liệu Âm Thanh Mẫu (Model Audio DTO)

```mermaid
classDiagram
    class AudioModelSampleDto {
        +Guid VocabularyId
        +string Headword
        +string AccentCode "en-US | en-GB"
        +string IpaTranscript
        +int PrimaryStressIndex
        +int DurationMs
        +string AudioUrl
        +string MimeType
        +List~int~ WaveformPeaks
        +List~PhonemeTimingDto~ Phonemes
        +AudioModelProvenanceDto Provenance
    }
    class PhonemeTimingDto {
        +string PhonemeSymbol
        +int StartTimeMs
        +int EndTimeMs
    }
    AudioModelSampleDto *-- PhonemeTimingDto
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `AMD-G01`: 100% mục từ luyện phát âm đều có mảng `WaveformPeaks` hợp lệ để vẽ dạng sóng.
- `AMD-G02`: Thời lượng âm thanh `DurationMs` luôn lớn hơn 200ms và nhỏ hơn 15000ms cho từ đơn/cụm từ.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `AMD06-01` | Lấy dữ liệu mẫu cho từ "extraordinary" | Trả về đủ IPA, trọng âm ở âm tiết 2, mảng 50 điểm waveform và link CDN. |
| `AMD06-02` | Mẫu âm thanh có thời lượng 0ms (lỗi tệp) | Bị từ chối tại validator với lỗi `INVALID_AUDIO_SAMPLE_DURATION`. |
| `AMD06-03` | Yêu cầu giọng UK cho từ có sẵn cả US và UK | Trả về đúng `AudioUrl` và IPA của giọng Anh - Anh. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M05-AMD-F01` | `AudioModelWaveformExtractor` giải mã WAV/MP3 về PCM và `PronunciationWaveformPeaks` tạo đúng 50 điểm theo thuật toán versioned | Đã xử lý; binary chỉ tồn tại tạm lúc tiền xử lý, không vào Git/database | M05-T006 |

## 5. Tự kiểm M05-T006
- Đã triển khai `M05-AUDIO-MODEL-DATA-1.1` ở API và type contract learner web.
- Chốt DTO mẫu phát âm, waveform peaks, phoneme timings, stress index và provenance; mapper fail-closed khi content/rights/checksum lệch.
- Catalog 20 từ có accent en-US được chứng minh tại nguồn, duration từ Commons API và waveform 50 điểm tính từ PCM; không lưu binary.
- Ghi nhận 2 Regression Gates (`AMD-G01`–`AMD-G02`) và 3 Test Cases (`AMD06-01`–`AMD06-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới chuẩn hóa dữ liệu mẫu phát âm M05-T006 | WSA-7K2 |
| 2026-08-27 | 1.1 | Triển khai DTO/validator/extractor, provenance và catalog 20 mẫu en-US fail-closed | WSA-7K2 |

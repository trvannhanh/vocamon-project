# Đặc tả hợp đồng chấm phát âm M12

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M12-PRONUNCIATION-STT-CONTRACT-1.0` |
| Task | M12-T018 |
| Đầu vào | M12-CONTRACT-1.0 (M12-T004), M12-RESULT-1.0 (M12-T005) |
| Phạm vi | Đặc tả giao thức gửi bản thu âm và nhận kết quả đánh giá phát âm đa chiều từ Speech Assessment Engine (Azure Speech Pronunciation Assessment / Custom STT) |
| Tự kiểm | C-G02 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa giao tiếp kỹ thuật giữa M05 và M12 Pronunciation Assessment Gateway.

- **Đánh Giá Phát Âm Đa Chiều (`Multi-Dimensional Scoring Invariant`)**:
  - Kết quả đánh giá BẮT BUỘC bao gồm 4 chỉ số chuẩn thang điểm [0, 100]:
    - `AccuracyScore`: Độ chính xác ngữ âm từng âm vị (Phoneme level).
    - `FluencyScore`: Độ trôi chảy, nhịp điệu và ngắt nghỉ.
    - `CompletenessScore`: Tỷ lệ đọc đủ các từ trong cụm/câu.
    - `PronScore`: Điểm số tổng hợp có trọng số.
- **Phân Tách Lỗi Kỹ Thuật vs Điểm Kém (`Technical Failure Separation`)**:
  - Nếu kết quả trả về `ConfidenceScore < 0.5` hoặc audio bị nhiễu/vỡ âm, M12 BẮT BUỘC trả về trạng thái `ASSESSMENT_UNRELIABLE` kèm mã lỗi kỹ thuật; tuyệt đối KHÔNG chấm điểm 0 vào lịch sử học của người dùng.

## 2. Mô hình Dữ Liệu Chấm Phát Âm (Speech Assessment DTO Schema)

```mermaid
graph TD
    M05[M05 Voice Audio Stream] --> M12[M12 Pronunciation Adapter]
    M12 --> Provider[Azure Speech Assessment API]
    Provider --> Raw[Raw Phoneme-level N-Best Result]
    Raw --> Eval{Confidence >= 0.5 & Audio Clean?}
    Eval -->|No| Err[Return ASSESSMENT_UNRELIABLE / AUDIO_QUALITY_ISSUE]
    Eval -->|Yes| Parse[Map to PronunciationAssessmentResultDto]
    Parse --> Score[Accuracy, Fluency, Completeness, Words Array with Phonemes]
    Score --> M05Out[Deliver to M05 Engine]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `STT-G01`: 100% kết quả thành công chứa mảng chi tiết âm vị `PhonemeScores` để hỗ trợ hiển thị âm sai cho người học.
- `STT-G02`: Lỗi kết nối mạng hoặc lỗi Provider không làm giảm điểm Streak của người học.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `STT18-01` | Gửi audio phát âm từ "cat" đúng chuẩn | Nhận về `PronScore = 95`, `AccuracyScore = 96`, đầy đủ 3 âm vị `/k/`, `/æ/`, `/t/`. |
| `STT18-02` | Người dùng phát âm sai âm cuối /t/ thành /s/ | Trả về `AccuracyScore` giảm, âm vị `/t/` bị đánh dấu `IsError = true`. |
| `STT18-03` | Audio bị mất tín hiệu âm thanh giữa chừng | Nhận về mã lỗi `AUDIO_TRUNCATED`, không tính vào điểm số học tập. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M12-STT-F01` | Tạo `AzureSpeechAssessmentAdapter` hỗ trợ `PronunciationAssessmentConfig` | Chuẩn hóa integration | M12-T018 |

## 5. Tự kiểm M12-T018
- Đã hoàn thành đặc tả `M12-PRONUNCIATION-STT-CONTRACT-1.0`.
- Chốt 4 chiều đánh giá điểm, phân tách lỗi kỹ thuật và cấu trúc mảng âm vị.
- Ghi nhận 2 Regression Gates (`STT-G01`–`STT-G02`) và 3 Test Cases (`STT18-01`–`STT18-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới đặc tả hợp đồng chấm phát âm M12-T018 | WSA-7K2 |

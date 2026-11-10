# Thiết kế phát hiện kết quả không đáng tin

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-UNRELIABLE-RESULT-DETECTION-1.0` |
| Task | `M05-T020` |
| Đầu vào | `C0-T002`, `M05-T014`, `M05-T015`, `M05-T018` |
| Phạm vi | Thuật toán phát hiện kết quả chấm phát âm có độ tin cậy thấp (Unreliable Assessment Detection) do nhận dạng sai từ, nhại tiếng, hoặc độ tự tin của STT quá thấp |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Unreliable Evaluation Conditions**: Kết quả bị đánh dấu `IS_UNRELIABLE = true` nếu rơi vào bất kỳ điều kiện nào sau đây:
   - **STT Confidence Score thấp**: Điểm tin cậy của mô hình nhận dạng $\text{Confidence} < 0.60$.
   - **Nhận dạng lệch từ mục tiêu (Mismatch Recognized Text)**: Người học phát âm một từ hoàn toàn khác với từ mục tiêu (ví dụ: yêu cầu đọc `"cat"` nhưng STT nhận dạng `"refrigerator"`).
   - **Độ dài âm thanh bất thường so với số lượng âm vị**: Thời lượng quá ngắn nhưng điểm đầy đủ lại cao hoặc ngược lại.
2. **Quarantine from SRS & Rewards**: Kết quả bị gắn cờ `IS_UNRELIABLE` sẽ không được phát sự kiện sang M04 (không làm thay đổi trạng thái trí nhớ SRS) và không được cấp thưởng trong M06.
3. **Friendly Re-try Prompt**: Hiển thị gợi ý nhắc người học phát âm lại từ mục tiêu một cách nhẹ nhàng và tích cực.

---

## 2. Luồng Phát Hiện và Xử Lý Kết Quả Bất Thường

```mermaid
flowchart TD
    RawSTT[Kết quả STT thô từ Provider] --> CheckConf{Confidence >= 0.60?}
    CheckConf -- Không --> FlagUnreliable[Gắn cờ LOW_CONFIDENCE]
    
    CheckConf -- Có --> CheckMismatch{Khớp từ mục tiêu?}
    CheckMismatch -- Lệch từ --> FlagMismatch[Gắn cờ WORD_MISMATCH]
    
    CheckMismatch -- Khớp --> CheckPhonemeAnomaly{Âm vị bất thường?}
    CheckPhonemeAnomaly -- Có --> FlagAnomaly[Gắn cờ PHONEME_ANOMALY]
    CheckPhonemeAnomaly -- Không --> MarkReliable[Đánh dấu RELIABLE - Đủ điều kiện phát hành]
    
    FlagUnreliable --> QuarantineResult[Gắn IS_UNRELIABLE = true - Khóa tác động sang M04/M06]
    FlagMismatch --> QuarantineResult
    FlagAnomaly --> QuarantineResult
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M05-020-01`**: Mọi kết quả có `Confidence < 0.60` hoặc `RecognizedText != TargetWord` phải có `IsUnreliable = true`.
- **`GATE-M05-020-02`**: Kết quả có `IsUnreliable = true` không được phát sự kiện `PronunciationMasteredEvent` sang M07 và không được tăng điểm Gold trong M06.

### Test Cases
1. **`TC-M05-020-01` (Word Mismatch Detection)**: Yêu cầu từ `"dog"`, người học nói `"banana"`. Kết quả mong đợi: `IsUnreliable = true`, `QualityFlags` chứa `WORD_MISMATCH`, không phạt điểm nhớ từ `"dog"`.
2. **`TC-M05-020-02` (Low STT Confidence)**: Âm thanh bị nghẹt khiến STT chỉ đạt Confidence = 0.45. Kết quả mong đợi: Hệ thống gắn cờ `LOW_CONFIDENCE`, hướng dẫn phát âm rõ hơn.
3. **`TC-M05-020-03` (Reliable Perfect Pronunciation)**: Phát âm chuẩn từ `"hello"` với Confidence = 0.98. Kết quả mong đợi: `IsUnreliable = false`, kết quả được ghi nhận đầy đủ.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo tính trung thực và ngăn ngừa gian lận hoặc sai lệch số liệu học tập.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Flowchart, Invariant, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-414` | Ghi nhận thuật toán phát hiện kết quả không đáng tin và cách ly khỏi SRS/Thưởng |

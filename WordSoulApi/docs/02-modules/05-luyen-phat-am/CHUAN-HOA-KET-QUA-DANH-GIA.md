# Chuẩn hóa kết quả đánh giá

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-PRONUNCIATION-EVAL-RESULT-1.0` |
| Task | `M05-T018` |
| Đầu vào | `C0-T002`, `M05-T017`, `M12` |
| Phạm vi | Chuẩn hóa cấu trúc kết quả trả về của máy chấm phát âm bao gồm 4 chiều điểm số, danh sách âm vị chi tiết và phân loại cấp độ thành thạo |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Four-Dimension Score Normalization**: Mọi điểm số thành phần và tổng thể đều được chuẩn hóa về thang điểm số nguyên $[0, 100]$:
   - **PronScore (Tổng điểm phát âm)**: Điểm trung bình gia quyền từ các chiều.
   - **AccuracyScore (Độ chính xác âm vị)**: Đo lường độ chuẩn khớp của từng phoneme so với IPA chuẩn.
   - **FluencyScore (Độ lưu loát)**: Đo lường nhịp điệu, ngắt nghỉ và sự trôi chảy.
   - **CompletenessScore (Độ đầy đủ)**: Đảm bảo không bị nuốt âm, rụng đuôi từ (ending sounds).
2. **Phoneme-Level Breakdown**: Trả về mảng chi tiết từng âm vị (`PhonemeEvaluationDto`) bao gồm ký hiệu IPA, điểm độ chính xác $[0, 100]$, và cờ lỗi (`ErrorType = None | Mispronounced | Omission | Insertion`).
3. **Proficiency Tier Classification**: Phân loại kết quả thành 4 bậc:
   - `MASTERED` ($\ge 85$) — Đạt chuẩn xuất sắc.
   - `GOOD` ($70 \le \text{Score} < 85$) — Đạt yêu cầu.
   - `NEEDS_PRACTICE` ($50 \le \text{Score} < 70$) — Cần luyện thêm âm yếu.
   - `SUBSTANDARD` ($< 50$) — Chưa đạt.

---

## 2. DTO Kết Quả Đánh Giá Chuẩn Hóa

```mermaid
classDiagram
    class PronunciationEvaluationResponseDto {
        +Guid AudioAttemptId
        +string CanonicalWord
        +string TargetAccent
        +int OverallPronScore
        +int AccuracyScore
        +int FluencyScore
        +int CompletenessScore
        +string ProficiencyTier
        +List~PhonemeEvaluationDto~ Phonemes
        +List~string~ QualityFlags
        +DateTime EvaluatedAtUtc
    }
    class PhonemeEvaluationDto {
        +string PhonemeIpa
        +int AccuracyScore
        +string ErrorType
        +int StartTimeMs
        +int EndTimeMs
    }
    PronunciationEvaluationResponseDto --> PhonemeEvaluationDto
```

```csharp
public class PronunciationEvaluationResponseDto
{
    public Guid AudioAttemptId { get; set; }
    public string CanonicalWord { get; set; } = string.Empty;
    public string TargetAccent { get; set; } = "en-US";
    
    public int OverallPronScore { get; set; } // 0..100
    public int AccuracyScore { get; set; }     // 0..100
    public int FluencyScore { get; set; }      // 0..100
    public int CompletenessScore { get; set; } // 0..100
    public string ProficiencyTier { get; set; } = "NEEDS_PRACTICE"; // MASTERED, GOOD, NEEDS_PRACTICE, SUBSTANDARD
    
    public List<PhonemeEvaluationDto> Phonemes { get; set; } = new();
    public List<string> QualityFlags { get; set; } = new();
    public DateTime EvaluatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class PhonemeEvaluationDto
{
    public string PhonemeIpa { get; set; } = string.Empty;
    public int AccuracyScore { get; set; }
    public string ErrorType { get; set; } = "None"; // None, Mispronounced, Omission, Insertion
    public int StartTimeMs { get; set; }
    public int EndTimeMs { get; set; }
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M05-018-01`**: Mọi điểm số trong response phải nằm trong khoảng hợp lệ $[0, 100]$.
- **`GATE-M05-018-02`**: Quy tắc phân tầng `ProficiencyTier` phải ánh xạ chính xác theo bảng ngưỡng điểm chốt.

### Test Cases
1. **`TC-M05-018-01` (Score In-Range Validation)**: Kiểm tra kết quả trả về cho 50 từ ngẫu nhiên. Kết quả mong đợi: Toàn bộ điểm số thuộc $[0, 100]$, không có giá trị âm hay $>100$.
2. **`TC-M05-018-02` (Tier Mapping Mastered)**: Điểm `OverallPronScore = 92`. Kết quả mong đợi: `ProficiencyTier = "MASTERED"`.
3. **`TC-M05-018-03` (Phoneme Detail Consistency)**: Từ `"cat"` gồm 3 âm vị `/k/`, `/æ/`, `/t/`. Kết quả mong đợi: Mảng `Phonemes` có đúng 3 phần tử với đầy đủ timing và điểm số.

---

## 4. Đối chiếu Hiện trạng và Findings

- Cung cấp mô hình dữ liệu đầu ra cho hệ thống phản hồi `M05-T022` và lưu lịch sử `M05-T030`.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Class diagram, DTO, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-412` | Ghi nhận cấu trúc kết quả đánh giá 4 chiều và phân loại 4 bậc thành thạo |

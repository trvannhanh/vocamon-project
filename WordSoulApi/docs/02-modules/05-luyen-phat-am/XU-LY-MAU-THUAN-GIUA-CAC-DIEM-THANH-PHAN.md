# Xử lý mâu thuẫn giữa các điểm thành phần

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-COMPONENT-SCORE-CONFLICT-RESOLUTION-1.0` |
| Task | `M05-T024` |
| Đầu vào | `C0-T002`, `M05-T021`, `M05-T023` |
| Phạm vi | Quy tắc giải quyết xung đột khi các điểm thành phần mâu thuẫn nhau (ví dụ: Fluency cao nhưng Accuracy thấp, hoặc Accuracy cao nhưng Completeness thấp) |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Hierarchy of Pedagogical Truth (Thứ tự ưu tiên học thuật)**: Độ chính xác âm vị (Accuracy) và Độ đầy đủ (Completeness) luôn có mức ưu tiên cao hơn Độ lưu loát (Fluency).
   - Nếu $\text{Accuracy} < 50$ nhưng $\text{Fluency} > 90$ (người học nói nhanh, mượt nhưng phát âm sai từ): Tổng điểm $\text{OverallPronScore}$ bị chặn trần (capped) ở mức $\le 55$.
   - Nếu $\text{Completeness} < 60$ (bỏ nuốt âm / nói thiếu âm tiết): Điểm tổng thể bị chặn trần ở mức $\le 60$.
2. **Deterministic Conflict Resolution Matrix**: Mọi tổ hợp điểm số bất thường đều có quy tắc tính toán trần và lý do phân loại xác định, không phụ thuộc vào may rủi hay suy diễn ngẫu nhiên.
3. **Audit Reason Code**: Khi có áp dụng trần hạ điểm do xung đột thành phần, kết quả phải đính kèm mã lý do (`CapReason = ACCURACY_GUARD_TRIGGERED | COMPLETENESS_GUARD_TRIGGERED`).

---

## 2. Ma Trận Xử Lý Xung Đột Điểm Số

| Trường hợp xung đột | Biểu hiện | Quy tắc điều chỉnh | Mã lý do |
|---|---|---|---|
| Nói nhanh nhưng sai âm | $\text{Fluency} \ge 85 \land \text{Accuracy} < 50$ | $\text{OverallScore} = \min(\text{RawOverall}, 55)$ | `ACCURACY_GUARD_TRIGGERED` |
| Nuốt âm cuối / thiếu từ | $\text{Completeness} < 60$ | $\text{OverallScore} = \min(\text{RawOverall}, 60)$ | `COMPLETENESS_GUARD_TRIGGERED` |
| Ngắc ngứ nhưng âm chuẩn | $\text{Accuracy} \ge 85 \land \text{Fluency} < 45$ | $\text{OverallScore} = \min(\text{RawOverall}, 72)$ (Vẫn đạt GOOD) | `FLUENCY_PENALTY_SOFTENED` |

```mermaid
flowchart TD
    RawScores[Tính điểm RawOverall] --> CheckAccConflict{Fluency >= 85 & Accuracy < 50?}
    CheckAccConflict -- Đúng --> CapAcc[Áp trần Overall <= 55 - Gán cờ ACCURACY_GUARD]
    
    CheckAccConflict -- Sai --> CheckCompConflict{Completeness < 60?}
    CheckCompConflict -- Đúng --> CapComp[Áp trần Overall <= 60 - Gán cờ COMPLETENESS_GUARD]
    
    CheckCompConflict -- Sai --> KeepRaw[Giữ nguyên điểm RawOverall]
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M05-024-01`**: Khi $\text{Accuracy} < 50$, điểm $\text{OverallPronScore}$ không bao giờ được phép $> 55$ dù $\text{Fluency} = 100$.
- **`GATE-M05-024-02`**: Khi xảy ra xung đột, response phải chứa `CapReason` tương ứng để giải thích cho người học.

### Test Cases
1. **`TC-M05-024-01` (Fast but Incorrect Audio)**: Fluency = 95, Accuracy = 40, Completeness = 90. Raw Overall = 75. Kết quả mong đợi: `OverallPronScore` bị hạ xuống 55, `CapReason = "ACCURACY_GUARD_TRIGGERED"`.
2. **`TC-M05-024-02` (Severe Omission Penalty)**: Accuracy = 90, Fluency = 85, Completeness = 50 (bỏ sót 2 âm cuối). Kết quả mong đợi: `OverallPronScore` bị chặn ở mức 60.
3. **`TC-M05-024-03` (Hesitant but Accurate Speech)**: Accuracy = 90, Completeness = 90, Fluency = 40 (nói chậm, ngắc ngứ). Kết quả mong đợi: `OverallPronScore = 72`, xếp loại `GOOD`.

---

## 4. Đối chiếu Hiện trạng và Findings

- Ngăn ngừa tình trạng gian lận nói nhanh để lấy điểm cao mà không phát âm chuẩn.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Ma trận xung đột, Flowchart, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-418` | Ghi nhận ma trận xử lý mâu thuẫn điểm số ưu tiên Accuracy và Completeness |

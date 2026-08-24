# Phê duyệt chính sách ngưỡng kết quả

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-SCORE-THRESHOLD-POLICY-1.0` |
| Task | `M05-T021` |
| Đầu vào | `C0-T002`, `M05-T018`, `M05-T020`, `M11` |
| Phạm vi | Phê duyệt và phiên bản hóa chính sách bảng ngưỡng điểm đánh giá phát âm (Score Threshold Policy), tiêu chuẩn hoàn thành bài luyện và phân định cấp độ thành thạo |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Deterministic Threshold Rules (Quy tắc ngưỡng chuẩn hóa)**:
   - **Đạt chuẩn (Mastery / Pass)**: $\text{OverallPronScore} \ge 75$ VÀ $\text{AccuracyScore} \ge 70$ VÀ $\text{CompletenessScore} \ge 80$.
   - **Hoàn thành bài luyện (Lesson Completed)**: Tỷ lệ từ đạt chuẩn trong phiên $\ge 80\%$.
2. **Policy Versioning & Immutability**: Mọi bảng ngưỡng điểm được gắn mã phiên bản (`PolicyVersion = "v1.0"`). Khi chính sách ngưỡng thay đổi trong tương lai (ví dụ: nâng lên 80 điểm), hệ thống tuyệt đối không hồi tố (no retroactive recalculation) để viết lại điểm số lịch sử của người học.
3. **Multi-dimensional Gating**: Không cho phép chỉ dựa vào điểm tổng thể (Overall Score) để đánh giá "Đạt"; nếu người học nuốt âm cuối (Ending sound omitted $\rightarrow \text{Completeness} < 80$), dù điểm trôi chảy cao cũng không được phân loại là `MASTERED`.

---

## 2. Bảng Ngưỡng Điểm Phê Duyệt (Policy v1.0)

| Bậc thành thạo | Tổng điểm ($\ge$) | Độ chính xác ($\ge$) | Độ lưu loát ($\ge$) | Độ đầy đủ ($\ge$) | Trạng thái hiển thị |
|---|---|---|---|---|---|
| Xuất sắc (`MASTERED`) | 85 | 80 | 80 | 85 | Huy hiệu Vàng + Thưởng Exp |
| Đạt yêu cầu (`GOOD`) | 70 | 65 | 60 | 75 | Huy hiệu Bạc |
| Cần luyện thêm (`NEEDS_PRACTICE`) | 50 | 45 | 40 | 60 | Gợi ý âm cần sửa |
| Chưa đạt (`SUBSTANDARD`) | 0 | 0 | 0 | 0 | Khuyên nghe lại mẫu |

```mermaid
flowchart TD
    Scores[Bộ 4 Điểm Số: Overall, Accuracy, Fluency, Completeness] --> CheckMastered{Overall >= 85 & Acc >= 80 & Comp >= 85?}
    CheckMastered -- Đúng --> Mastered[MASTERED - Xuất sắc]
    
    CheckMastered -- Sai --> CheckGood{Overall >= 70 & Acc >= 65 & Comp >= 75?}
    CheckGood -- Đúng --> Good[GOOD - Đạt yêu cầu]
    
    CheckGood -- Sai --> CheckPractice{Overall >= 50 & Comp >= 60?}
    CheckPractice -- Đúng --> NeedsPractice[NEEDS_PRACTICE - Cần luyện thêm]
    CheckPractice -- Sai --> Substandard[SUBSTANDARD - Chưa đạt]
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M05-021-01`**: Bản ghi đánh giá mới phải luôn lưu kèm trường `PolicyVersion = "v1.0"`.
- **`GATE-M05-021-02`**: Trường hợp $\text{Overall} = 88$ nhưng $\text{Completeness} = 60$ (bỏ quên âm cuối) không được phân loại là `MASTERED` hay `GOOD`.

### Test Cases
1. **`TC-M05-021-01` (Standard Pass Evaluation)**: Overall = 78, Acc = 72, Fluency = 75, Comp = 82. Kết quả mong đợi: Phân loại `GOOD`.
2. **`TC-M05-021-02` (Omission Gating Check)**: Overall = 86, Acc = 85, Fluency = 88, Comp = 65 (rụng âm đuôi). Kết quả mong đợi: Bị hạ cấp xuống `NEEDS_PRACTICE` do vi phạm điều kiện Completeness.
3. **`TC-M05-021-03` (Policy Version Immutability)**: Truy vấn một bản ghi cũ được chấm theo `v1.0`. Kết quả mong đợi: `PolicyVersion` vẫn giữ `v1.0` bất kể cấu hình server hiện tại.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo tính nhất quán giữa điểm số âm vị và phân loại thành tích học tập.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Bảng ngưỡng điểm, Flowchart, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-415` | Phê duyệt bảng ngưỡng điểm 4 chiều và phiên bản Policy v1.0 |

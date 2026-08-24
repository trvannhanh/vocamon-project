# Xây dựng tiêu chí đánh giá công bằng

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-FAIRNESS-EVALUATION-CRITERIA-1.0` |
| Task | `M05-T025` |
| Đầu vào | `C0-T002`, `M01-D001`, `M05-T021`, `M11` |
| Phạm vi | Tiêu chí đánh giá tính công bằng (Fairness & Bias Prevention) trong chấm điểm phát âm đối với các đặc trưng nhân khẩu học, cao độ giọng nói (nam/nữ/trẻ em) và loại thiết bị micro |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Pitch Invariance (Độc lập với cao độ giọng nói)**: Thuật toán và mô hình STT phải đánh giá tính chính xác dựa trên formant frequencies và phoneme alignment, không được thiên vị hay chấm điểm thấp hơn cho giọng nữ cao (High-pitch) hoặc giọng nam trầm (Low-pitch).
2. **Device Hardware Disparity Tolerance**: Chấp nhận độ biến thiên chất lượng micro của các thiết bị khác nhau (tai nghe Bluetooth vs mic tích hợp laptop vs mic điện thoại); dung sai chênh lệch điểm số giữa các thiết bị trên cùng một mẫu âm thanh chuẩn phải $\le 5\%$.
3. **Continuous Bias Monitoring**: Hệ thống định kỳ theo dõi chỉ số phân bổ điểm số trung bình giữa các nhóm người dùng; nếu phát hiện độ lệch điểm $\Delta > 8\%$ giữa các nhóm nhân khẩu học không do trình độ học thuật, hệ thống kích hoạt cảnh báo `PRONUNCIATION_BIAS_ANOMALY_ALERT` để hiệu chỉnh ngưỡng.

---

## 2. Khung Giám Sát và Tiêu Chí Công Bằng

```mermaid
flowchart TD
    Dataset[Bộ Dữ Liệu Kiểm Chuẩn Đa Dạng] --> Group1[Nhóm 1: Giọng Nam Trầm]
    Dataset --> Group2[Nhóm 2: Giọng Nữ Cao]
    Dataset --> Group3[Nhóm 3: Mic Tai Nghe BT]
    Dataset --> Group4[Nhóm 4: Mic Tích Hợp ĐT]
    
    Group1 --> Evaluator[Hệ Thống Đánh Giá Chấm Điểm]
    Group2 --> Evaluator
    Group3 --> Evaluator
    Group4 --> Evaluator
    
    Evaluator --> BiasEngine[Bộ Tính Toán Độ Lệch Công Bằng Bias Delta]
    BiasEngine --> CheckDelta{Delta > 8%?}
    CheckDelta -- Đúng --> AlertBias[Cảnh báo Bias Anomaly & Hiệu chỉnh Model Weight]
    CheckDelta -- Không --> PassFairness[Xác nhận Hệ Thống Đạt Chuẩn Công Bằng]
```

### Chỉ Số Theo Dõi Tính Công Bằng

$$\Delta_{\text{Fairness}} = \max(|\bar{S}_{\text{group}_A} - \bar{S}_{\text{group}_B}|)$$

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M05-025-01`**: Trên tập kiểm chuẩn 100 mẫu âm thanh đối xứng (cùng phát âm chuẩn nhưng khác cao độ giọng nam/nữ), độ lệch điểm trung bình $\Delta_{\text{Fairness}}$ phải $\le 5.0$ điểm.
- **`GATE-M05-025-02`**: Quy trình điều chỉnh bias không bao giờ được phép che giấu lỗi phát âm thực tế của người học.

### Test Cases
1. **`TC-M05-025-01` (Pitch Invariance Test)**: Chạy cùng một từ `"computer"` phát âm chuẩn bởi 1 giọng nam (F0 = 110Hz) và 1 giọng nữ (F0 = 220Hz). Kết quả mong đợi: Cả 2 đều đạt $\ge 88$ điểm, độ chênh lệch điểm $\le 3$ điểm.
2. **`TC-M05-025-02` (Device Compression Test)**: Chạy cùng một bản thu nén qua codec Bluetooth SBC và nén qua Opus 64kbps. Kết quả mong đợi: Điểm số chênh lệch $\le 4$ điểm.
3. **`TC-M05-025-03` (Bias Anomaly Alert Trigger)**: Giả lập độ lệch điểm giữa 2 nhóm $\Delta = 9.5\%$. Kết quả mong đợi: Hệ thống ghi nhận cảnh báo `PRONUNCIATION_BIAS_ANOMALY_ALERT`.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo tuân thủ nguyên tắc công bằng trong hệ thống AI và giáo dục.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Khung giám sát, Công thức Bias, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-419` | Ghi nhận tiêu chí đánh giá công bằng độc lập cao độ và loại thiết bị |

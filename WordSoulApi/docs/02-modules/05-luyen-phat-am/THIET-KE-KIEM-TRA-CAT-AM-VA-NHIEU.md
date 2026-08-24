# Thiết kế kiểm tra cắt âm và nhiễu

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-AUDIO-CLIPPING-NOISE-GUARD-1.0` |
| Task | `M05-T015` |
| Đầu vào | `C0-T002`, `M05-T014`, `M12` |
| Phạm vi | Kiểm tra tỷ lệ mẫu bị cắt ngọn (Clipping Ratio) và tỷ lệ tín hiệu trên nhiễu nền (Signal-to-Noise Ratio - SNR) để loại trừ các bản ghi bị ô nhiễm tạp âm |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Clipping Ratio Guard**: Nếu tỷ lệ số mẫu đạt mức bão hòa biên độ tối đa ($\ge 0.99$ hoặc $\le -0.99$) vượt quá $1.5\%$ tổng số mẫu âm thanh ($\text{ClippingRatio} > 0.015$), bản ghi bị đánh dấu `AUDIO_CLIPPED` và yêu cầu thu lại để tránh làm biến dạng âm vị.
2. **Signal-to-Noise Ratio (SNR) Threshold**: Hệ thống tính toán tỉ lệ giữa năng lượng đoạn có tiếng nói và năng lượng đoạn nền (0.2s đầu). Nếu $\text{SNR} < 10\text{ dB}$, bản thu bị gắn cờ `HIGH_BACKGROUND_NOISE`.
3. **No Technical Fault Blamed on Learner Invariant**: Lỗi do tạp âm hoặc vỡ tiếng kỹ thuật tuyệt đối không được gán điểm phát âm thấp cho người học; hệ thống phải phân loại là `TECHNICAL_FAULT` và cho phép thử lại không giới hạn.

---

## 2. Tiêu Chí và Công Thức Phân Tích

$$\text{SNR}_{\text{dB}} = 10 \log_{10}\left( \frac{P_{\text{speech}}}{P_{\text{noise}}} \right)$$

| Chỉ số | Ngưỡng đạt | Ngưỡng cảnh báo | Hành động hệ thống |
|---|---|---|---|
| Clipping Ratio | $\le 0.5\%$ | $> 1.5\%$ | Gắn cờ `AUDIO_CLIPPED`, khuyên giảm âm lượng micro |
| Signal-to-Noise Ratio (SNR) | $\ge 15\text{ dB}$ | $< 10\text{ dB}$ | Gắn cờ `HIGH_BACKGROUND_NOISE`, khuyên di chuyển nơi yên tĩnh |
| Zero-Crossing Rate (ZCR) | Trong dải chuẩn | Bất thường cao | Phát hiện tiếng rít / gió micro |

```mermaid
flowchart TD
    AudioSignal[Dữ liệu Audio Time-domain] --> CalcMetrics[Tính Clipping Ratio & SNR]
    CalcMetrics --> CheckClip{Clipping > 1.5%?}
    CheckClip -- Đúng --> FlagClip[Báo lỗi: Âm thanh bị vỡ/rè - Thu lại]
    
    CheckClip -- Sai --> CheckSNR{SNR < 10 dB?}
    CheckSNR -- Đúng --> FlagNoise[Cảnh báo: Tạp âm môi trường quá lớn]
    
    CheckSNR -- Sai --> PassInspection[Chất lượng đạt chuẩn -> Chuyển sang chấm điểm]
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M05-015-01`**: Mọi bản thu có $\text{ClippingRatio} > 0.015$ phải bị dừng trước khi chuyển sang chấm điểm và trả về mã phản hồi `AUDIO_CLIPPING_EXCEEDED`.
- **`GATE-M05-015-02`**: Bản thu có $\text{SNR} < 10\text{ dB}$ nếu người dùng vẫn chọn gửi thì kết quả trả về phải gắn cờ `QualityDegraded = true` và không dùng để phạt chỉ số nhớ trong M04.

### Test Cases
1. **`TC-M05-015-01` (Clipping Detection)**: Gửi audio có 3% số mẫu chạm đỉnh 1.0 (vỡ tiếng micro). Kết quả mong đợi: Gắn cờ `AUDIO_CLIPPED`, hiển thị thông báo thu lại.
2. **`TC-M05-015-02` (High Background Noise)**: Thu âm trong quán cà phê ồn ào (SNR = 6 dB). Kết quả mong đợi: Hệ thống cảnh báo tạp âm cao và khuyên đeo tai nghe/nói gần micro.
3. **`TC-M05-015-03` (Clean Studio Audio)**: Thu âm trong phòng yên tĩnh (SNR = 25 dB, Clipping = 0%). Kết quả mong đợi: Vượt qua toàn bộ kiểm tra chất lượng.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo tính công bằng trong học tập theo `M05-PRONUNCIATION-DICT-1.0` (`M05-T001` / `D-383`).

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Công thức SNR/Clipping, Mermaid, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-409` | Ghi nhận thuật toán kiểm tra Clipping Ratio (>1.5%) và SNR (<10 dB) |

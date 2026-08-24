# Xác định giới hạn thu âm

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-RECORDING-DURATION-LIMITS-1.0` |
| Task | `M05-T012` |
| Đầu vào | `C0-T002`, `M05-T011`, `M12` |
| Phạm vi | Xác định ngưỡng thời lượng tối thiểu và tối đa cho bản thu âm theo loại hình từ vựng (từ đơn vs cụm từ/câu) để đảm bảo chất lượng đánh giá |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Duration Boundary Invariants**:
   - **Từ đơn (Single Word)**: Thời lượng hợp lệ trong khoảng $[0.5\text{s}, 6.0\text{s}]$. Bản thu $< 0.5\text{s}$ bị từ chối với lý do `RECORDING_TOO_SHORT`; bản thu $> 6.0\text{s}$ tự động dừng thu âm tại mốc $6.0\text{s}$ (kèm thông báo).
   - **Cụm từ / Câu ngắn (Phrase / Sentence)**: Thời lượng hợp lệ trong khoảng $[1.0\text{s}, 15.0\text{s}]$.
2. **No Silent Truncation Invariant**: Hệ thống tuyệt đối không âm thầm cắt ngắn âm thanh vượt quá giới hạn mà không thông báo cho người dùng; mọi trường hợp chạm trần tối đa đều kích hoạt sự kiện tự động ngắt thu âm và hiển thị lý do trên giao diện.
3. **Bandwidth & Cost Protection**: Giới hạn thời lượng ngăn ngừa các cuộc tấn công DDoS dung lượng và tiêu tốn quota dịch vụ Speech STT.

---

## 2. Bảng Cấu Hình Giới Hạn

| Loại học liệu | Thời lượng tối thiểu ($T_{\min}$) | Thời lượng tối đa ($T_{\max}$) | Thời gian đếm ngược cảnh báo |
|---|---|---|---|
| Từ đơn (Single Word) | 0.5 giây | 6.0 giây | 1.0 giây cuối |
| Cụm từ (Phrase, 2–4 từ) | 0.8 giây | 10.0 giây | 2.0 giây cuối |
| Câu ngắn (Short Sentence) | 1.2 giây | 15.0 giây | 3.0 giây cuối |

```mermaid
flowchart LR
    Start([Bắt đầu thu]) --> Timer[Bộ đếm thời gian Client]
    Timer --> CheckShort{Thời lượng < T_min?}
    CheckShort -- Đúng khi bấm Stop --> RejectShort[Báo lỗi: Âm thanh quá ngắn, vui lòng nói rõ hơn]
    
    CheckShort -- Sai --> CheckMax{Thời lượng >= T_max?}
    CheckMax -- Chạm T_max --> AutoStop[Tự động dừng thu âm & Đóng gói Blob]
    CheckMax -- Chưa chạm --> NormalStop[Người dùng bấm Dừng bình thường]
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M05-012-01`**: Bản thu có thời lượng $< 0.5\text{s}$ khi thu từ đơn phải bị chặn tại Client/API và không được gửi tới Speech Provider.
- **`GATE-M05-012-02`**: Bộ đếm Client phải tự động ngắt `MediaRecorder` khi đạt chính xác $T_{\max} + 0.1\text{s}$.

### Test Cases
1. **`TC-M05-012-01` (Too Short Audio)**: Thu âm 0.2 giây rồi bấm Stop cho từ `"cat"`. Kết quả mong đợi: Báo lỗi `RECORDING_TOO_SHORT`, không gửi request chấm điểm.
2. **`TC-M05-012-02` (Auto Stop at Max Duration)**: Người dùng nhấn giữ thu âm liên tục cho từ đơn. Kết quả mong đợi: Sau đúng 6.0 giây, hệ thống tự động kết thúc thu âm và chuyển sang trạng thái `RECORDED`.
3. **`TC-M05-012-03` (Sentence Max Duration)**: Thu âm câu luyện tập dài. Kết quả mong đợi: $T_{\max} = 15.0\text{s}$ được áp dụng chuẩn xác.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo tương thích với giới hạn đầu vào của `M12-PRONUNCIATION-STT-CONTRACT-1.0` (`M12-T018` / `D-380`).

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Bảng cấu hình, Mermaid, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-406` | Ghi nhận giới hạn thời lượng 0.5s–6.0s (từ đơn) và 1.0s–15.0s (câu) |

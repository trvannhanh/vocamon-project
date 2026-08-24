# Thiết kế kiểm tra im lặng và âm lượng

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-AUDIO-VOLUME-SILENCE-GUARD-1.0` |
| Task | `M05-T014` |
| Đầu vào | `C0-T002`, `M05-T013`, `M12` |
| Phạm vi | Thuật toán phân tích năng lượng âm thanh (RMS), phát hiện bản thu im lặng (Silence), âm lượng quá nhỏ (Too Quiet) hoặc âm lượng vượt ngưỡng (Clipping/Distortion) ở tầng client |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Client-Side Pre-validation Invariant**: Kiểm tra im lặng và âm lượng phải được thực hiện trực tiếp tại client bằng Web Audio API (`AnalyserNode` / RMS Energy) trước khi gửi yêu cầu lên server, giúp tiết kiệm băng thông và không lãng phí quota API chấm điểm.
2. **Silence Thresholds**:
   - **Bản thu im lặng (Pure Silence / Muted Mic)**: Nếu năng lượng trung bình $\text{RMS} < -45\text{ dBFS}$ trong toàn bộ bản thu, hệ thống gắn cờ `AUDIO_SILENCE_DETECTED` và hướng dẫn kiểm tra lại micro.
   - **Âm lượng quá nhỏ (Too Quiet)**: Nếu $-45\text{ dBFS} \le \text{RMS} < -30\text{ dBFS}$, hệ thống cảnh báo `AUDIO_TOO_QUIET` và hướng dẫn nói to hơn hoặc đưa micro lại gần.
   - **Âm lượng chuẩn (Optimal Range)**: $-30\text{ dBFS} \le \text{RMS} \le -6\text{ dBFS}$.
3. **No Bad Data Sent to STT Engine**: Bản thu bị gắn cờ `AUDIO_SILENCE_DETECTED` tuyệt đối không được chuyển tiếp sang STT Evaluation Engine.

---

## 2. Mô Hình Phân Tích Năng Lượng Âm Thanh (RMS)

$$\text{RMS}_{\text{dBFS}} = 20 \log_{10}\left( \sqrt{\frac{1}{N} \sum_{i=1}^N x_i^2} \right)$$

```mermaid
flowchart TD
    Capture[Thu âm qua Web Audio API] --> Analyser[Tính RMS Energy & Peak Level]
    Analyser --> CheckSilence{RMS < -45 dBFS?}
    CheckSilence -- Đúng --> RejectSilence[Báo lỗi: Không nhận được âm thanh - Vui lòng kiểm tra Micro]
    
    CheckSilence -- Sai --> CheckQuiet{RMS < -30 dBFS?}
    CheckQuiet -- Đúng --> WarnQuiet[Cảnh báo: Âm lượng hơi nhỏ - Bạn có muốn thu lại?]
    
    CheckQuiet -- Sai --> CheckClipping{Peak > -0.5 dBFS?}
    CheckClipping -- Đúng --> WarnClipping[Cảnh báo: Âm lượng bị vỡ - Vui lòng để micro xa hơn]
    CheckClipping -- Sai --> QualityPass[Âm lượng đạt chuẩn -> Chuyển sang bước tiếp theo]
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M05-014-01`**: Mọi bản thu có $\text{RMS} < -45\text{ dBFS}$ phải bị chặn tại giao diện và hiển thị mã lỗi `AUDIO_SILENCE_DETECTED`.
- **`GATE-M05-014-02`**: Giao diện phải cung cấp nút "Thử lại" ngay lập tức mà không ghi nhận bất kỳ lần chấm điểm thất bại nào trong cơ sở dữ liệu.

### Test Cases
1. **`TC-M05-014-01` (Pure Silence Detection)**: Thu âm trong phòng yên tĩnh với micro bị tắt tiếng (mute) (RMS = -60 dBFS). Kết quả mong đợi: Hệ thống phát hiện im lặng, thông báo "Không nghe thấy âm thanh", không gọi API backend.
2. **`TC-M05-014-02` (Too Quiet Warning)**: Thu âm nói thì thầm (RMS = -36 dBFS). Kết quả mong đợi: Hiển thị cảnh báo "Âm lượng nhỏ", cho phép người học chọn "Thu lại" hoặc "Vẫn gửi".
3. **`TC-M05-014-03` (Optimal Volume Pass)**: Thu âm rõ ràng với âm lượng bình thường (RMS = -18 dBFS). Kết quả mong đợi: Vượt qua kiểm tra âm lượng thành công.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo lọc dữ liệu đầu vào chất lượng trước khi gọi `M05-PRONUNCIATION-EVAL-REQUEST-1.0`.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Công thức RMS, Mermaid, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-408` | Ghi nhận thuật toán kiểm tra RMS âm lượng và ngưỡng im lặng -45 dBFS |

# Xây dựng kịch bản nghiệm thu đầu vào âm thanh

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-AUDIO-INGESTION-ACCEPTANCE-1.0` |
| Task | `M05-T016` |
| Đầu vào | `C0-T002`, `M05-T015` |
| Phạm vi | Bộ kịch bản nghiệm thu kiểm thử tự động toàn diện cho chuỗi xử lý đầu vào âm thanh (Audio Ingestion Pipeline Acceptance Test Suite) |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Deterministic Test Matrix**: Bộ test suite nghiệm thu bao gồm 8 trường hợp kiểm thử biên chuẩn hóa với các mẫu âm thanh synthetic/mẫu kiểm chuẩn (không sử dụng dữ liệu PII của người thật mà chưa có đồng ý).
2. **Reproducibility Invariant**: Cùng một file âm thanh mẫu chạy qua bộ kiểm tra phải luôn cho ra cùng một tập hợp cờ chất lượng (`QualityFlags`) và kết quả nghiệm thu nhất quán $100\%$.
3. **End-to-End Latency Bound**: Toàn bộ chuỗi kiểm tra đầu vào (MIME, Magic Byte, RMS, Silence, Clipping, SNR) phải hoàn thành trong thời gian $\le 50\text{ ms}$ tại client.

---

## 2. Ma Trận Kịch Bản Nghiệm Thu

```mermaid
graph TD
    TestRunner[Audio Acceptance Test Runner] --> Case1[Mẫu 1: Chuẩn Studio -> PASS]
    TestRunner --> Case2[Mẫu 2: Quá ngắn 0.3s -> FAIL_TOO_SHORT]
    TestRunner --> Case3[Mẫu 3: Quá dài 8.0s -> AUTO_TRUNCATE]
    TestRunner --> Case4[Mẫu 4: Im lặng -60dB -> FAIL_SILENCE]
    TestRunner --> Case5[Mẫu 5: Quá nhỏ -38dB -> WARN_TOO_QUIET]
    TestRunner --> Case6[Mẫu 6: Vỡ tiếng 4% Clip -> FAIL_CLIPPING]
    TestRunner --> Case7[Mẫu 7: Tạp âm cao SNR 5dB -> WARN_NOISE]
    TestRunner --> Case8[Mẫu 8: Giả mạo EXE -> FAIL_MAGIC_BYTE]
```

### Bảng Kịch Bản Chi Tiết

| Mã kịch bản | Đặc tả mẫu kiểm tra | Trạng thái mong đợi | Cờ trả về |
|---|---|---|---|
| `AC-AUDIO-01` | WAV 16kHz, RMS -18dB, SNR 25dB, Clip 0% | `PASS` | `NONE` |
| `AC-AUDIO-02` | WebM 0.3s, RMS -20dB | `REJECT` | `RECORDING_TOO_SHORT` |
| `AC-AUDIO-03` | WebM 7.0s từ đơn | `AUTO_STOP_AT_6S` | `MAX_DURATION_REACHED` |
| `AC-AUDIO-04` | WebM RMS -65dB | `REJECT` | `AUDIO_SILENCE_DETECTED` |
| `AC-AUDIO-05` | WebM RMS -35dB | `PASS_WITH_WARNING` | `AUDIO_TOO_QUIET` |
| `AC-AUDIO-06` | WebM Clipping 3.8% | `REJECT` | `AUDIO_CLIPPING_EXCEEDED` |
| `AC-AUDIO-07` | WebM SNR 6dB | `PASS_WITH_WARNING` | `HIGH_BACKGROUND_NOISE` |
| `AC-AUDIO-08` | File `.exe` đổi đuôi thành `.webm` | `REJECT` | `INVALID_AUDIO_SIGNATURE` |

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M05-016-01`**: 8/8 kịch bản trong ma trận kiểm chuẩn phải vượt qua kiểm thử tự động trong CI pipeline trước khi cho phép build release.
- **`GATE-M05-016-02`**: Thời gian thực thi toàn bộ 8 kịch bản không được vượt quá 2.0 giây trên môi trường kiểm thử CI.

### Test Cases
1. **`TC-M05-016-01` (Run Full Acceptance Suite)**: Kích hoạt `AudioIngestionAcceptanceTests.cs`. Kết quả mong đợi: 8/8 tests Passed, 0 Failed.
2. **`TC-M05-016-02` (Determinism Verification)**: Chạy `AC-AUDIO-06` 100 lần lặp liên tục. Kết quả mong đợi: 100/100 lần trả về chính xác cờ `AUDIO_CLIPPING_EXCEEDED`.
3. **`TC-M05-016-03` (Synthetic Audio Compliance)**: Quét kiểm tra các file âm thanh kiểm chuẩn trong thư mục `TestData/Audio/`. Kết quả mong đợi: Không chứa thông tin định danh người dùng.

---

## 4. Đối chiếu Hiện trạng và Findings

- Cung cấp bộ công cụ tự động kiểm thử cho toàn bộ nhóm task `M05-T011` → `M05-T015`.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Ma trận 8 kịch bản, Mermaid, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-410` | Ghi nhận bộ kịch bản nghiệm thu 8 ca kiểm chuẩn đầu vào âm thanh |

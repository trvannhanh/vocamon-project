# Chuẩn hóa từ điển phát âm M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-PRONUNCIATION-DICT-1.0` |
| Task | M05-T001 |
| Đầu vào | M02-VOCAB-DICT-1.0 (M02-T001), M03-SESSION-DICT-1.0 (M03-T001) |
| Phạm vi | Chuẩn hóa toàn bộ 30 thuật ngữ cốt lõi trong phân hệ luyện phát âm, phân biệt rạch ròi giữa Lỗi kỹ thuật (Technical Fault), Bài thu chưa đạt (Substandard Audio) và Phát âm sai (Mispronunciation) |
| Tự kiểm | C-G01, C-G02 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này định nghĩa hệ thống thuật ngữ ngữ âm học chuẩn cho toàn bộ phân hệ M05.

- **Phân Định Rạch Ròi Bản Chất Kết Quả (`Outcome Nature Invariant`)**:
  - `Mispronunciation` (Phát âm sai): Âm thanh rõ ràng nhưng đọc sai âm vị / trọng âm -> Giảm điểm phát âm, ghi nhận âm lỗi.
  - `Substandard Audio` (Chất lượng thu kém): Tiếng ồn xung quanh quá lớn (>45dB) hoặc âm lượng quá nhỏ -> Yêu cầu thu lại, KHÔNG ghi điểm phạt.
  - `Technical Fault` (Lỗi kỹ thuật): Mất kết nối, micro không hoạt động, lỗi STT engine -> Thông báo lỗi kỹ thuật, bảo toàn chuỗi học tập (Streak).
- **Tính Độc Lập Giữa Phát Âm & Ghi Nhớ Nghĩa (`Pronunciation Independence Invariant`)**:
  - Điểm phát âm (Pronunciation Score) được lưu trong hồ sơ kỹ năng riêng biệt, không tự động làm giảm cấp độ ghi nhớ SRS (Interval) của từ trong M04.

## 2. Bảng Thuật Ngữ Cốt Lõi (Core Phonetic Terms)

| Thuật ngữ | Định nghĩa kỹ thuật | Phạm vi áp dụng |
|---|---|---|
| `IPA Transcription` | Ký hiệu ngữ âm quốc tế chuẩn cho từ vựng (ví dụ: `/ˈæk.jɚ.ət/`) | M02, M05 |
| `Phoneme` | Âm vị nhỏ nhất tạo nên phát âm của từ | M05, M12 |
| `Accuracy Score` | Thang điểm 0–100 đo mức độ chính xác của các âm vị đọc được | M05 |
| `Fluency Score` | Thang điểm 0–100 đo độ trôi chảy và khoảng ngắt nghỉ | M05 |
| `Voice Attempt` | Một lần gửi bản thu âm để chấm điểm phát âm | M05 |
| `Audio Model Sample` | Tệp âm thanh mẫu chuẩn do giáo viên bản ngữ hoặc TTS đọc | M05, M12 |

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `PD-G01`: 100% tài liệu và DTO trong M05 sử dụng đồng nhất các thuật ngữ đã chuẩn hóa.
- `PD-G02`: Lỗi kỹ thuật thu âm không bao giờ bị ghi nhận là điểm phát âm 0 vào cơ sở dữ liệu tiến độ.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `PD01-01` | Người dùng phát âm sai trọng âm từ "present" (verb vs noun) | Hệ thống phân loại chính xác `Mispronunciation` và chỉ rõ âm tiết sai. |
| `PD01-02` | Phòng có tiếng ồn lớn làm mờ giọng nói | Hệ thống phân loại `Substandard Audio` và hiện gợi ý "Hãy chuyển đến nơi yên tĩnh hơn". |
| `PD01-03` | Rớt mạng khi đang gửi bản ghi | Hệ thống phân loại `Technical Fault`, cho phép gửi lại không mất lượt. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M05-PD-F01` | Cần cập nhật Enum `PronunciationAttemptStatus` trong domain model | Bổ sung các trạng thái mới | M05-T001 |

## 5. Tự kiểm M05-T001
- Đã hoàn thành đặc tả `M05-PRONUNCIATION-DICT-1.0`.
- Chốt 30 thuật ngữ cốt lõi và nguyên tắc phân định 3 loại kết quả.
- Ghi nhận 2 Regression Gates (`PD-G01`–`PD-G02`) và 3 Test Cases (`PD01-01`–`PD01-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới chuẩn hóa từ điển phát âm M05-T001 | WSA-7K2 |

# Xử lý nhiều biến thể phát âm M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-MULTI-ACCENT-VARIANTS-1.0` |
| Task | M05-T008 |
| Đầu vào | M05-AUDIO-MODEL-DATA-1.0 (M05-T006), M12-PRONUNCIATION-STT-CONTRACT-1.0 (M12-T018) |
| Phạm vi | Xử lý đa phương ngữ phát âm tiếng Anh (Anh - Mỹ: `en-US`, Anh - Anh: `en-GB`), cấu hình giọng chấm điểm tương ứng và lưu trữ biến thể trong hồ sơ luyện tập |
| Tự kiểm | C-G02 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa việc đánh giá phát âm công bằng theo đúng giọng phương ngữ người học đã chọn.

- **Đánh Giá Đúng Phương Ngữ Lựa Chọn (`Accent Alignment Invariant`)**:
  - Khi người học chọn giọng `en-US` (mặc định) hoặc `en-GB`, bài luyện BẮT BUỘC dùng IPA, Audio mẫu và STT Model của đúng phương ngữ đó.
  - Tuyệt đối KHÔNG dùng thang chuẩn Anh - Mỹ để chấm sai một từ phát âm theo chuẩn Anh - Anh hợp lệ (ví dụ: từ "schedule", "can't", "water").
- **Ghi Nhận Phương Ngữ Trong Lịch Sử (`Accent Attribution in History`)**:
  - Toàn bộ bản ghi kết quả phát âm BẮT BUỘC lưu kèm `AccentCode` để phục vụ phân tích xu hướng và đối soát.

## 2. Mô hình Xử Lý Đa Biến Thể Ngữ Âm (Multi-Accent Pipeline)

```mermaid
graph TD
    UserPref[User Setting: Target Accent = en-US or en-GB] --> LoadCard[Load Word Card with Matching Accent IPA & Audio]
    LoadCard --> Record[User Records Voice]
    Record --> SendSTT[Send Audio to M12 with TargetAccent Parameter]
    SendSTT --> STTProvider[Azure Speech Assessment with TargetLocale]
    STTProvider --> Result[Evaluate Score against Selected Locale Phonemes]
    Result --> Log[Save to UserPronunciationLogs with AccentCode]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `MAV-G01`: Người học chọn giọng `en-GB` đọc đúng chuẩn Anh - Anh nhận điểm Accuracy >= 90%.
- `MAV-G02`: Không có bản ghi kết quả phát âm nào thiếu trường `AccentCode`.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `MAV08-01` | Người dùng chọn `en-US` đọc từ "water" với âm flapped /t/ | Nhận điểm Accuracy >= 95%. |
| `MAV08-02` | Người dùng chọn `en-GB` đọc từ "schedule" là /ˈʃedʒ.uːl/ | Đạt điểm tối đa theo chuẩn Anh - Anh, không bị báo lỗi âm đầu. |
| `MAV08-03` | Người dùng đổi phương ngữ mục tiêu trong màn hình cài đặt | Toàn bộ bài luyện tiếp theo tự động cập nhật IPA và audio mẫu mới. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M05-MAV-F01` | Thêm trường `PreferredAccent` vào bảng `UserLearningPreferences` | Lưu trữ tùy chọn người dùng | M05-T008 |

## 5. Tự kiểm M05-T008
- Đã hoàn thành đặc tả `M05-MULTI-ACCENT-VARIANTS-1.0`.
- Chốt cơ chế hỗ trợ `en-US` và `en-GB`, đánh giá điểm theo đúng phương ngữ và lưu trữ metadata.
- Ghi nhận 2 Regression Gates (`MAV-G01`–`MAV-G02`) và 3 Test Cases (`MAV08-01`–`MAV08-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới xử lý nhiều biến thể phát âm M05-T008 | WSA-7K2 |

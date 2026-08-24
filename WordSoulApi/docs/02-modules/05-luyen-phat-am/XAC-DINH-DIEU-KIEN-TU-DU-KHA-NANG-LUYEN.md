# Xác định điều kiện từ đủ khả năng luyện M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-ELIGIBLE-WORD-CRITERIA-1.0` |
| Task | M05-T002 |
| Đầu vào | M02-VOCAB-DICT-1.0 (M02-T001), M02-ITEM-QUALITY-1.0 (M02-T006) |
| Phạm vi | Quy định điều kiện cứng để một mục từ vựng trong M02 đủ tiêu chuẩn đưa vào danh sách luyện phát âm trong M05 |
| Tự kiểm | C-G02, REL-04 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này xác lập các tiêu chí kiểm tra dữ liệu học liệu trước khi kích hoạt bài luyện phát âm.

- **Điều Kiện Đủ Dữ Liệu Ngữ Âm (`Phonetic Completeness Invariant`)**:
  - Một mục từ CHỈ ĐỦ ĐIỀU KIỆN khi thỏa mãn đồng thời 3 điều kiện:
    1. Chuỗi ký tự chuẩn `WordCanonical` hợp lệ (chỉ chứa chữ cái tiếng Anh, dấu gạch nối hoặc khoảng trắng).
    2. Có phiên âm quốc tế `IpaText` hợp lệ, không rỗng và đúng chuẩn IPA.
    3. Có tệp âm thanh mẫu `AudioSampleUrl` hợp lệ với trạng thái bản quyền đã duyệt (`RightsCleared == true`).
- **Tự Động Bỏ Qua Từ Thiếu Chuẩn (`Auto-Exclusion of Substandard Items`)**:
  - Nếu mục từ thiếu âm thanh mẫu hoặc IPA chưa được duyệt: Mục từ bị ẩn khỏi danh sách luyện phát âm cho đến khi được bổ sung đầy đủ.

## 2. Quy Trình Kiểm Tra Tính Đủ Điều Kiện (Eligibility Verification Flow)

```mermaid
graph TD
    Vocab[Vocabulary Item in M02] --> CheckStatus{Status == PUBLISHED?}
    CheckStatus -->|No| Exclude[Exclude from Pronunciation Practice]
    CheckStatus -->|Yes| CheckIPA{Has Valid IPA & Format?}
    CheckIPA -->|No| Exclude
    CheckIPA -->|Yes| CheckAudio{Has Audio Sample & RightsCleared == true?}
    CheckAudio -->|No| Exclude
    CheckAudio -->|Yes| Eligible[Mark as PRONUNCIATION_READY]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `EWC-G01`: 100% mục từ xuất hiện trong danh sách luyện phát âm đều có đủ IPA và Audio mẫu.
- `EWC-G02`: Không hiển thị nút "Luyện phát âm" đối với các mục từ đang ở trạng thái DRAFT hoặc RECALLED.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `EWC02-01` | Từ "phenomenon" có đầy đủ IPA và audio bản quyền | Được phân loại `PRONUNCIATION_READY`. |
| `EWC02-02` | Từ mới nhập chưa có audio mẫu | Bị loại khỏi danh sách luyện tập, hiển thị cờ `MISSING_AUDIO_SAMPLE`. |
| `EWC02-03` | Từ bị thu hồi bản quyền âm thanh (`RightsCleared = false`) | Ngay lập tức bị rút khỏi danh sách luyện trong SLA <= 60s. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M05-EWC-F01` | Thêm trường tính toán `IsPronunciationReady` vào view model M02 | Tối ưu hóa truy vấn danh sách | M05-T002 |

## 5. Tự kiểm M05-T002
- Đã hoàn thành đặc tả `M05-ELIGIBLE-WORD-CRITERIA-1.0`.
- Chốt 3 điều kiện đủ dữ liệu ngữ âm và cơ chế tự động loại trừ mục từ chưa đạt chuẩn.
- Ghi nhận 2 Regression Gates (`EWC-G01`–`EWC-G02`) và 3 Test Cases (`EWC02-01`–`EWC02-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới xác định điều kiện từ đủ khả năng luyện M05-T002 | WSA-7K2 |

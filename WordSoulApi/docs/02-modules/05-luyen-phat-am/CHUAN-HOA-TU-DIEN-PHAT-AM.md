# Chuẩn hóa từ điển phát âm M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-PRONUNCIATION-DICT-1.0` |
| Task | M05-T001 |
| Đầu vào | M02-VOCAB-DICT-1.0 (M02-T001), M03-SESSION-DICT-1.0 (M03-T001) |
| Phạm vi | Chuẩn hóa toàn bộ 30 thuật ngữ cốt lõi trong phân hệ luyện phát âm, phân biệt rạch ròi giữa Lỗi kỹ thuật (Technical Fault), Bài thu chưa đạt (Substandard Audio) và Phát âm sai (Mispronunciation) |
| Tự kiểm | C-G01, C-G02 |
| Phiên bản | 1.1 — 2026-08-26 |

## 1. Mục tiêu và invariant

Tài liệu này định nghĩa hệ thống thuật ngữ ngữ âm học chuẩn cho toàn bộ phân hệ M05.

- **Phân Định Rạch Ròi Bản Chất Kết Quả (`Outcome Nature Invariant`)**:
  - `Mispronunciation` (Phát âm sai): Âm thanh rõ ràng nhưng đọc sai âm vị / trọng âm -> Giảm điểm phát âm, ghi nhận âm lỗi.
  - `Substandard Audio` (Chất lượng thu không đủ để chấm): im lặng, âm lượng quá nhỏ, clipping, nhiễu/SNR thấp hoặc bản ghi bị cắt -> Yêu cầu thu lại, KHÔNG ghi điểm phạt.
  - `Technical Fault` (Lỗi kỹ thuật): Mất kết nối, micro không hoạt động, lỗi STT engine -> Thông báo lỗi kỹ thuật, bảo toàn chuỗi học tập (Streak).
- **Tính Độc Lập Giữa Phát Âm & Ghi Nhớ Nghĩa (`Pronunciation Independence Invariant`)**:
  - Điểm phát âm (Pronunciation Score) được lưu trong hồ sơ kỹ năng riêng biệt, không tự động làm giảm cấp độ ghi nhớ SRS (Interval) của từ trong M04.

## 2. Bảng Thuật Ngữ Cốt Lõi (Core Phonetic Terms)

| Thuật ngữ | Định nghĩa kỹ thuật | Phạm vi áp dụng |
|---|---|---|
| `IPA Transcription` | Ký hiệu ngữ âm quốc tế chuẩn cho từ vựng, ví dụ `/ˈæk.jɚ.ət/` | M02, M05 |
| `Phoneme` | Âm vị nhỏ nhất tạo nên khác biệt phát âm/nghĩa | M05, M12 |
| `Grapheme` | Ký tự hoặc nhóm ký tự liên kết với âm vị trong reference text | M02, M05 |
| `Syllable` | Đơn vị âm tiết dùng để định vị trọng âm | M05 |
| `Lexical Stress` | Trọng âm từ vựng gắn với đúng nghĩa/biến thể tham chiếu | M02, M05 |
| `Target Accent` | Biến thể giọng được khóa cho một lần thử, ví dụ `en-US`, `en-GB` | M05, M12 |
| `Reference Text` | Văn bản chuẩn do server lấy từ VocabularyId; client không sở hữu truth này | M02, M05 |
| `Audio Model Sample` | Tệp mẫu đã duyệt quyền và đúng Target Accent | M02, M05, M12 |
| `Voice Attempt` | Một business attempt gửi bản ghi để đánh giá | M05 |
| `AudioAttemptId` | GUID idempotency do client giữ nguyên qua network retry | M05 |
| `Recording` | Blob âm thanh tạm trên client/request; không phải dữ liệu lưu bền vững | Learner web, M05 |
| `Audio Quality Flag` | Mã chất lượng chuẩn hóa; flag blocking ngăn mọi thao tác chấm điểm | M05, M12 |
| `Accuracy Score` | Điểm 0–100 về độ chính xác âm vị | M05 |
| `Fluency Score` | Điểm 0–100 về độ trôi chảy và nhịp/ngắt | M05 |
| `Completeness Score` | Điểm 0–100 về mức đọc đủ reference text | M05 |
| `Pronunciation Score` | Điểm tổng chuẩn hóa 0–100 sau guard/cap policy | M05 |
| `Confidence` | Độ tin cậy kỹ thuật của provider; thấp không phải điểm học thuật | M05, M12 |
| `Phoneme Feedback` | Danh sách âm vị chuẩn hóa và span hợp lệ để hướng dẫn luyện | M05 |
| `Assessment Policy Version` | Phiên bản quy tắc score/classification áp cho attempt | M05, M11 |
| `Provider Version` | Nhãn cohort của implementation/provider; không chứa credential | M05, M12 |
| `Scored Pronunciation` | Audio hợp lệ và kết quả hoàn tất có score/classification | M05 |
| `Mispronunciation` | Scored Pronunciation cho thấy âm vị/trọng âm cần sửa; vẫn là kết quả học thuật | M05 |
| `Substandard Audio` | Audio không đủ chất lượng để chấm; không có score, classification hay streak mutation | M05 |
| `Technical Fault` | Lỗi micro/network/provider/runtime; không có score và không quy lỗi cho người học | M05, M12 |
| `Processing` | Reservation/attempt đang chờ kết quả cuối, chưa phải outcome | M05 |
| `Completed` | Attempt có Scored Pronunciation cuối cùng hợp lệ | M05 |
| `Retryable` | Có thể gửi lại cùng attempt hoặc thu lại theo hướng dẫn mà không ghi điểm phạt | M05 |
| `Quality Gate` | Quy tắc quyết định audio/result đủ điều kiện đi tiếp hay bị cách ly | M05, M12 |
| `Pronunciation Skill Profile` | Evidence/projection phát âm riêng theo accent/policy/provider cohort | M04, M05 |
| `Memory/SRS Profile` | Hồ sơ nhớ nghĩa và lịch ôn; không bị phát âm sửa trực tiếp | M04 |

`SUBSTANDARD` trong classification chấm điểm hiện hành là nhãn học thuật legacy cho một **Scored Pronunciation** thấp và được ánh xạ thành `Mispronunciation`. Nó không đồng nghĩa với trạng thái `SubstandardAudio`.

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

## 4. Ánh xạ runtime

| Trạng thái attempt | Outcome nature | Có điểm/classification | Tác động streak/stats học thuật |
|---|---|---|---|
| `Processing` | Chưa có | Không | Không |
| `Completed` + `MASTERED`/`GOOD` | `ScoredPronunciation` | Có | Theo policy phát âm |
| `Completed` + `NEEDS_PRACTICE`/`SUBSTANDARD` | `Mispronunciation` | Có | Ghi kết quả phát âm, không đổi M04 memory/SRS |
| `SubstandardAudio` | `SubstandardAudio` | Không | Không; đếm riêng chất lượng đầu vào |
| `TechnicalFailure` | `TechnicalFault` | Không | Không; đếm riêng lỗi kỹ thuật |

Blocking flags v1: `SILENCE_DETECTED`, `AUDIO_TOO_QUIET`, `AUDIO_CLIPPING`, `EXCESSIVE_NOISE`, `LOW_SNR`, `TRUNCATED_AUDIO`. Khi có flag blocking, audio-quality outcome có precedence trước score/confidence provider và response dùng `AUDIO_QUALITY_INSUFFICIENT`.

## 5. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M05-PD-F01` | `PronunciationAttemptStatus.SubstandardAudio` và `PronunciationOutcomeNature` đã có trong domain; API/history/stats ánh xạ riêng | Đã xử lý bằng implementation và regression M05-T001 | M05-T001 |

## 6. Tự kiểm M05-T001
- Đã hoàn thành đặc tả `M05-PRONUNCIATION-DICT-1.0`.
- Chốt 30 thuật ngữ cốt lõi và nguyên tắc phân định 3 loại kết quả.
- Ghi nhận 2 Regression Gates (`PD-G01`–`PD-G02`) và 3 Test Cases (`PD01-01`–`PD01-03`).
- Runtime không lưu score/classification/phoneme feedback cho `SubstandardAudio` hoặc `TechnicalFault`.
- Lịch sử và thống kê đếm riêng kết quả học thuật, audio không đủ chất lượng và lỗi kỹ thuật.

## 7. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới chuẩn hóa từ điển phát âm M05-T001 | WSA-7K2 |
| 2026-08-26 | 1.1 | Hiện thực taxonomy outcome, liệt kê đủ 30 thuật ngữ và khóa precedence của audio-quality gate | WSA-7K2 |

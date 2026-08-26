# Thiết kế danh sách cho người dùng mới M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-NEWBIE-PRACTICE-LIST-1.2` |
| Task | M05-T004 |
| Đầu vào | M01-PROFILE-ACCESS-A-1.0 (M01-T022-A), M02-CEFR-DIFFICULTY-1.0 (M02-T005) |
| Phạm vi | Thiết lập gói danh mục luyện phát âm khởi động (Onboarding Starter Sets) dành cho người dùng mới đăng ký hoặc chưa có lịch sử học trong M03/M04 |
| Tự kiểm | C-G02 |
| Phiên bản | 1.2 — 2026-08-26 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa trải nghiệm luyện phát âm cho người học mới mà không cần tạo dữ liệu tiến độ giả.

- **Gói Khởi Động Chuẩn CEFR A1-A2 (`Onboarding Phonetic Starter Invariant`)**:
  - Người dùng mới nhận gói 20 từ vựng căn bản thuộc CEFR A1 có ngữ âm rõ ràng, đại diện cho các nguyên âm và phụ âm cơ bản trong tiếng Anh.
  - Không suy đoán hoặc giả định trình độ người học; phân bổ tuần tự từ dễ đến nâng cao.
- **Tự Động Chuyển Sang Chế Độ Cá Nhân Hóa (`Seamless Transition to Adaptive`)**:
  - Ngay sau khi người dùng hoàn thành tối thiểu 5 từ hoặc bắt đầu có tiến độ trong M03, hệ thống tự động hòa trộn các từ từ bài học của họ vào danh sách luyện phát âm.

## 2. Mô hình Gói Khởi Động Phát Âm (Newbie Practice Pipeline)

```mermaid
graph TD
    NewUser[New User Enters M05 Practice] --> CheckHist{Has Completed >= 5 Words?}
    CheckHist -->|No| LoadStarter[Load Curated A1 Starter Phonetics Set]
    LoadStarter --> Pres[Present Audio Samples & IPA Guide]
    CheckHist -->|Yes| Adaptive[Switch to Adaptive Personalized Policy M05-T003]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `NPL-G01`: Người dùng mới 100% mở được bài luyện phát âm ngay lập tức mà không gặp lỗi rỗng danh sách (Empty List Exception).
- `NPL-G02`: Không phát sinh bất kỳ bản ghi tiến độ nhân tạo (Synthetic Progress) nào trong CSDL.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `NPL04-01` | Tài khoản vừa đăng ký truy cập màn hình luyện phát âm | Hiển thị danh sách 10 từ A1 chuẩn (cat, dog, sun, book...). |
| `NPL04-02` | Người dùng đã hoàn thành 5 từ trong gói khởi động | Hệ thống tự động chuyển sang chế độ gợi ý thông minh dựa trên kết quả phát âm thực tế. |
| `NPL04-03` | Người dùng chưa có cấp độ mục tiêu đã được xác minh | Dùng gói A1–A2; không suy đoán B1 từ dữ liệu hành vi. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M05-NPL-F01` | Catalog code giữ thứ tự 20 canonical word; nội dung/audio tiếp tục thuộc Vocabulary M02 và phải qua eligibility | Đã tuyển chọn 20 audio CC BY-SA 4.0 và lưu provenance/attribution; cần xác minh lại nếu metadata nguồn thay đổi | M05-T004 |

### 4.1. Ánh xạ triển khai 1.2

- `PronunciationStarterCatalog` khóa 20 canonical word A1–A2 và thứ tự dễ trước; API mặc định trả 10 mục, tối đa dùng 20 mục của package.
- Chỉ `Vocabulary` public, không custom, CEFR A1/A2 và đạt `M05-ELIGIBLE-WORD-CRITERIA-1.1` được chọn. Từ canonical chưa có sẵn được bù bằng mục A1/A2 hợp lệ theo CEFR/ID; không tạo audio hoặc suy đoán quyền.
- Không có learning progress thì response dùng `PracticeQueueMode=STARTER`, `MemoryState=Starter`, catalog version và vị trí; không gọi create/save progress.
- Sau khi có scored attempt hợp lệ trên 5 starter word khác nhau, queue chuyển `ADAPTIVE_STARTER` và dùng M05-T003 trên dữ liệu thật. Khi có learning progress M03/M04, dùng `ADAPTIVE`.
- Profile hiện chưa có target CEFR được xác minh; vì vậy 1.2 dùng A1–A2 mặc định và không nhận level do client tự khai làm domain truth.

### 4.2. Tài sản audio và ghi công

Phiên bản 1.2 tuyển chọn 20 bản ghi WAV từ Wikimedia Commons/Lingua Libre có metadata `CC BY-SA 4.0`. Migration seed mục còn thiếu, cập nhật URL HTTPS, IPA, trạng thái xuất bản, bằng chứng giấy phép và SHA-1; API trả attribution để learner web hiển thị cạnh audio. Danh sách nguồn và checksum được khóa tại [manifest audio gói khởi động](MANIFEST-AUDIO-GOI-KHOI-DONG.md). Không lưu file audio hoặc raw payload trong Git/database.

## 5. Tự kiểm M05-T004
- Đã hoàn thành đặc tả `M05-NEWBIE-PRACTICE-LIST-1.0`.
- Chốt gói 20 từ A1-A2 khởi động và cơ chế chuyển đổi sang Adaptive policy.
- Ghi nhận 2 Regression Gates (`NPL-G01`–`NPL-G02`) và 3 Test Cases (`NPL04-01`–`NPL04-03`).
- Đã tuyển chọn và seed 20 audio có nguồn, giấy phép, attribution và SHA-1 truy vết; UI hiển thị ghi công cạnh audio.

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới thiết kế danh sách cho người dùng mới M05-T004 | WSA-7K2 |
| 2026-08-26 | 1.1 | Triển khai starter selection/read-only transition; ghi rõ blocker catalog audio đã duyệt quyền | WSA-7K2 |
| 2026-08-26 | 1.2 | Tích hợp 20 audio CC BY-SA 4.0, migration seed, metadata attribution và manifest kiểm toán | WSA-7K2 |

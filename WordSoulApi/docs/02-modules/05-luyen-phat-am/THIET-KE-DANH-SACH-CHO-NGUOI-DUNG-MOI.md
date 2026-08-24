# Thiết kế danh sách cho người dùng mới M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-NEWBIE-PRACTICE-LIST-1.0` |
| Task | M05-T004 |
| Đầu vào | M01-PROFILE-ACCESS-A-1.0 (M01-T022-A), M02-CEFR-DIFFICULTY-1.0 (M02-T005) |
| Phạm vi | Thiết lập gói danh mục luyện phát âm khởi động (Onboarding Starter Sets) dành cho người dùng mới đăng ký hoặc chưa có lịch sử học trong M03/M04 |
| Tự kiểm | C-G02 |
| Phiên bản | 1.0 — 2026-08-24 |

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
| `NPL04-03` | Người dùng đổi cấp độ mục tiêu sang B1 | Gói khởi động cập nhật các từ mẫu tương ứng cấp độ B1. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M05-NPL-F01` | Seed dữ liệu cho bảng `StarterPronunciationSets` trong database migration | Chuẩn bị bộ từ mẫu | M05-T004 |

## 5. Tự kiểm M05-T004
- Đã hoàn thành đặc tả `M05-NEWBIE-PRACTICE-LIST-1.0`.
- Chốt gói 20 từ A1-A2 khởi động và cơ chế chuyển đổi sang Adaptive policy.
- Ghi nhận 2 Regression Gates (`NPL-G01`–`NPL-G02`) và 3 Test Cases (`NPL04-01`–`NPL04-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới thiết kế danh sách cho người dùng mới M05-T004 | WSA-7K2 |

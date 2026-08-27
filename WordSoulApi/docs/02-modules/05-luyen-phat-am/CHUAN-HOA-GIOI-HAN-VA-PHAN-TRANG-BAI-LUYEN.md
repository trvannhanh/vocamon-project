# Chuẩn hóa giới hạn và phân trang bài luyện M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-PRACTICE-PAGINATION-LIMITS-1.1` |
| Task | M05-T005 |
| Đầu vào | M05-PRACTICE-PRIORITY-POLICY-1.1 (M05-T003), M05-NEWBIE-PRACTICE-LIST-1.2 (M05-T004) |
| Phạm vi | Quy chuẩn số lượng từ tối thiểu/tối đa trong một phiên luyện phát âm, cơ chế phân trang dựa trên con trỏ (Cursor-based Pagination) và xử lý trạng thái danh sách rỗng |
| Tự kiểm | C-G02 |
| Phiên bản | 1.1 — 2026-08-27 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa số lượng và cách phân trang trong giao diện luyện phát âm.

- **Giới Hạn Kích Thước Phiên Luyện (`Practice Session Size Bounds`)**:
  - `pageSize` được kẹp trong khoảng $5 \le N \le 20$ (mặc định $N = 10$).
  - Trang cuối được phép có dưới 5 mục khi số từ còn lại không đủ; hệ thống không nhân bản hoặc tạo mục giả để lấp trang.
- **Phân Trang Xác Định Theo Con Trỏ (`Deterministic Cursor Pagination`)**:
  - Cursor opaque mã hóa snapshot UTC, queue mode, policy/catalog version và anchor `(PriorityScore, VocabularyId, StarterPosition)`; client không được diễn giải cursor.
  - Snapshot giữ phép tính ưu tiên ổn định giữa các trang: summary query bỏ qua attempt hoàn tất sau `asOfUtc`, nên việc chấm điểm trang hiện tại không làm đổi thứ tự trang kế tiếp. Cursor sống tối đa 1 giờ; sai định dạng, hết hạn, sai queue mode hoặc sai policy/catalog version trả `400` và yêu cầu tải lại từ trang đầu.
  - `ADAPTIVE`/`ADAPTIVE_STARTER` dùng thứ tự điểm giảm dần rồi `VocabularyId` tăng dần; `STARTER` dùng `StarterPosition` tăng dần. Eligibility được đánh giá lại ở mỗi request nên nội dung bị recall biến mất ngay.

## 2. Mô hình Phân Trang Danh Sách Luyện (Pagination Model)

```mermaid
graph TD
    Client[Client Request: PageSize = 10, Cursor] --> Decode[Validate cursor version, mode, snapshot and TTL]
    Decode --> Query[Rebuild eligible deterministic queue at snapshot UTC]
    Query --> Result[Return bounded Items, HasMore and NextCursor]
    Result --> CheckEmpty{Items Count == 0?}
    CheckEmpty -->|Yes| EmptyMsg[Return NO_MORE_WORDS_AVAILABLE with Practice Completed Summary]
    CheckEmpty -->|No| Render[Render Word Cards]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `PPL-G01`: `pageSize` hiệu lực luôn trong [5, 20]; số mục thực tế không vượt `pageSize` và có thể nhỏ hơn ở trang cuối hoặc trạng thái rỗng.
- `PPL-G02`: Cuộn trang liên tục không bao giờ hiển thị 2 từ giống nhau trong cùng một danh sách.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `PPL05-01` | Yêu cầu danh sách mặc định không truyền `pageSize` | `pageSize=10`; nhận tối đa 10 từ và có `nextCursor` khi còn dữ liệu. |
| `PPL05-02` | Truyền `pageSize = 50` vượt trần | Hệ thống tự động kẹp về `pageSize = 20`. |
| `PPL05-03` | Người học đã luyện hết toàn bộ từ đủ điều kiện trong ngày | Trả về trạng thái rỗng `ALL_PRACTICE_COMPLETED_TODAY` kèm thông báo khen thưởng. |

Response phân biệt ba trạng thái rỗng: `NO_ELIGIBLE_WORDS`, `ALL_PRACTICE_COMPLETED_TODAY` và `NO_MORE_WORDS_AVAILABLE`. Mọi trạng thái đều trả `Items=[]`, `HasMore=false`, `NextCursor=null`; không dùng HTTP lỗi để biểu diễn kết thúc danh sách hợp lệ.

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M05-PPL-F01` | Đã triển khai `GetPracticeWordsRequestDto`, `PracticeWordsPagedResponseDto`, cursor codec và learner load-more | Đã khép sai lệch; API cũ trả mảng được thay bằng response phân trang versioned | M05-T005 |

## 5. Tự kiểm M05-T005
- Đã triển khai `M05-PRACTICE-PAGINATION-LIMITS-1.1` xuyên API, application service và learner web.
- Chốt biên `pageSize` [5, 20], cursor snapshot TTL 1 giờ, eligibility fail-closed và ba trạng thái rỗng.
- Ghi nhận 2 Regression Gates (`PPL-G01`–`PPL-G02`) và 3 Test Cases (`PPL05-01`–`PPL05-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới chuẩn hóa giới hạn và phân trang bài luyện M05-T005 | WSA-7K2 |
| 2026-08-27 | 1.1 | Triển khai response phân trang, cursor snapshot/version/TTL, empty states và learner load-more | WSA-7K2 |

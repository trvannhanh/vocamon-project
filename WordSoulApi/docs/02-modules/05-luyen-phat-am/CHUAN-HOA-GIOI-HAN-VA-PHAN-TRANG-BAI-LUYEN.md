# Chuẩn hóa giới hạn và phân trang bài luyện M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-PRACTICE-PAGINATION-LIMITS-1.0` |
| Task | M05-T005 |
| Đầu vào | M05-PRACTICE-PRIORITY-POLICY-1.0 (M05-T003), M05-NEWBIE-PRACTICE-LIST-1.0 (M05-T004) |
| Phạm vi | Quy chuẩn số lượng từ tối thiểu/tối đa trong một phiên luyện phát âm, cơ chế phân trang dựa trên con trỏ (Cursor-based Pagination) và xử lý trạng thái danh sách rỗng |
| Tự kiểm | C-G02 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa số lượng và cách phân trang trong giao diện luyện phát âm.

- **Giới Hạn Kích Thước Phiên Luyện (`Practice Session Size Bounds`)**:
  - Mỗi phiên luyện phát âm có giới hạn: $5 \le N \le 20$ từ (Mặc định: $N = 10$).
  - Không cho phép tạo phiên < 5 từ để đảm bảo hiệu quả rèn luyện.
- **Phân Trang Xác Định Theo Con Trỏ (`Deterministic Cursor Pagination`)**:
  - Sử dụng con trỏ mã hóa `cursor = Base64(PriorityScore:VocabularyId)` để đảm bảo khi người dùng tải thêm từ (Load More), không bị trùng lặp hoặc nhảy cóc mục từ.

## 2. Mô hình Phân Trang Danh Sách Luyện (Pagination Model)

```mermaid
graph TD
    Client[Client Request: PageSize = 10, Cursor] --> Decode[Decode Cursor to (Score, Id)]
    Decode --> Query[DB Index Scan: WHERE PriorityScore < CursorScore ORDER BY Score DESC, Id ASC LIMIT 10]
    Query --> Result[Return 10 Items + NextCursor]
    Result --> CheckEmpty{Items Count == 0?}
    CheckEmpty -->|Yes| EmptyMsg[Return NO_MORE_WORDS_AVAILABLE with Practice Completed Summary]
    CheckEmpty -->|No| Render[Render Word Cards]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `PPL-G01`: 100% phản hồi danh sách luyện có kích thước nằm trong khoảng [5, 20].
- `PPL-G02`: Cuộn trang liên tục không bao giờ hiển thị 2 từ giống nhau trong cùng một danh sách.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `PPL05-01` | Yêu cầu danh sách mặc định không truyền `pageSize` | Nhận về đúng 10 từ kèm `nextCursor`. |
| `PPL05-02` | Truyền `pageSize = 50` vượt trần | Hệ thống tự động kẹp về `pageSize = 20`. |
| `PPL05-03` | Người học đã luyện hết toàn bộ từ đủ điều kiện trong ngày | Trả về trạng thái rỗng `ALL_PRACTICE_COMPLETED_TODAY` kèm thông báo khen thưởng. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M05-PPL-F01` | Tạo DTO `GetPracticeWordsRequestDto` và `PracticeWordsPagedResponseDto` | Chuẩn hóa API contract | M05-T005 |

## 5. Tự kiểm M05-T005
- Đã hoàn thành đặc tả `M05-PRACTICE-PAGINATION-LIMITS-1.0`.
- Chốt biên kích thước [5, 20], cursor-based pagination và xử lý trạng thái hoàn thành bài luyện.
- Ghi nhận 2 Regression Gates (`PPL-G01`–`PPL-G02`) và 3 Test Cases (`PPL05-01`–`PPL05-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới chuẩn hóa giới hạn và phân trang bài luyện M05-T005 | WSA-7K2 |

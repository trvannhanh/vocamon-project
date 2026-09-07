# Thiết kế phạm vi câu hỏi PvE

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-PVE-QUESTION-SCOPE-1.0` |
| Task | `M08-T023` |
| Đầu vào local | `C0-T003`, `M08-T006`, `M08-T022` |
| Release gate | `C0-T002` cho staging/live |
| Phạm vi | Chọn học liệu đúng phòng, đúng trình độ và xác định fallback trước khi tạo trận PvE |
| Phiên bản | 1.0 — 2026-09-07 |

## 1. Ranh giới phòng

Phạm vi của một phòng là giao của hai cấu hình đã có trên `GymLeader`: `Theme` và `RequiredCefrLevel`. Một mục từ chỉ đủ điều kiện khi đồng thời:

- có `PublicationStatus = Published`;
- có CEFR đúng bằng `RequiredCefrLevel` của phòng;
- thuộc ít nhất một `VocabularySet` có đúng `Theme` của phòng;
- bộ từ đó đang `IsActive = true` và `IsPublic = true`.

Không mở rộng sang theme hoặc CEFR khác để đủ số lượng. `Draft`, `Recalled`, bộ từ đã ngừng dùng và bộ private không được dùng kể cả khi người chơi từng học mục từ đó.

## 2. Chính sách từ đã học và chưa học

Provider chọn xác định theo `VocabularyId` tăng dần trong từng nhóm:

1. ưu tiên từ trong phạm vi mà người chơi có trạng thái `Learning`, `Review` hoặc `Mastered`;
2. nếu chưa đủ, bù bằng từ chưa học hoặc trạng thái `New` nhưng vẫn phải nằm trong cùng phạm vi phòng;
3. nếu toàn bộ phạm vi vẫn thiếu, từ chối tạo trận bằng HTTP 422 `BATTLE_QUESTION_SET_INVALID` với `PVE_SCOPE_INSUFFICIENT_CONTENT`.

Không có fallback toàn kho, khác chủ đề hoặc khác trình độ. Cách đóng fail này tránh một trận có nội dung bất ngờ và buộc vận hành bổ sung/phát hành đúng học liệu trước khi mở phòng.

## 3. Bằng chứng và phiên bản

`BattleQuestionSetDto.PveScope` mang:

- `PolicyVersion = M08-PVE-QUESTION-SCOPE-1.0`;
- mã theme, CEFR và fallback policy;
- số item lấy từ nhóm đã học và nhóm fallback chưa học.

Mỗi item có `SelectionSource` là `LEARNED_IN_ROOM_SCOPE` hoặc `UNLEARNED_IN_ROOM_SCOPE`. Các thuộc tính phạm vi và nguồn chọn tham gia SHA-256 `ContentVersion`, nên thay đổi phạm vi hoặc phân loại sẽ tạo version khác. Snapshot đầy đủ danh sách/thứ tự vẫn thuộc `M08-T025`.

## 4. Regression gates

- `GATE-M08-023-01`: chỉ mục từ Published thuộc set active/public, đúng theme và CEFR được chọn.
- `GATE-M08-023-02`: nhóm đã học luôn được ưu tiên trước fallback chưa học trong cùng phạm vi.
- `GATE-M08-023-03`: set private/inactive, mục từ recalled hoặc sai theme không thể lọt vào trận.
- `GATE-M08-023-04`: thiếu nội dung đóng fail trước khi tạo `BattleSession`, không nới phạm vi ngầm.

Đây là nghiệm thu implementation local; `C0-T002` tiếp tục chặn staging/live.

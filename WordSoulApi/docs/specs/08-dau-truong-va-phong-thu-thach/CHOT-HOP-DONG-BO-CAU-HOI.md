# Chốt hợp đồng bộ câu hỏi trận đấu

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-BATTLE-QUESTION-SET-1.0` |
| Task | `M08-T022` |
| Đầu vào local | `C0-T003`, `M08-T004`, M02, M03 |
| Release gate | `C0-T002` cho staging/live |
| Phạm vi | Boundary cung cấp và kiểm tra bộ câu trước khi trận bắt đầu |
| Phiên bản | 1.0 — 2026-09-07 |

## 1. Quyền sở hữu và ranh giới

- M02 sở hữu mục từ, trạng thái phát hành và dữ liệu học thuật; M03 sở hữu quy tắc chấm đáp án. M08 chỉ yêu cầu một bộ câu qua `IBattleQuestionSetProvider` và không sửa `Vocabulary` hoặc tiến độ người học.
- Provider chỉ đọc mục từ `Published`. `Draft`, `Recalled`, ID không hợp lệ hoặc nội dung thiếu không được đưa vào trận.
- M08-T022 chỉ chốt contract và metadata version. Phạm vi chọn câu PvE/PvP chi tiết thuộc M08-T023/M08-T024; snapshot đầy đủ nội dung, lựa chọn và thứ tự thuộc M08-T025.

## 2. Payload nội bộ bắt buộc

`BattleQuestionSetDto` gồm:

- `ContractVersion = M08-BATTLE-QUESTION-SET-1.0`;
- `ContentVersion`: SHA-256 của danh sách item có thứ tự;
- `GradingPolicyVersion = M03-TEXT-ANSWER-NORMALIZATION-1.0`;
- đúng số item mà combat ruleset yêu cầu.

Mỗi item có `VocabularyId`, từ/prompt, đáp án server-side, CEFR difficulty, loại câu và `ContentRevision` SHA-256. ID và đáp án phải duy nhất trong bộ. Loại được phép là `MULTIPLE_CHOICE` và `SHORT_TEXT`; phát âm chưa được phép trong battle contract này.

## 3. Fail-closed trước trận

Policy trả `BATTLE_QUESTION_SET_INVALID` (HTTP 422) kèm `issueCodes` ổn định khi:

- thiếu hoặc thừa số lượng, trùng ID hay đáp án mơ hồ;
- item chưa phát hành, thiếu từ/đáp án/độ khó/content revision;
- thiếu contract/content/grading version hoặc dùng loại câu không được phép.

PvE phải kiểm tra trước khi tạo `BattleSession`. PvP phải kiểm tra trước khi gắn opponent, tạo round và chuyển sang `IN_PROGRESS`. Database constraint không cho trạng thái ngoài `MATCH_INIT` thiếu ba metadata version.

Migration gắn `LEGACY_UNVERIFIED` cho session cũ để không suy diễn version đã kiểm chứng; trận mới luôn pin metadata thật qua domain method chỉ cho ghi một lần.

## 4. Không lộ đáp án

- `CorrectAnswer` chỉ tồn tại trong payload nội bộ provider và kết quả vòng sau khi chấm.
- `RoundQuestionDto` không có `CorrectAnswer` hoặc `Meaning`; câu multiple-choice chỉ phát prompt và các lựa chọn đã xáo.
- Cùng một bộ câu và thời hạn cho hai bên PvP sẽ được khóa chi tiết trong M08-T024/M08-T025.

## 5. Regression gates

- `GATE-M08-022-01`: chỉ nội dung Published đủ đáp án, CEFR và revision được chấp nhận.
- `GATE-M08-022-02`: thiếu số lượng hoặc metadata phải lỗi trước khi trận active.
- `GATE-M08-022-03`: M08 dùng provider read-only; không ghi entity học liệu hoặc tiến độ.
- `GATE-M08-022-04`: public question không phát đáp án đúng; BattleStarted công bố ba version để client và telemetry truy vết.

Đây là nghiệm thu implementation local; `C0-T002` tiếp tục chặn staging/live.

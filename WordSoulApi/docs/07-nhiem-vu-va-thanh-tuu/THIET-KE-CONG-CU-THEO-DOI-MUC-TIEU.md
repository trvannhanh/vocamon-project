# Thiết kế công cụ theo dõi mục tiêu M07

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M07-QUEST-PROGRESS-TRACKER-1.0` |
| Task | M07-T012 |
| Đầu vào | M07-QUEST-TARGET-SPEC-1.0 (M07-T003), M07-QUEST-EVENT-CATALOG-1.0 (M07-T011) |
| Phạm vi | Bộ lắng nghe tín hiệu sự kiện (`QuestProgressTrackerConsumer`) và cập nhật tiến độ mục tiêu nhiệm vụ ngày của người học (`CurrentProgressCount / TargetCount`) |
| Tự kiểm | B-G04 |
| Phiên bản | 1.0 — 2026-08-22 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa quy trình tiếp nhận tín hiệu sự kiện học tập từ M03/M04 và cập nhật tiến độ nhiệm vụ ngày (`Quest Progress Tracker`) trong M07.

- **Cập nhật Tiến độ strictly Event-Driven (`Strict Event-Driven Progress Invariant`)**:
  - Tiến độ nhiệm vụ `CurrentProgressCount` CHỈ ĐƯỢC TĂNG khi tiếp nhận các sự kiện miền chính thức (`LearningSessionCompletedIntegrationEvent`, `ItemReviewedIntegrationEvent`).
  - CẤM tự ý tăng tiến độ bằng các request HTTP REST từ client mà không có tín hiệu sự kiện nguồn được xác thực.
- **Kẹp Trần Tiến độ bằng TargetCount (`Progress Ceiling Invariant`)**:
  - `CurrentProgressCount` kẹp tối đa bằng `TargetCount` ($\min(CurrentProgressCount + \Delta, TargetCount)$).
  - Khi `CurrentProgressCount == TargetCount`, trạng thái nhiệm vụ tự động chuyển `COMPLETED_UNCLAIMED`.

## 2. Quy trình Cập nhật Tiến độ Nhiệm vụ (Quest Tracker Workflow)

```mermaid
graph TD
    Event[Receive M03/M04 Event] --> FilterActive[Fetch Active UserQuests for Today]
    FilterActive --> MatchTarget{Event Matches TargetType?}
    MatchTarget -->|No| Ignore[Ignore Event]
    MatchTarget -->|Yes| Increment[Increment CurrentProgressCount]
    Increment --> CheckFull{CurrentProgressCount >= TargetCount?}
    CheckFull -->|Yes| MarkCompleted[Set Status = COMPLETED_UNCLAIMED & Trigger M10 Notif]
    CheckFull -->|No| SaveProgress[Save Progress to DB]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `PT-G01`: 100% sự kiện `LearningSessionCompleted` hợp lệ làm tăng `CurrentProgressCount` của nhiệm vụ tương ứng thêm 1 đơn vị.
- `PT-G02`: Nhiệm vụ đạt `TargetCount` tự động đổi trạng thái sang `COMPLETED_UNCLAIMED` trong cùng transaction.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `PT12-01` | Người dùng hoàn thành 1 phiên học mới, có nhiệm vụ "Học 1 phiên" | `CurrentProgressCount` tăng từ 0 lên 1, trạng thái chuyển `COMPLETED_UNCLAIMED`. |
| `PT12-02` | Người dùng hoàn thành phiên thứ 2 trong ngày cho nhiệm vụ TargetCount = 1 | `CurrentProgressCount` giữ nguyên bằng 1 (không tăng vượt trần TargetCount). |
| `PT12-03` | Kiểm thử hoàn tất luồng M07-QUEST-PROGRESS-TRACKER-1.0 | Đạt 100% tiêu chí nghiệm thu |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M07-PT-F01` | Tích hợp MassTransit Consumer `QuestSessionCompletedConsumer` trong Infrastructure M07 | Đảm bảo xử lý tín hiệu sự kiện học tập bất đồng bộ | M07-T011 |

## 5. Tự kiểm M07-T012
- Đã hoàn thành đặc tả `M07-QUEST-PROGRESS-TRACKER-1.0`.
- Chốt nguyên tắc cập nhật event-driven và kẹp trần tiến độ `COMPLETED_UNCLAIMED`.
- Ghi nhận 2 Regression Gates (`PT-G01`–`PT-G02`) và 3 Test Cases (`PT12-01`–`PT12-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-22 | 1.0 | Tạo mới đặc tả thiết kế công cụ theo dõi mục tiêu M07-T012 | WSA-7K2 |

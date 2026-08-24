# Thiết kế xin và xử lý quyền micro M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-MICROPHONE-PERMISSION-FLOW-1.0` |
| Task | M05-T010 |
| Đầu vào | M05-VOICE-CONSENT-NOTICE-1.0 (M05-T009) |
| Phạm vi | Thiết kế luồng yêu cầu quyền truy cập micro trên Web/Mobile, xử lý các trạng thái quyền (Granted, Denied, Prompt, Blocked) và hiển thị hướng dẫn mở khóa |
| Tự kiểm | C-G01 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa việc xin và kiểm soát quyền truy cập phần cứng microphone của thiết bị.

- **Chỉ Kích Hoạt Micro Khi Có Hành Động Người Dùng (`User-Initiated Trigger Invariant`)**:
  - Micro CHỈ được kích hoạt khi người dùng bấm vào nút "Bắt đầu thu âm" (Record Button).
  - Tuyệt đối CẤM tự động bật micro ngầm (Background Recording) hoặc giữ micro mở khi người dùng đã chuyển màn hình.
- **Xử Lý Mọi Trạng Thái Quyền Rõ Ràng (`Exhaustive Permission State Handling`)**:
  - Trạng thái `DENIED` hoặc `BLOCKED`: Hiển thị bảng chỉ dẫn từng bước cách mở lại quyền trong cài đặt trình duyệt / hệ điều hành (iOS Settings, Android App Permissions).

## 2. Luồng Yêu Cầu Quyền Micro (Microphone Permission Pipeline)

```mermaid
graph TD
    Click[User Clicks Record Button] --> CheckPerm{Browser / OS Perm State?}
    CheckPerm -->|Granted| Stream[Open MediaStream Audio Track]
    CheckPerm -->|Prompt| Request[Trigger navigator.mediaDevices.getUserMedia]
    Request --> UserChoice{User Action?}
    UserChoice -->|Allow| Stream
    UserChoice -->|Block / Deny| BlockUI[Display Unlock Microphone Guide Modal]
    CheckPerm -->|Denied / Blocked| BlockUI
    Stream --> Visualizer[Render Audio Visualizer & Start Recording]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `MPF-G01`: 100% trường hợp micro bị từ chối đều hiển thị hướng dẫn khắc phục và cung cấp tùy chọn chuyển sang nghe mẫu.
- `MPF-G02`: MediaStream audio track bị đóng ngay lập tức khi người dùng thoát khỏi màn hình luyện phát âm.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `MPF10-01` | Người dùng cho phép quyền micro lần đầu | MediaStream mở thành công, visualizer bắt đầu nhận sóng âm. |
| `MPF10-02` | Người dùng bấm "Chặn" quyền micro | Hệ thống không bị crash, hiển thị modal hướng dẫn mở lại quyền. |
| `MPF10-03` | Người dùng chuyển sang tab khác khi đang thu âm | MediaStream tự động dừng, phiên thu âm hủy an toàn không gửi dữ liệu. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M05-MPF-F01` | Triển khai hook `useMicrophoneStream` trong Frontend Client | Đóng ngắt audio track an toàn | M05-T010 |

## 5. Tự kiểm M05-T010
- Đã hoàn thành đặc tả `M05-MICROPHONE-PERMISSION-FLOW-1.0`.
- Chốt cơ chế kích hoạt micro theo tương tác người dùng, xử lý trạng thái chặn và đóng stream an toàn.
- Ghi nhận 2 Regression Gates (`MPF-G01`–`MPF-G02`) và 3 Test Cases (`MPF10-01`–`MPF10-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới thiết kế xin và xử lý quyền micro M05-T010 | WSA-7K2 |

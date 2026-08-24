# Phân tách chế độ PvE và PvP M08

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-PVE-PVP-TAXONOMY-1.0` |
| Task | M08-T002 |
| Đầu vào | M08-MATCH-DICT-1.0 (M08-T001) |
| Phạm vi | Phân định ranh giới kiến trúc và nghiệp vụ giữa chế độ Đấu quái vượt ải cá nhân (PvE Solo Challenge - Giai đoạn C) và chế độ Đối kháng thời gian thực (PvP Realtime - Giai đoạn D) |
| Tự kiểm | C-G05 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này xác lập ranh giới tách biệt rõ ràng giữa hai chế độ chơi chính của hệ thống.

- **Độc Lập Kiến Trúc PvE Khỏi Kết Nối Realtime (`PvE Realtime Isolation Invariant`)**:
  - Chế độ PvE (Giai đoạn C) hoạt động dựa trên mô hình RESTful request/response và state session có snapshot; KHÔNG yêu cầu duy trì kết nối WebSocket / SignalR liên tục.
  - Người chơi có thể thi đấu PvE mượt mà ngay cả trên mạng có độ trễ cao (High Latency).
- **Quy Tắc Thưởng & Nhiệm Vụ Riêng Biệt (`Reward & Quest Scope Separation`)**:
  - Phần thưởng vượt ải PvE (First Clear Bonus) chỉ nhận đúng 1 lần cho mỗi phòng; thi đấu lại chỉ nhận phần thưởng phụ có trần.
  - Các nhiệm vụ ngày (M07) phân biệt rõ ràng chỉ số `CountPvEMatches` và `CountPvPMatches`.

## 2. Bảng So Sánh Kiến Trúc PvE vs PvP (Taxonomy Matrix)

| Tiêu chí | Chế độ PvE (Giai đoạn C) | Chế độ PvP (Giai đoạn D) |
|---|---|---|
| **Đối thủ** | Boss / Monster AI do Server mô phỏng | Người chơi thật (Realtime Matchmaking) |
| **Giao thức mạng** | HTTPS REST API / Session Snapshot | WebSockets / SignalR Hubs |
| **Độ trễ yêu cầu** | Cho phép mạng chập chờn (Resilient) | Yêu cầu Low Latency (< 150ms) |
| **Bộ câu hỏi** | Snapshot cố định theo ải phòng | Đồng bộ câu hỏi cùng lúc cho 2 bên |
| **Xử lý ngắt kết nối** | Cho phép tiếp tục trong vòng 15 phút | Tự động xử thua sau 30s timeout |

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `PPP-G01`: Toàn bộ API của chế độ PvE không có bất kỳ phụ thuộc nào vào SignalR Hub.
- `PPP-G02`: Sự cố hạ tầng WebSocket không ảnh hưởng đến khả năng chơi PvE vượt ải.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `PPP02-01` | Tạo trận đấu PvE phòng 101 | Khởi tạo thành công phiên đấu RESTful với snapshot câu hỏi và chỉ số quái. |
| `PPP02-02` | Người chơi mất mạng 5 giây rồi gửi câu trả lời | Server chấp nhận kết quả hợp lệ nếu chưa quá thời gian tổng của trận. |
| `PPP02-03` | Người chơi cố gọi API kết nối PvP trong Giai đoạn C | Trả về thông báo tính năng đang bảo trì / sắp ra mắt trong Giai đoạn D. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M08-PPP-F01` | Tách riêng `PvEMatchController` và `PvPMatchHub` trong API Gateway | Cách ly ranh giới giao thức | M08-T002 |

## 5. Tự kiểm M08-T002
- Đã hoàn thành đặc tả `M08-PVE-PVP-TAXONOMY-1.0`.
- Chốt ma trận phân tách PvE/PvP, kiến trúc độc lập và cơ chế xử lý mạng.
- Ghi nhận 2 Regression Gates (`PPP-G01`–`PPP-G02`) và 3 Test Cases (`PPP02-01`–`PPP02-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới phân tách chế độ PvE và PvP M08-T002 | WSA-7K2 |

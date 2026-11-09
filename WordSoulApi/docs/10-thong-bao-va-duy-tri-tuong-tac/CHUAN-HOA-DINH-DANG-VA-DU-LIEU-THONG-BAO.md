# Chuẩn hóa định dạng và dữ liệu thông báo M10

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M10-NOTIFICATION-FORMAT-DATA-1.0` |
| Task | M10-T005 |
| Đầu vào | M10-NOTIFICATION-DICT-1.0 (M10-T001), M10-NOTIFICATION-TEMPLATE-ENG-1.0 (M10-T002) |
| Phạm vi | Đóng băng DTO thông điệp thông báo Push & In-app (`NotificationMessagePayload`), hỗ trợ thay thế tham số động (`Dynamic Parameter Replacement`) và đa ngôn ngữ |
| Tự kiểm | B-G01 |
| Phiên bản | 1.0 — 2026-08-22 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa định dạng và cấu trúc dữ liệu của thông điệp thông báo (`NotificationMessagePayload`) trong M10.

- **Đóng băng DTO Thông báo Chuẩn (`Notification Payload Schema Invariant`)**:
  - 100% thông báo Push Notification (Firebase FCM) và In-app Notification BẮT BUỘC tuân thủ cấu trúc DTO:
    `NotificationId`, `UserId`, `CategoryCode`, `Title`, `Body`, `DeepLinkUrl`, `PayloadJson`, `CreatedAtUtc`.
- **An toàn Thay thế Tham số Động (`Safe Dynamic Parameter Invariant`)**:
  - Việc thay thế tham số trong template (ví dụ `{UserName}`, `{DueCount}`) BẮT BUỘC có giá trị fallback an toàn khi thiếu dữ liệu (ví dụ: `{UserName}` $\to$ "Bạn học").
  - Tuyệt đối CẤM để lọt chuỗi thô chưa render (như `Hello {UserName}`) tới thiết bị người dùng.

## 2. Cấu trúc Payload Thông báo (NotificationMessagePayload Envelope)

```csharp
public class NotificationMessagePayloadDto
{
    public Guid NotificationId { get; set; }
    public Guid UserId { get; set; }
    public NotificationCategory Category { get; set; }
    
    public string Title { get; set; }
    public string Body { get; set; }
    public string DeepLinkUrl { get; set; }
    
    public Dictionary<string, string> DataPayload { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `NF-G01`: 100% payload thông báo gửi đi không chứa tham số đống chưa được thay thế (`{...}`).
- `NF-G02`: Payload JSON gửi qua FCM luôn chứa `DeepLinkUrl` hợp lệ điều hướng đúng màn hình ứng dụng.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `NF05-01` | Gửi thông báo nhắc ôn tập cho người dùng không đặt tên tài khoản | Render tiêu đề: "Chào Bạn học, bạn có 10 từ vựng cần ôn tập hôm nay!". |
| `NF05-02` | Người dùng bấm vào thông báo nhắc ôn tập trên điện thoại | App mở đúng màn hình ôn tập nhờ `DeepLinkUrl = "vocamon://review?count=10"`. |
| `NF05-03` | Kiểm thử hoàn tất luồng M10-NOTIFICATION-FORMAT-DATA-1.0 | Đạt 100% tiêu chí nghiệm thu |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M10-NF-F01` | Tạo helper `NotificationTemplateRenderer` trong Domain M10 | Xử lý thay thế template đa ngôn ngữ an toàn | M10-T002 |

## 5. Tự kiểm M10-T005
- Đã hoàn thành đặc tả `M10-NOTIFICATION-FORMAT-DATA-1.0`.
- Chốt DTO thông báo chuẩn và cơ chế render template tham số động an toàn fallback.
- Ghi nhận 2 Regression Gates (`NF-G01`–`NF-G02`) và 3 Test Cases (`NF05-01`–`NF05-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-22 | 1.0 | Tạo mới đặc tả chuẩn hóa định dạng và dữ liệu thông báo M10-T005 | WSA-7K2 |

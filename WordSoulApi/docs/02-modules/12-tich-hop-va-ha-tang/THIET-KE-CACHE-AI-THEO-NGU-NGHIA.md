# Thiết kế cache AI theo ngữ nghĩa M12

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M12-AI-SEMANTIC-CACHE-1.0` |
| Task | M12-T014 |
| Đầu vào | M12-AI-CONTENT-CONTRACT-1.0 (M12-T011), M12-STATE-REG-1.0 (M12-T031) |
| Phạm vi | Thiết kế bộ nhớ đệm ngữ nghĩa (Semantic Cache) trên Redis để tái sử dụng kết quả sinh AI cho cùng cặp `(Headword, POS, Sense, TargetLang)`, giảm độ trễ và chi phí gọi LLM |
| Tự kiểm | C-G03 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa cơ chế lưu đệm ngữ nghĩa cho các yêu cầu sinh nội dung AI.

- **Định Danh Khóa Cache Độc Lập Người Dùng (`Zero PII in Cache Key Invariant`)**:
  - Khóa cache Redis BẮT BUỘC có dạng: `wordsoul:ai:vocab:{culture}:{pos}:{canonical_hash}`.
  - Tuyệt đối không đưa `UserId` hoặc metadata người yêu cầu vào khóa cache.
- **Thời Hạn & Thu Hồi Cache Linh Hoạt (`Adaptive TTL & Eviction`)**:
  - TTL mặc định là 30 ngày cho các định nghĩa học thuật chuẩn.
  - Khi quản trị viên cập nhật hoặc thu hồi định nghĩa (Recall), cache key tương ứng bị vô hiệu hóa qua Redis Pub/Sub trong SLA <= 1s.

## 2. Luồng Vận Hành Semantic Cache (Semantic Cache Pipeline)

```mermaid
graph TD
    Req[AI Vocabulary Request] --> Hash[Generate Canonical Semantic Key]
    Hash --> Check{Redis Cache Hit?}
    Check -->|Hit| Valid{Check TTL & Version?}
    Valid -->|Valid| RetCache[Return Cached AI Payload SLA < 10ms]
    Check -->|Miss| CallLLM[Call Gemini AI API]
    Valid -->|Expired/Invalidated| CallLLM
    CallLLM --> Store[Store Response in Redis TTL=30d]
    Store --> Return[Return Fresh Payload]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `SC-G01`: 100% yêu cầu trùng khóa ngữ nghĩa trả về kết quả trong thời gian <= 15ms.
- `SC-G02`: Không có bất kỳ PII nào tồn tại trong Redis keys hoặc values của AI Cache.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `SC14-01` | Hai người dùng khác nhau yêu cầu sinh ví dụ cho cùng từ "ubiquitous" | Lần thứ hai lấy kết quả từ Semantic Cache, số lần gọi Gemini không tăng. |
| `SC14-02` | Admin thu hồi định nghĩa cũ của từ | Khóa cache bị xóa ngay lập tức, yêu cầu tiếp theo gọi sinh mới. |
| `SC14-03` | Redis tạm thời ngừng hoạt động | Hệ thống bypass cache gọi trực tiếp LLM (fail-open với degraded flag), không làm crash API. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M12-SC-F01` | Cấu hình Redis Database riêng biệt cho AI Semantic Cache (`db = 3`) | Tách biệt với Session cache | M12-T014 |

## 5. Tự kiểm M12-T014
- Đã hoàn thành đặc tả `M12-AI-SEMANTIC-CACHE-1.0`.
- Chốt cấu trúc cache key ngữ nghĩa, TTL 30 ngày và cơ chế cache eviction.
- Ghi nhận 2 Regression Gates (`SC-G01`–`SC-G02`) và 3 Test Cases (`SC14-01`–`SC14-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới thiết kế cache AI theo ngữ nghĩa M12-T014 | WSA-7K2 |

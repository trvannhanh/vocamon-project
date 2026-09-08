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

## 6. Hiện thực local

- `IAiVocabularyContentService.GenerationProfile` công bố bộ version đang chạy gồm provider, model, prompt, output contract và quality policy. Cache lookup luôn pin toàn bộ profile này.
- Semantic identity mặc định của API hiện tại là `(normalized headword, vi-vn, any, primary)`. `any/primary` có nghĩa là primary dictionary sense do đúng generation profile chọn; yêu cầu POS/sense cụ thể phải tạo identity khác, không được dùng lại entry mặc định.
- Runtime key là `wordsoul:ai:vocab:{culture}:{pos}:{sha256}`. SHA-256 bao phủ headword, culture, POS, sense, cache contract và toàn bộ generation profile; key không chứa headword, user ID hay request metadata dạng rõ.
- Redis AI cache dùng database `3`, TTL tuyệt đối 30 ngày. Value là envelope allowlist riêng, không serialize `VocabularyPreviewDto` trực tiếp và không chứa record ID, moderation ID hay user metadata.
- Read result phân biệt `HIT`, `MISS`, `STALE`, `DEGRADED`. Envelope hỏng/hết hạn/sai version bị xóa và trả `STALE`; Redis outage trả `DEGRADED` để application gọi provider mà không giả thành cache miss.
- Chỉ item `SUCCEEDED`, qua safety guard và có provenance khớp generation profile mới được ghi cache. Cache hit vẫn tạo moderation staging record mới theo requester; cache không phải source of truth hay bằng chứng phê duyệt.
- `DELETE /api/admin/ai-content/cache` cho Admin/SuperAdmin xóa exact semantic identity và publish `wordsoul:ai:vocab:invalidate`; lỗi invalidation trả `503 AI_CACHE_INVALIDATION_UNAVAILABLE` thay vì báo thành công giả.
- Unit evidence bao phủ key không lộ headword, version/POS isolation, TTL/envelope allowlist, stale cleanup, degraded read, version mismatch, invalidation Pub/Sub và hai user dùng cùng identity chỉ gọi provider một lần.
- Đo SLA Redis thật `< 15 ms` và propagation `<= 1 s` là runtime/staging evidence, tiếp tục bị khóa bởi `C0-T002`; test local không tự đóng release gate này.

## 7. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới thiết kế cache AI theo ngữ nghĩa M12-T014 | WSA-7K2 |
| 2026-09-08 | 1.1 | Hiện thực semantic key/version envelope, Redis db 3, trạng thái stale/degraded, invalidation và unit evidence | Codex |

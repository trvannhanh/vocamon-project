# Thiết kế suy giảm AI và ảnh M12

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M12-AI-IMAGE-DEGRADATION-1.0` |
| Task | M12-T016 |
| Đầu vào | M12-AI-CONTENT-CONTRACT-1.1 (M12-T011), M12-IMAGE-SEARCH-ATTRIBUTION-1.0 (M12-T015) |
| Phạm vi | Thiết kế các tầng dự phòng (Graceful Degradation) khi dịch vụ AI LLM hoặc Image Search bên ngoài bị lỗi, nghẽn mạng hoặc vượt hạn mức chi phí |
| Tự kiểm | C-G03, REL-03 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này định nghĩa hành vi của hệ thống khi các dịch vụ AI và tìm kiếm ảnh gặp sự cố.

- **Không Gián Đoạn Luồng Tạo Nội Dung Thủ Công (`Manual Flow Continuity`)**:
  - Sự cố AI hoặc kho ảnh bên ngoài TUYỆT ĐỐI KHÔNG làm tê liệt khả năng nhập từ vựng thủ công của Content Creator.
  - UI tự động chuyển sang chế độ `MANUAL_ENTRY_ONLY` với thông báo thân thiện.
- **Tầng Dự Phòng Suy Giảm 3 Cấp (`3-Tier Fallback Hierarchy`)**:
  - **Tầng 1 (Bình thường)**: Gọi AI/Image Provider API thời gian thực.
  - **Tầng 2 (Suy giảm nhẹ)**: Trả về dữ liệu từ Semantic Cache hoặc kho hình ảnh minh họa mặc định có sẵn (System Default Graphics).
  - **Tầng 3 (Ngắt hoàn toàn)**: Hiển thị icon POS chuẩn (SVG) và yêu cầu người dùng nhập định nghĩa thủ công; Circuit Breaker mở trạng thái `OPEN` trong 5 phút.

## 2. Mô hình Suy Giảm Năng Lực AI & Ảnh (Degradation State Machine)

```mermaid
graph TD
    Request[AI/Image Generation Request] --> Breaker{Circuit Breaker State?}
    Breaker -->|Open| Fallback[Fast Fail SLA < 2ms -> Return Local Mock / Text Only]
    Breaker -->|Closed / Half-Open| Call[Call External Provider]
    Call --> Result{Provider Success?}
    Result -->|Success| Normal[Return Real Data]
    Result -->|Timeout / 5xx / 429| Record[Increment Failure Count]
    Record --> Trip{Failure Rate > 50% over 30s?}
    Trip -->|Yes| TripOpen[Trip Breaker to OPEN & Alert M11]
    Trip -->|No| Fallback
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `AID-G01`: Khi Gemini AI hoặc Unsplash API sập, phản hồi fallback trả về trong thời gian <= 5ms mà không gây treo thread.
- `AID-G02`: Sự cố AI không làm phát sinh HTTP 500 ra ngoài Client API Gateway.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `AID16-01` | Gemini AI API trả về HTTP 429 Quota Exceeded | Circuit breaker kích hoạt fallback, trả về `AI_TEMPORARILY_UNAVAILABLE` kèm gợi ý nhập tay. |
| `AID16-02` | Unsplash API timeout quá 3000ms | Hệ thống tự động chuyển sang trả về bộ icon đồ họa có sẵn trong hệ thống. |
| `AID16-03` | Provider phục hồi hoạt động bình thường | Trạng thái Half-Open thử nghiệm 3 requests thành công và tự động chuyển về Closed. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M12-AID-F01` | Tích hợp Polly Circuit Breaker cho `GeminiHttpClient` và `UnsplashHttpClient` | Chuẩn hóa cấu hình resilience | M12-T016 |

### 4.1. Hiện thực local 2026-09-09

- `IAiVocabularyContentService` và `IImageSearchService` mặc định dùng implementation disabled/no-egress. Provider thật chỉ được đăng ký khi cả feature flag tương ứng và `Features:ReleaseGates:C0T002Satisfied` cùng bật.
- Hai typed HTTP client dùng chung resilience pipeline: timeout 3 giây; circuit breaker mở 5 phút khi tỷ lệ lỗi từ 50% trong cửa sổ 30 giây với tối thiểu 4 request; `408`, `429`, `5xx` và lỗi transport được tính là lỗi.
- Pipeline cố ý không có automatic retry. Retry do người dùng chủ động thực hiện và vẫn chịu circuit breaker, tránh vòng lặp gọi provider/hết quota.
- AI lỗi trả `MANUAL_ENTRY_ONLY`, `ManualEntryAllowed=true` và mã hiển thị `AI_TEMPORARILY_UNAVAILABLE`; kết quả lỗi không được stage kiểm duyệt hoặc ghi semantic cache. Học liệu đã có tiếp tục được trả mà không gọi provider.
- Ảnh lỗi, không có kết quả hoặc capability bị tắt trả `SYSTEM_DEFAULT_GRAPHIC`, `FallbackAssetKey=pos-generic` và vẫn cho phép upload thủ công. Candidate ngoài không được tự xuất bản theo M12-T015.
- Polly transport breaker chỉ là lớp bảo vệ runtime. Việc bật provider live và phục hồi phát hành vẫn cần `C0-T002`, health/contract probe và canary theo D-025; test phục hồi ba request của `AID16-03` là evidence staging, không được suy diễn từ test local.

### 4.2. Bằng chứng tự động local

| Phạm vi | Kết quả |
|---|---|
| Gemini 429/disabled | Trả fallback nhập tay; một request không tự retry |
| Image no-result/provider failure/disabled | Trả graphic hệ thống và cho phép upload thủ công |
| Circuit breaker | 4 lỗi liên tiếp mở circuit; request kế tiếp không chạm handler/provider |
| Content continuity | Học liệu hiện hữu không gọi AI; AI lỗi không stage/cache |
| Regression | 807 unit + 85 integration đạt; solution build đạt |

## 5. Tự kiểm M12-T016
- Đã hoàn thành đặc tả và hiện thực local `M12-AI-IMAGE-DEGRADATION-1.0`.
- Chốt 3 tầng fallback, feature/release gate, timeout, circuit breaker không automatic retry và tính liên tục của luồng nhập thủ công/học liệu hiện hữu.
- Ghi nhận 2 Regression Gates (`AID-G01`–`AID-G02`) và 3 Test Cases (`AID16-01`–`AID16-03`).
- `AID16-03` và SLA provider thật tiếp tục chờ evidence staging/live của `C0-T002`; không dùng local fake để đóng release gate.

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới thiết kế suy giảm AI và ảnh M12-T016 | WSA-7K2 |
| 2026-09-09 | 1.1 | Hiện thực no-egress default, release gate, timeout/circuit breaker không retry và response degradation có thể hiển thị | Codex |

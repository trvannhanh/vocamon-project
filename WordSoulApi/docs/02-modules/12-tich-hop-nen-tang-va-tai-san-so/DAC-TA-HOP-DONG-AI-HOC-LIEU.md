# Đặc tả hợp đồng AI học liệu M12

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M12-AI-CONTENT-CONTRACT-1.1` |
| Task | M12-T011 |
| Đầu vào | M12-CONTRACT-1.0 (M12-T004), M02-VOCAB-DICT-1.0 (M02-T001) |
| Phạm vi | Đặc tả cấu trúc yêu cầu và phản hồi sinh/gợi ý học liệu với Google Gemini AI Adapter, quản lý phiên bản prompt, xử lý lỗi từng phần và định dạng JSON có cấu trúc |
| Tự kiểm | C-G03 |
| Phiên bản | 1.2 — 2026-09-25 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa giao thức tương tác giữa M02 và M12 AI Gateway (`GoogleGeminiAiAdapter`).

- **Định dạng Có Cấu Trúc Bắt Buộc (`Strict Structured Output Invariant`)**:
  - Toàn bộ phản hồi từ Gemini AI BẮT BUỘC tuân thủ JSON Schema được định nghĩa trước (`AiVocabularyGenerationResponse`).
  - M12 chịu trách nhiệm parse, validate kiểu dữ liệu và từ chối nếu output chứa markdown thừa hoặc cấu trúc rỗng.
- **Bảo Vệ Tính Riêng Tư & Chặn PII (`Zero PII Injection Invariant`)**:
  - Prompt gửi sang LLM tuyệt đối không chứa `UserId`, `Email`, IP hoặc bất kỳ thông tin nhận dạng cá nhân nào.
  - Chỉ gửi các tham số học thuật: Headword, POS, CEFR Level, Context Domain, Target Culture.
- **Khả Năng Xử Lý Lỗi Từng Phần (`Partial Item Failure Invariant`)**:
  - Khi gửi batch nhiều từ, nếu một từ thất bại hoặc không thể sinh câu ví dụ, các từ hợp lệ còn lại vẫn được trả về kèm trạng thái `PARTIAL_SUCCESS`.

## 2. Luồng Sinh Học Liệu AI (AI Vocabulary Generation Pipeline)

```mermaid
graph TD
    M02[M02 Content Creator Request] --> Clean[M12 Prompt Sanitizer & PII Stripper]
    Clean --> Provider[Gemini AI Provider API]
    Provider --> Val{Valid JSON & Schema?}
    Val -->|No / Corrupted| Fallback[Return MALFORMED_AI_RESPONSE]
    Val -->|Yes| Provenance[Inject Provenance Metadata: Model, PromptVersion, TokenUsage]
    Provenance --> Response[Return Structured AiContentPayload to M02 Staging]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `AI-G01`: 100% prompt gửi tới Gemini AI được kiểm duyệt không chứa PII.
- `AI-G02`: Payload phản hồi không hợp lệ schema bị từ chối ngay tại tầng Adapter và ghi nhận log mã lỗi chuẩn.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `AI11-01` | Gửi yêu cầu sinh nghĩa và 3 ví dụ cho từ "resilience" cấp độ B2 | Nhận về JSON đúng schema, đầy đủ IPA, định nghĩa tiếng Việt, 3 câu ví dụ và token metadata. |
| `AI11-02` | Gemini trả về output bị cắt đứt giữa chừng do chạm max token | M12 bắt lỗi schema validation, trả về `AI_PAYLOAD_TRUNCATED` không đẩy sang M02. |
| `AI11-03` | Batch 5 từ có 1 từ bị vi phạm an toàn nội dung (Safety trigger) | 4 từ đạt chuẩn được trả về kèm cờ cảnh báo cho từ bị chặn. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M12-AI-F01` | Đã hiện thực `GeminiAiService` với `responseMimeType` và `responseSchema` nghiêm ngặt | Đã xử lý; regression khóa structured output và strict parsing | M12-T011 |

## 5. Tự kiểm M12-T011
- Đã hoàn thành đặc tả `M12-AI-CONTENT-CONTRACT-1.1`.
- Chốt schema JSON strict, zero PII và cơ chế partial success.
- Ghi nhận 2 Regression Gates (`AI-G01`–`AI-G02`) và 3 Test Cases (`AI11-01`–`AI11-03`).

### 5.1. Hiện thực local

- Application dùng boundary provider-neutral `IAiVocabularyContentService`; tên Gemini chỉ còn ở adapter Infrastructure và composition root.
- Request gồm `requestItemId` tổng hợp cục bộ, `headword` và `targetPartOfSpeech`; không nhận hay gửi user ID, email, IP hoặc context hồ sơ. Adapter và application đều từ chối result lệch headword/POS hoặc trùng request item ID.
- Adapter yêu cầu `responseMimeType = application/json` và `responseSchema` với danh sách trường bắt buộc, enum part-of-speech/CEFR và confidence `[0,1]`.
- Parser strict phân biệt `SUCCEEDED`, `PARTIAL_SUCCESS`, `FAILED` ở batch và `SUCCEEDED`, `MISSING`, `INVALID`, `UNCERTAIN`, `REJECTED` ở từng item.
- Item thừa, thiếu, trùng, confidence dưới `0.60`, output Markdown, JSON sai cấu trúc và response bị cắt đều có reason code; không bị thu gọn thành danh sách rỗng.
- Kết quả preview công bố contract/provider/model/prompt version và chỉ cache item thành công. Adapter không log raw prompt, raw provider response hoặc API key; credential đi trong header `x-goog-api-key`, không nằm trong URL.

Provider thật và release staging/live vẫn bị khóa bởi `C0-T002`; kiểm thử local dùng HTTP handler giả lập và không cần credential.

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới đặc tả hợp đồng AI học liệu M12-T011 | WSA-7K2 |
| 2026-09-08 | 1.1 | Hiện thực boundary provider-neutral, strict schema, provenance và kết quả từng item | WSA-7K2 |
| 2026-09-25 | 1.2 | Thêm target POS, kiểm tra sense identity và tăng prompt/content contract lên 1.1 | WSA-7K2 |

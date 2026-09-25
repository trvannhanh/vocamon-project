# Chuẩn hóa yêu cầu AI xem trước

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M02-AI-PREVIEW-REQUEST-1.1` |
| Task | `M02-T024` |
| Đầu vào | `C0-T002`, `M02-T002`, `M02-T006`, `M12` (`M12-AI-CONTENT-CONTRACT-1.1`) |
| Phạm vi | Chuẩn hóa cấu trúc yêu cầu tạo nội dung AI ở chế độ xem trước (AI Preview Generation Request), bao gồm giới hạn batch, mã ngữ cảnh từ điển và cờ cảnh báo rủi ro |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.1 — 2026-09-25 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Giới hạn số lượng từ trong một yêu cầu (Batch Size Bound)**: Mỗi yêu cầu xem trước AI (`AiContentPreviewBatchRequestDto`) chỉ được phép chứa tối đa `MaxWordsPerBatch = 20` từ vựng để tránh quá tải token và giới hạn thời gian chờ timeout.
2. **Item-Level Independence Invariant**: Lỗi hoặc cảnh báo của một từ (ví dụ: bị từ chối an toàn, thiếu nghĩa phù hợp) không được làm gián đoạn hay thất bại toàn bộ batch. Mỗi phần tử trong mảng kết quả phản hồi phải có trạng thái (`Status = PENDING | SUCCESS | FAILED | SAFETY_REJECTED`) và lý do độc lập.
3. **Không lưu trực tiếp vào cơ sở dữ liệu công khai (Zero Auto-Publish Invariant)**: Dữ liệu do AI sinh ra ở bước xem trước bắt buộc chỉ được lưu ở vùng nhớ tạm hoặc trả về client; không bao giờ được ghi đè trực tiếp vào bảng học liệu chính thức (`Vocabulary`, `Definitions`) trước khi có bước xác nhận biên tập của con người (Human-in-the-loop).

---

## 2. Mô hình DTO Schema & Luồng xử lý

```mermaid
sequenceDiagram
    autonumber
    actor Admin as Quản trị viên / Biên tập viên
    participant Web as M02 Frontend / API
    participant Reuse as M02 Reuse Engine (M02-T025)
    participant M12 as M12 AI Integration Gateway

    Admin->>Web: Gửi yêu cầu sinh nội dung AI cho N từ
    Web->>Web: Validate N <= 20 & Chuẩn hóa Canonical Words
    Web->>Reuse: Kiểm tra kho học liệu hiện có (Exact Match)
    alt Đã có học liệu chuẩn trong kho
        Reuse-->>Web: Trả về nội dung có sẵn (REUSED)
    else Chưa có hoặc yêu cầu sinh mới
        Web->>M12: Gửi GenerateAiContentCommand (M12-AI-CONTENT-CONTRACT-1.1)
        M12-->>Web: Trả về kết quả từng từ kèm Safety Flags & Tokens
    end
    Web-->>Admin: Trả về AiContentPreviewBatchResponseDto
```

### DTO Schema

```csharp
public class AiContentPreviewBatchRequestDto
{
    public Guid RequestId { get; set; } = Guid.NewGuid();
    public string TargetCulture { get; set; } = "en-US";
    public List<WordPreviewItemRequestDto> Items { get; set; } = new();
}

public class WordPreviewItemRequestDto
{
    public string CanonicalWord { get; set; } = string.Empty;
    public string? PartOfSpeechHint { get; set; }
    public string? TopicContext { get; set; }
}

public class AiContentPreviewBatchResponseDto
{
    public Guid RequestId { get; set; }
    public DateTime ProcessedAtUtc { get; set; } = DateTime.UtcNow;
    public List<WordPreviewItemResultDto> Results { get; set; } = new();
}

public class WordPreviewItemResultDto
{
    public string CanonicalWord { get; set; } = string.Empty;
    public string Status { get; set; } = "SUCCESS"; // SUCCESS, REUSED, FAILED, SAFETY_REJECTED
    public string? ErrorMessage { get; set; }
    public AiGeneratedVocabularyPayloadDto? Payload { get; set; }
    public AiProvenanceMetadataDto Provenance { get; set; } = new();
}

public class AiGeneratedVocabularyPayloadDto
{
    public string Ipa { get; set; } = string.Empty;
    public string PrimaryMeaningVi { get; set; } = string.Empty;
    public string ExampleSentenceEn { get; set; } = string.Empty;
    public string ExampleSentenceVi { get; set; } = string.Empty;
    public List<string> Distractors { get; set; } = new();
}

public class AiProvenanceMetadataDto
{
    public string Provider { get; set; } = "Gemini";
    public string ModelVersion { get; set; } = "gemini-1.5-flash";
    public string PromptVersion { get; set; } = "v1.2";
    public int TokensConsumed { get; set; }
    public bool SafetyFlagged { get; set; }
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M02-024-01`**: Mọi request có số lượng từ vượt quá 20 từ phải bị từ chối ngay tại tầng API validation với mã lỗi `BATCH_SIZE_EXCEEDED` (HTTP 400).
- **`GATE-M02-024-02`**: Không bản ghi nào trong mảng kết quả preview được phép tồn tại trong bảng `Vocabulary` nếu chưa được gửi qua lệnh `ConfirmPublishCommand`.

### Test Cases
1. **`TC-M02-024-01` (Batch Size Validation)**: Gửi request gồm 21 từ vựng. Kết quả mong đợi: Hệ thống trả về HTTP 400 kèm chi tiết lỗi `Max allowed words per batch is 20`.
2. **`TC-M02-024-02` (Partial Item Safety Rejection)**: Gửi batch 3 từ: `["apple", "violent_word_trigger", "banana"]`. Kết quả mong đợi: `apple` và `banana` có `Status = SUCCESS`, `violent_word_trigger` có `Status = SAFETY_REJECTED`, batch response trả về HTTP 200 thành công một phần.
3. **`TC-M02-024-03` (Zero DB Pollution)**: Thực hiện yêu cầu xem trước thành công 5 từ vựng. Truy vấn cơ sở dữ liệu `SELECT COUNT(*) FROM Vocabularies WHERE CanonicalWord IN (...)`. Kết quả mong đợi: Số lượng bản ghi mới = 0.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đã tích hợp trực tiếp với hợp đồng `M12-AI-CONTENT-CONTRACT-1.1` (`M12-T011` / `D-373`, `D-496`).
- Dữ liệu preview hoàn toàn cách ly với dữ liệu sản xuất, phục vụ bước biên tập `M02-T026`.
- Runtime giữ response array hiện hữu để tương thích learner/admin/mobile. Mỗi item mang `AiStatus`, reason, confidence, quality flags và provider/model/prompt/contract version; nội dung catalog dùng `REUSED` + `WORDSOUL_CATALOG`.
- `AiPreviewRequestPolicy` kiểm tra tối đa 20 item, từ rỗng/control character/độ dài trước mọi DB/cache/provider call. Vượt giới hạn trả RFC 7807 HTTP 400 với `code=BATCH_SIZE_EXCEEDED`, `submittedCount` và `maximumCount`.
- Request trùng canonical vẫn nhận một result cho mỗi input nhưng DB/cache/provider chỉ xử lý canonical word một lần. Nếu catalog có cả bản hệ thống và custom cùng headword, preview chọn bản hệ thống rồi ID nhỏ nhất; chọn theo sense/part-of-speech thuộc `M02-T025`.
- Provider bỏ sót item vẫn tạo failure item có đầy đủ batch provenance, issue/degradation metadata và cho nhập tay; không làm mất các item thành công.
- Preview AI hợp lệ có thể vào vùng moderation staging append-only nhưng không tạo `Vocabulary`/`VocabularySet`; publish vẫn cần luồng duyệt và materialize riêng.
- Nếu request bị hủy sau khi một số item đã stage/cache, dữ liệu tạm đã commit có thể còn lại để cleanup theo TTL của `M02-T027`; đây không phải học liệu đã publish.
- Learner web dùng cùng giới hạn 20. Provider thật tiếp tục phụ thuộc feature flag và `C0-T002`.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, invariant, Mermaid/DTO, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-400`, `D-504` | Preview độc lập, giới hạn batch tại application boundary và giữ API array tương thích |

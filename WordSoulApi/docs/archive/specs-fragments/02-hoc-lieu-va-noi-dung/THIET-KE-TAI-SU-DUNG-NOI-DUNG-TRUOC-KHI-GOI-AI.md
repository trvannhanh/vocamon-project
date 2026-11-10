# Thiết kế tái sử dụng nội dung trước khi gọi AI

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M02-CONTENT-REUSE-PRE-AI-1.1` |
| Task | `M02-T025` |
| Đầu vào | `C0-T002`, `M02-T004`, `M02-T024` |
| Phạm vi | Cơ chế tra cứu đối soát kho học liệu sẵn có trước khi phát lệnh gọi mô hình AI ngoài, giảm chi phí token và tránh tạo trùng từ vựng |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.1 — 2026-09-25 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Pre-AI Lookup Invariant**: Với mọi từ trong danh sách yêu cầu, hệ thống bắt buộc thực hiện kiểm tra đối soát kho dữ liệu từ điển chuẩn hóa (`CanonicalWord`, `PartOfSpeech`) và bộ nhớ đệm ngữ nghĩa Semantic Cache trước khi quyết định gọi LLM bên ngoài.
2. **Không trộn nghĩa khác loại từ (Strict Sense Isolation)**: Khi tìm thấy từ đã tồn tại nhưng khác loại từ hoặc ngữ cảnh mục tiêu (ví dụ: `run` (v) vs `run` (n)), hệ thống không được tự động gộp (merge) mà phải hiển thị rõ các nghĩa đã có để biên tập viên quyết định có sinh thêm nghĩa mới hay không.
3. **Audit Token Savings**: Ghi nhận tỷ lệ tiết kiệm token (`ReusedWordCount / TotalRequestedWords`) trong nhật ký xử lý lô để phục vụ đối soát chi phí vận hành.

---

## 2. Luồng Kiểm Tra và Tái Sử Dụng

```mermaid
flowchart TD
    Start([Nhận từ cần sinh]) --> Normalize[Chuẩn hóa Canonical & Lowercase]
    Normalize --> QueryDB[(Truy vấn Vocabulary DB)]
    QueryDB --> CheckExist{Đã có trong DB?}
    
    CheckExist -- Có --> CheckPOS{Khớp PartOfSpeech?}
    CheckPOS -- Một sense duy nhất khớp hoàn toàn --> ReturnReused[Đánh dấu REUSED - Trả về dữ liệu có sẵn]
    CheckPOS -- Nhiều nghĩa cùng POS --> ShowDisambiguation
    CheckPOS -- Khác POS --> ShowDisambiguation[Gắn cờ DIFFERENT_POS - Cho phép sinh thêm]
    
    CheckExist -- Không --> QueryCache[(Kiểm tra Semantic Cache)]
    QueryCache -- Cache Hit --> ReturnCache[Đánh dấu CACHED - Trả về từ Cache]
    QueryCache -- Cache Miss --> CallLLM[Gọi External AI Model]
```

### Schema Báo Cáo Tái Sử Dụng

```csharp
public class PreAiContentReuseResultDto
{
    public string CanonicalWord { get; set; } = string.Empty;
    public bool IsReused { get; set; }
    public string ReuseSource { get; set; } = "NONE"; // NONE, DATABASE_EXACT, SEMANTIC_CACHE
    public int? ExistingVocabularyId { get; set; }
    public List<ExistingDefinitionSummaryDto> ExistingDefinitions { get; set; } = new();
    public string Recommendation { get; set; } = "CALL_AI"; // REUSE_AS_IS, CALL_AI_FOR_NEW_SENSE, CALL_AI
}

public class ExistingDefinitionSummaryDto
{
    public int VocabularyId { get; set; }
    public string PartOfSpeech { get; set; } = string.Empty;
    public string MeaningVi { get; set; } = string.Empty;
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M02-025-01`**: Nếu từ yêu cầu đã có đúng một sense trong DB với đúng loại từ, đủ nghĩa và `PublicationStatus = Published`, hệ thống không được thực hiện cuộc gọi HTTP tới Gemini AI API. Nhiều nghĩa cùng POS phải trả `SELECT_SENSE`/`REQUIRES_DISAMBIGUATION`, không tự reuse.
- **`GATE-M02-025-02`**: Từ đồng âm khác nghĩa (khác POS) không bao giờ bị ghi đè lên bản ghi cũ khi sinh nghĩa mới.

### Test Cases
1. **`TC-M02-025-01` (Exact Existing Word Reuse)**: Gửi từ `"hello"` (noun) đã tồn tại trong DB. Kết quả mong đợi: `IsReused = true`, `ReuseSource = "DATABASE_EXACT"`, không tiêu tốn token AI.
2. **`TC-M02-025-02` (Different POS Differentiation)**: Gửi từ `"record"` (verb) khi DB chỉ mới có `"record"` (noun). Kết quả mong đợi: `Recommendation = "CALL_AI_FOR_NEW_SENSE"`, hiển thị nghĩa noun hiện có và cho phép tạo nghĩa verb.
3. **`TC-M02-025-03` (Cache Hit Reuse)**: Gửi từ `"sustainable"` vừa được tạo và lưu trong Semantic Cache 5 phút trước. Kết quả mong đợi: Trả về nội dung từ Semantic Cache, `ReuseSource = "SEMANTIC_CACHE"`.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo tương thích với cơ chế Semantic Cache trong `M12-AI-SEMANTIC-CACHE-1.0` (`M12-T014` / `D-376`).

### Hiện thực runtime 1.1

- API giữ `words: string[]` để tương thích client hiện tại và bổ sung `items: [{ word, partOfSpeech }]` cho yêu cầu sense-aware. Hai shape loại trừ nhau; tổng số item vẫn chịu giới hạn 20 của `M02-AI-PREVIEW-REQUEST-1.1`.
- Catalog lookup chỉ tự tái sử dụng `VocabularyPublicationStatus.Published`. Khi có POS mục tiêu, chỉ candidate cùng POS mới được `DATABASE_EXACT`; candidate khác POS được trả trong `existingDefinitions` với `CALL_AI_FOR_NEW_SENSE`.
- Khi request cũ không chỉ rõ POS nhưng catalog có nhiều POS, runtime trả `REQUIRES_DISAMBIGUATION`/`SELECT_SENSE` và không gọi cache/provider. Client có thể gửi lại item với POS đã chọn.
- Semantic cache identity ghim `headword + partOfSpeech + senseKey`; cache hit trả `SEMANTIC_CACHE`, còn content thiếu provenance hoặc lệch POS bị coi là stale. Provider contract/prompt tăng lên `M12-AI-CONTENT-CONTRACT-1.1`/`VOCABULARY-METADATA-1.1`, mang POS mục tiêu và từ chối output sai POS bằng `AI_ITEM_PART_OF_SPEECH_MISMATCH`.
- Mọi result trả `isReused`, `reuseSource`, `reuseRecommendation`, `reuseReasonCode` và `existingDefinitions`. Batch log chỉ ghi count, policy version và tỷ lệ reuse; không ghi từ, nghĩa hay raw provider payload.
- Preview/cache hit AI vẫn đi qua moderation staging. Không có nhánh nào tự tạo hoặc ghi đè `Vocabulary`; biên tập/publish tiếp tục thuộc `M02-T026`.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Mermaid, DTO, gates, findings |
| Regression gates | Đạt | Exact published reuse, different POS, ambiguous POS, cache hit và provider POS mismatch được test |
| Quyết định kiến trúc | `D-401`, `D-505` | Contract gốc và lựa chọn hiện thực sense-aware, tương thích ngược |

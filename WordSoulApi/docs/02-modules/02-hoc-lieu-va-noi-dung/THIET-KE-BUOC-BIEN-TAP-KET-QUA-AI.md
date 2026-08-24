# Thiết kế bước biên tập kết quả AI

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M02-AI-CONTENT-EDITOR-FLOW-1.0` |
| Task | `M02-T026` |
| Đầu vào | `C0-T002`, `M02-T006`, `M02-T024`, `M02-T025` |
| Phạm vi | Quy trình làm việc của biên tập viên (Human-in-the-loop) để chỉnh sửa, hoàn thiện và phê duyệt nội dung do AI sinh ra trước khi công bố vào kho từ vựng |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Human Oversight Invariant**: Mọi nội dung do AI tạo ra bắt buộc phải trải qua giao diện biên tập (`AiContentEditorWorkbench`) nơi biên tập viên có quyền chỉnh sửa từng trường độc lập (IPA, nghĩa tiếng Việt, câu ví dụ, từ gây nhiễu).
2. **Provenance Preservation on Edit**: Khi biên tập viên chỉnh sửa bất kỳ trường nào, metadata nguồn gốc (`Origin = AI_GENERATED`) vẫn được lưu giữ, kèm theo cờ `IsHumanEdited = true`, `EditedByUserId` và `EditedAtUtc`.
3. **Mandatory Field Integrity**: Không cho phép duyệt xuất bản (`ApprovePublish`) nếu thiếu bất kỳ trường bắt buộc nào (Canonical Word, IPA hợp lệ, Nghĩa tiếng Việt không rỗng, tối thiểu 1 câu ví dụ).

---

## 2. Luồng Biên Tập và Phê Duyệt

```mermaid
stateDiagram-v2
    [*] --> DRAFT_AI: Sinh từ AI (Chờ duyệt)
    DRAFT_AI --> IN_EDITING: Biên tập viên mở chỉnh sửa
    IN_EDITING --> IN_EDITING: Chỉnh sửa IPA / Nghĩa / Ví dụ
    IN_EDITING --> REJECTED: Từ chối / Xóa bỏ
    IN_EDITING --> APPROVED: Duyệt & Xác nhận xuất bản
    APPROVED --> [*]: Đưa vào Vocabulary chính thức
    REJECTED --> [*]: Chuyển vào thùng rác / Không tái xuất bản
```

### DTO Biên Tập và Phê Duyệt

```csharp
public class EditAiContentDraftCommandDto
{
    public Guid DraftId { get; set; }
    public string CanonicalWord { get; set; } = string.Empty;
    public string PartOfSpeech { get; set; } = string.Empty;
    public string Ipa { get; set; } = string.Empty;
    public string PrimaryMeaningVi { get; set; } = string.Empty;
    public string ExampleSentenceEn { get; set; } = string.Empty;
    public string ExampleSentenceVi { get; set; } = string.Empty;
    public List<string> Distractors { get; set; } = new();
    public Guid EditorUserId { get; set; }
}

public class ApproveAiContentDraftCommandDto
{
    public Guid DraftId { get; set; }
    public Guid ApproverUserId { get; set; }
    public string? ApprovalNotes { get; set; }
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M02-026-01`**: Thao tác duyệt xuất bản (`ApproveAiContentDraft`) phải bị chặn nếu trường `Ipa` không tuân thủ định dạng chuẩn ngữ âm hoặc `PrimaryMeaningVi` để trống.
- **`GATE-M02-026-02`**: Bản ghi được biên tập phải lưu giữ đầy đủ cả hai thông tin: nguồn AI ban đầu (`AiModel`) và thông tin người sửa (`EditedByUserId`).

### Test Cases
1. **`TC-M02-026-01` (Field Validation on Approval)**: Gửi lệnh duyệt một draft AI bị thiếu `PrimaryMeaningVi`. Kết quả mong đợi: Trả về HTTP 422 `UNPROCESSABLE_ENTITY` với lỗi `MeaningVi is required`.
2. **`TC-M02-026-02` (Provenance Tracking on Edit)**: Biên tập viên sửa câu ví dụ của draft từ `"He is fast."` thành `"He is a fast runner."`. Kết quả mong đợi: `IsHumanEdited = true`, `EditedByUserId` được ghi nhận, `Origin` vẫn giữ `AI_GENERATED`.
3. **`TC-M02-026-03` (Draft Rejection)**: Biên tập viên từ chối draft với lý do `"Inaccurate meaning"`. Kết quả mong đợi: Draft chuyển sang trạng thái `REJECTED`, không xuất hiện trong kho từ vựng người học.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo thực thi nguyên tắc Human-in-the-loop từ `M12-AI-PROVENANCE-MODERATION-1.0` (`M12-T013` / `D-375`).

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, State diagram, DTO, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-402` | Ghi nhận quy trình biên tập và phê duyệt nội dung AI |

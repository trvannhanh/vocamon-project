# Chuẩn hóa yêu cầu đánh giá phát âm

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-PRONUNCIATION-EVAL-REQUEST-1.0` |
| Task | `M05-T017` |
| Đầu vào | `C0-T002`, `M05-T008`, `M05-T013`, `M12` (`M12-PRONUNCIATION-STT-CONTRACT-1.0`) |
| Phạm vi | Chuẩn hóa cấu trúc gói tin yêu cầu chấm điểm phát âm (Pronunciation Assessment Request) gửi từ client tới server và chuyển tiếp tới STT engine |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Explicit Dialect Binding**: Mỗi yêu cầu đánh giá bắt buộc phải gắn kèm mã phương ngữ mục tiêu (`TargetAccent = en-US | en-GB`) và phiên bản từ điển IPA tham chiếu (`DictionaryVersion`).
2. **Idempotency Key Invariant**: Yêu cầu phải chứa một mã định danh ngẫu nhiên duy nhất của lần thu âm (`AudioAttemptId = Guid`). Nếu cùng một `AudioAttemptId` được gửi lại (do mạng lag hoặc retry), server phải trả về kết quả đã tính trước đó mà không trừ thêm quota hay tạo thêm bản ghi học tập.
3. **Data Minimization (Zero Extraneous PII)**: Gói tin chỉ chứa các trường cần thiết phục vụ việc chấm điểm (Audio Payload, Canonical Word, IPA, Accent), không gửi kèm tên, email hay dữ liệu profile người dùng sang bên thứ 3.

---

## 2. DTO Schema Yêu Cầu Đánh Giá

```mermaid
sequenceDiagram
    autonumber
    actor Learner as Người học
    participant App as Vocamon Client
    participant API as WordSoul Backend API
    participant STT as Azure Speech STT Engine

    Learner->>App: Bấm "Gửi chấm điểm"
    App->>API: POST /api/v1/pronunciation/evaluate (PronunciationEvaluationRequestDto)
    API->>API: Validate Idempotency & Audio Header
    API->>STT: Chuyển tiếp tới Pronunciation Assessment API
    STT-->>API: Trả về kết quả thô kèm điểm âm vị
    API->>API: Áp dụng chính sách ngưỡng điểm & Chuẩn hóa DTO
    API-->>App: Trả về PronunciationEvaluationResponseDto
```

```csharp
public class PronunciationEvaluationRequestDto
{
    public Guid AudioAttemptId { get; set; } = Guid.NewGuid();
    public Guid VocabularyId { get; set; }
    public string CanonicalWord { get; set; } = string.Empty;
    public string ReferenceIpa { get; set; } = string.Empty;
    public string TargetAccent { get; set; } = "en-US"; // en-US, en-GB
    public string AudioBase64OrUri { get; set; } = string.Empty;
    public string AudioEncoding { get; set; } = "audio/webm;codecs=opus";
    public double AudioDurationSeconds { get; set; }
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M05-017-01`**: Mọi request thiếu `AudioAttemptId` hoặc `TargetAccent` không thuộc danh sách hỗ trợ (`en-US`, `en-GB`) phải bị từ chối với HTTP 400 `INVALID_REQUEST_PAYLOAD`.
- **`GATE-M05-017-02`**: Gửi lại request với cùng `AudioAttemptId` và cùng payload âm thanh phải trả về kết quả giống hệt lần đầu (Idempotent 200).

### Test Cases
1. **`TC-M05-017-01` (Missing Dialect Code)**: Gửi request với `TargetAccent = ""` hoặc `"vi-VN"`. Kết quả mong đợi: HTTP 400 kèm lỗi `Unsupported accent code`.
2. **`TC-M05-017-02` (Idempotent Resubmission)**: Gửi 2 request giống nhau trong khoảng cách 500ms với cùng `AudioAttemptId`. Kết quả mong đợi: Cả 2 request nhận cùng kết quả điểm số, chỉ có 1 bản ghi lịch sử được tạo.
3. **`TC-M05-017-03` (PII Stripping Verification)**: Kiểm tra network payload gửi tới STT provider. Kết quả mong đợi: Không chứa `UserId`, `Email` hoặc `DisplayName`.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo tương thích với `M12-PRONUNCIATION-STT-CONTRACT-1.0` (`M12-T018` / `D-380`).

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Mermaid Sequence, DTO, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-411` | Ghi nhận cấu trúc yêu cầu đánh giá với Idempotency Key và Dialect Binding |

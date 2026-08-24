# Thiết kế phản hồi theo âm ưu tiên

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-PRIORITY-PHONEME-FEEDBACK-1.0` |
| Task | `M05-T023` |
| Đầu vào | `C0-T002`, `M05-T018`, `M05-T021` |
| Phạm vi | Thuật toán trích xuất tối đa 2 âm vị yếu nhất trong từ (Priority Phoneme Feedback) để tập trung hướng dẫn người học chỉnh khẩu hình, tránh quá tải thông tin |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Cognitive Load Bounding (Tối đa 2 âm ưu tiên)**: Mỗi lần phản hồi chỉ chọn ra tối đa $\le 2$ âm vị có điểm số thấp nhất ($< 70$) để hướng dẫn sửa lỗi; không liệt kê hàng loạt lỗi gây áp lực tâm lý cho người học.
2. **Positional Phoneme Mapping**: Mỗi âm ưu tiên phải liên kết chính xác với vị trí ký tự trong từ tiếng Anh gốc (`CharacterSpan: [StartIndex, EndIndex]`) và ký hiệu IPA tương ứng để hiển thị gạch chân / nổi bật trên giao diện.
3. **Mouth Shape / Audio Hint Integration**: Cung cấp mẹo khẩu hình ngắn gọn (ví dụ: đối với âm `/θ/`: "Đặt đầu lưỡi giữa hai hàm răng và đẩy nhẹ luồng hơi ra").

---

## 2. Mô Hình Trích Xuất Âm Ưu Tiên

```mermaid
flowchart TD
    PhonemeArray[Mảng kết quả âm vị PhonemeScores] --> FilterWeak[Lọc các âm có điểm < 70]
    FilterWeak --> SortWeak[Sắp xếp tăng dần theo điểm số]
    SortWeak --> TakeTop2[Lấy tối đa 2 âm yếu nhất: PriorityPhonemes]
    TakeTop2 --> EnrichMouthShape[Bổ sung hướng dẫn khẩu hình MouthShapeTip]
    EnrichMouthShape --> MapCharSpan[Ánh xạ vị trí ký tự trong từ gốc CharacterSpan]
    MapCharSpan --> OutputDto[Trả về PriorityPhonemeFeedbackDto]
```

### DTO Âm Ưu Tiên

```csharp
public class PriorityPhonemeFeedbackDto
{
    public string CanonicalWord { get; set; } = string.Empty;
    public List<TargetPhonemeTipDto> PriorityWeakPhonemes { get; set; } = new();
}

public class TargetPhonemeTipDto
{
    public string PhonemeIpa { get; set; } = string.Empty;
    public int Score { get; set; }
    public int CharStartIndex { get; set; }
    public int CharLength { get; set; }
    public string ArticulationTipVi { get; set; } = string.Empty; // Mẹo phát âm khẩu hình
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M05-023-01`**: Danh sách `PriorityWeakPhonemes` không bao giờ chứa nhiều hơn 2 phần tử.
- **`GATE-M05-023-02`**: Nếu toàn bộ âm vị đều đạt $\ge 70$, danh sách `PriorityWeakPhonemes` phải rỗng (`Count == 0`).

### Test Cases
1. **`TC-M05-023-01` (Two Weakest Extraction)**: Từ `"strength"` có 4 âm vị bị yếu: `/s/`: 60, `/t/`: 65, `/r/`: 40, `/ŋθ/`: 35. Kết quả mong đợi: Trả về đúng 2 âm yếu nhất là `/ŋθ/` (35) và `/r/` (40).
2. **`TC-M05-023-02` (Perfect Pronunciation Zero Weakness)**: Mọi âm vị đều đạt $\ge 85$. Kết quả mong đợi: `PriorityWeakPhonemes` rỗng, không hiển thị mẹo sửa lỗi.
3. **`TC-M05-023-03` (Character Span Highlighting)**: Từ `"think"` với âm `/θ/` bị lỗi. Kết quả mong đợi: `CharStartIndex = 0`, `CharLength = 2` (nổi bật chữ "th").

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo tập trung sư phạm vào các âm khó điển hình của người học Việt Nam.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Flowchart trích xuất, DTO, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-417` | Ghi nhận thuật toán trích xuất tối đa 2 âm vị yếu nhất kèm mẹo khẩu hình |

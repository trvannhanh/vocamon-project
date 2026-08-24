# Thiết kế phản hồi tổng thể thân thiện

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-PRACTICE-FRIENDLY-FEEDBACK-1.0` |
| Task | `M05-T022` |
| Đầu vào | `C0-T002`, `M05-T021` |
| Phạm vi | Thiết kế ngôn ngữ và trải nghiệm phản hồi kết quả phát âm mang tính khuyến khích, tích cực, không phán xét và cung cấp hành động tiếp theo rõ ràng cho người học |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Non-Judgmental Encouragement Invariant**: Thông điệp phản hồi tuyệt đối không sử dụng ngôn từ mang tính tiêu cực, chỉ trích (ví dụ: cấm dùng từ "Dở tệ", "Sai hoàn toàn"); mọi phản hồi mức thấp phải sử dụng ngôn ngữ hướng dẫn cải thiện tích cực (ví dụ: "Bạn đã rất cố gắng! Hãy lắng nghe lại âm đuôi và thử lại nhé").
2. **Actionable Next Steps**: Mỗi màn hình kết quả bắt buộc cung cấp ít nhất 2 nút hành động trực quan:
   - "Nghe lại mẫu" (`ListenModel`).
   - "Thử lại ngay" (`RetryNow`).
   - "Tiếp tục" (`ContinueNextWord` - kích hoạt khi đạt chuẩn hoặc sau 3 lần thử).
3. **Visual Feedback Coding**: Sử dụng quy chuẩn màu sắc hài hòa:
   - Xanh lục (#10B981) cho âm phát chuẩn ($\ge 80$).
   - Vàng cam (#F59E0B) cho âm cần cải thiện ($50 - 79$).
   - Đỏ nhạt (#EF4444) cho âm bị nuốt hoặc đọc sai ($< 50$).

---

## 2. Ma Trận Thông Điệp Phản Hồi

```mermaid
graph TD
    Score[Kết quả đánh giá] --> CheckScore{Cấp độ thành thạo}
    CheckScore -->|MASTERED >= 85| Msg1["🌟 Xuất sắc! Phát âm của bạn rất chuẩn xác."]
    CheckScore -->|GOOD 70-84| Msg2["👍 Rất tốt! Bạn đã phát âm rõ ràng, luyện thêm một chút để hoàn hảo."]
    CheckScore -->|NEEDS_PRACTICE 50-69| Msg3["💪 Khá lắm! Hãy chú ý các âm được tô màu vàng nhé."]
    CheckScore -->|SUBSTANDARD < 50| Msg4["🎧 Đừng nản lòng! Hãy nghe lại mẫu ở tốc độ chậm 0.75x rồi thử lại nhé."]
```

### DTO Phản Hồi Giao Diện

```csharp
public class FriendlyFeedbackPresentationDto
{
    public string Headline { get; set; } = string.Empty;
    public string EncouragementMessage { get; set; } = string.Empty;
    public string AccentHighlightColor { get; set; } = "#10B981";
    public List<ActionPromptDto> SuggestedActions { get; set; } = new();
}

public class ActionPromptDto
{
    public string ActionType { get; set; } = "RETRY"; // LISTEN_MODEL, RETRY, NEXT_WORD, SLOW_PLAYBACK
    public string ButtonLabel { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M05-022-01`**: Mọi phản hồi trả về client phải có trường `EncouragementMessage` không rỗng và không chứa từ ngữ mang tính xúc phạm hoặc hạ thấp người học.
- **`GATE-M05-022-02`**: Điểm số $< 50$ luôn phải kèm theo gợi ý hành động `ActionType = "SLOW_PLAYBACK"`.

### Test Cases
1. **`TC-M05-022-01` (Mastered Feedback UX)**: Phát âm đạt 95 điểm. Kết quả mong đợi: Hiển thị headline "Xuất sắc!", nút primary là "Tiếp tục".
2. **`TC-M05-022-02` (Substandard Feedback UX)**: Phát âm đạt 35 điểm. Kết quả mong đợi: Hiển thị thông điệp khích lệ, gợi ý nút "Nghe mẫu 0.75x" và "Thử lại".
3. **`TC-M05-022-03` (Color Coding Array)**: Kiểm tra mã màu trả về cho mảng âm vị. Kết quả mong đợi: Các âm vị được gán mã màu HEX chuẩn xác theo ngưỡng điểm.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo trải nghiệm sư phạm tích cực, tăng động lực luyện tập mỗi ngày.

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Ma trận thông điệp, DTO, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-416` | Ghi nhận thiết kế phản hồi tích cực và ma trận thông điệp sư phạm |

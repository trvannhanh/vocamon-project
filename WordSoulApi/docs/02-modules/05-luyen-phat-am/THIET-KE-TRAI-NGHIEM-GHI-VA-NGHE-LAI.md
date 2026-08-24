# Thiết kế trải nghiệm ghi và nghe lại

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-RECORD-PLAYBACK-UX-1.0` |
| Task | `M05-T011` |
| Đầu vào | `C0-T002`, `M05-T006`, `M05-T010` |
| Phạm vi | Thiết kế trải nghiệm tương tác người dùng khi thu âm phát âm của bản thân và nghe lại trước khi quyết định gửi chấm điểm |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.0 — 2026-08-24 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **User Confirmation Before Submit Invariant**: Người dùng có toàn quyền nghe lại bản thu của mình và chủ động nhấn nút "Gửi chấm điểm" (`SubmitForScoring`); hệ thống tuyệt đối không tự động gửi bản ghi âm lên server ngay khi kết thúc thu âm nếu người dùng chưa xác nhận.
2. **Cancellation Without Attempt Invariant**: Nếu người dùng bấm "Hủy" (`CancelRecording`) hoặc thoát màn hình trong lúc thu âm hoặc nghe lại, không có lần thử học tập nào (`PronunciationAttempt`) được tạo và không có điểm phạt nào được áp dụng.
3. **Local Audio Playback**: Tính năng nghe lại bản thu của người học được phát trực tiếp từ bộ nhớ đệm client (Blob URL / AudioContext), không tạo thêm lưu lượng mạng tải lên/tải xuống server.

---

## 2. Máy Trạng Thái Ghi Âm và Nghe Lại

```mermaid
stateDiagram-v2
    [*] --> IDLE: Mở bài luyện phát âm
    IDLE --> RECORDING: Người dùng nhấn giữ/bấm Thu âm (Start)
    RECORDING --> RECORDED: Người dùng dừng thu âm (Stop)
    RECORDING --> IDLE: Hủy thu âm (Cancel)
    
    RECORDED --> PLAYING_BACK: Nghe lại bản ghi của mình
    PLAYING_BACK --> RECORDED: Kết thúc nghe lại
    
    RECORDED --> RECORDING: Thu âm lại (Re-record)
    RECORDED --> SUBMITTING: Nhấn Gửi chấm điểm (Submit)
    SUBMITTING --> [*]: Chuyển sang máy chấm điểm M05-T017
```

### DTO Trạng Thái Thu Âm Client

```csharp
public class UserRecordingSessionStateDto
{
    public Guid SessionId { get; set; } = Guid.NewGuid();
    public string CanonicalWord { get; set; } = string.Empty;
    public string RecordingState { get; set; } = "IDLE"; // IDLE, RECORDING, RECORDED, PLAYING_BACK, SUBMITTING
    public double RecordedDurationSeconds { get; set; }
    public long AudioBlobSizeBytes { get; set; }
    public string MimeType { get; set; } = "audio/webm;codecs=opus";
    public bool UserConfirmedSubmission { get; set; }
}
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M05-011-01`**: API chấm điểm phát âm (`EvaluatePronunciation`) phải từ chối xử lý nếu request không có `UserConfirmedSubmission = true`.
- **`GATE-M05-011-02`**: Thao tác hủy thu âm (`CancelRecording`) phải giải phóng ngay lập tức `MediaStreamTrack` và bộ nhớ Blob cục bộ.

### Test Cases
1. **`TC-M05-011-01` (Cancel Recording Zero Penalty)**: Người dùng thu âm từ `"elephant"`, sau đó bấm hủy. Kết quả mong đợi: `AttemptCount` không tăng, không có file audio nào được gửi lên server.
2. **`TC-M05-011-02` (Playback Client Blob)**: Người dùng thu âm xong và bấm nghe lại. Kết quả mong đợi: Âm thanh phát từ `blob:http://...`, không phát sinh HTTP request tới backend.
3. **`TC-M05-011-03` (Confirm & Submit Flow)**: Người dùng nghe lại ưng ý và bấm nút gửi. Kết quả mong đợi: Client đóng gói audio payload kèm session token gửi lên backend.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo tuân thủ nguyên tắc quyền riêng tư từ `M05-VOICE-CONSENT-NOTICE-1.0` (`M05-T009` / `D-391`) và `M05-MICROPHONE-PERMISSION-FLOW-1.0` (`M05-T010` / `D-392`).

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, State diagram, DTO, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-405` | Ghi nhận trải nghiệm thu âm và nghe lại với quyền kiểm soát hoàn toàn thuộc người học |

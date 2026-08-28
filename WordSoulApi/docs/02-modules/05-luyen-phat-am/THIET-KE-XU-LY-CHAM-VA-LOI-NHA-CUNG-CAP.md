# Thiết kế xử lý chậm và lỗi nhà cung cấp

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-PROVIDER-LATENCY-FAILURE-HANDLER-1.1` |
| Task | `M05-T019` |
| Đầu vào | `C0-T002`, `M05-T017`, `M05-T018`, `M12` |
| Phạm vi | Chiến lược xử lý timeout, độ trễ cao và lỗi kết nối từ nhà cung cấp dịch vụ nhận dạng giọng nói STT (Speech Provider Failure Handler) |
| Tự kiểm | 2 regression gates, 3 test cases |
| Phiên bản | 1.1 — 2026-08-28 |

---

## 1. Mục tiêu và Invariant cốt lõi

1. **Timeout & Circuit Breaker Limits**:
   - **Timeout gọi Provider**: Giới hạn tối đa $3.0\text{s}$. Nếu sau 3 giây STT Provider không phản hồi, hủy kết nối HTTP và kích hoạt kịch bản suy giảm.
   - **Circuit Breaker**: Nếu tỷ lệ lỗi $> 25\%$ trong 30 giây gần nhất, ngắt mạch (Open Circuit) trong 60 giây và tạm dừng chấm điểm; nghe mẫu/tự luyện vẫn hoạt động.
2. **Never Record Low Score on Technical Failure**: Khi xảy ra lỗi mạng, lỗi timeout, hoặc lỗi 5xx từ nhà cung cấp, hệ thống tuyệt đối không được ghi nhận điểm thấp (0 điểm) cho người học; thay vào đó, hệ thống trả về mã lỗi kỹ thuật `STT_SERVICE_UNAVAILABLE` và bảo toàn chuỗi học tập.
3. **No Hidden Provider Retry**: Lát local không retry provider ngầm. Retry do lỗi truyền request giữ nguyên `AudioAttemptId`; technical failure đã chốt cần một lượt mới do người dùng chủ động, không tự nhân provider usage.

---

## 2. Luồng Xử Lý Suy Giảm Khi Lỗi STT

```mermaid
flowchart TD
    Req[Yêu cầu chấm phát âm] --> CallProvider[Gọi Azure Speech STT - Timeout 3s]
    CallProvider --> CheckResult{Kết quả?}
    
    CheckResult -- Thành công (< 3s) --> ReturnScore[Trả về kết quả điểm số bình thường]
    
    CheckResult -- Timeout (> 3s) hoặc Lỗi 5xx --> FallbackPolicy{Chính sách suy giảm}
    FallbackPolicy --> LogError[Ghi nhận lỗi hệ thống ProviderFailureLog]
    FallbackPolicy --> CheckCircuit{Tỷ lệ lỗi > 25%?}
    CheckCircuit -- Đúng --> OpenCircuit[Mở Circuit Breaker (60s)]
    
    FallbackPolicy --> ReturnGracefulError[Trả về thông báo thân thiện: Dịch vụ đang bận, vui lòng thử lại sau - Không trừ điểm]
```

---

## 3. Regression Gates & Test Cases

### Regression Gates
- **`GATE-M05-019-01`**: Mọi lỗi từ STT provider (500, 503, Timeout) phải trả về HTTP 503 kèm mã `STT_SERVICE_UNAVAILABLE` và không tạo bản ghi điểm số trong bảng `PronunciationHistory`.
- **`GATE-M05-019-02`**: Không cuộc gọi STT nào được phép treo quá 3.0 giây (Strict CancellationToken Timeout).

### Test Cases
1. **`TC-M05-019-01` (STT Provider 503 Simulation)**: Giả lập STT provider trả về HTTP 503 Service Unavailable. Kết quả mong đợi: Hệ thống trả về thông báo "Hệ thống chấm điểm tạm thời gián đoạn", `Score` không bị gán 0.
2. **`TC-M05-019-02` (Strict Timeout Cancel)**: Giả lập STT provider bị treo 5 giây. Kết quả mong đợi: Backend ngắt kết nối tại mốc 3.0s và trả về lỗi timeout.
3. **`TC-M05-019-03` (Streak & Progress Preservation)**: Người dùng đang có chuỗi học tập (Streak = 10), gặp lỗi STT. Kết quả mong đợi: Chuỗi học tập và điểm kinh nghiệm được giữ nguyên.

---

## 4. Đối chiếu Hiện trạng và Findings

- Đảm bảo tuân thủ cơ chế suy giảm từ `M12-SPEECH-QUOTA-DEGRADATION-1.0` (`M12-T020` / `D-382`).

---

## 5. Bảng Tự kiểm tra & Lịch sử

| Tiêu chí | Kết quả | Ghi chú |
|---|---|---|
| Cấu trúc 6 phần | Đạt | Đầy đủ bảng metadata, Flowchart, Invariant, gates, findings |
| Regression gates | Đạt | 2 gates, 3 test cases |
| Quyết định kiến trúc | `D-413`, `D-445` | Timeout 3.0s, pause an toàn và bảo toàn kết quả học khi lỗi hạ tầng |

## 6. Lịch sử

| Ngày | Phiên bản | Thay đổi |
|---|---|---|
| 2026-08-28 | 1.1 | Bỏ diễn đạt local fallback/retry ngầm; suy giảm chỉ cho nghe mẫu/tự luyện và không tạo điểm giả |

# Thiết kế suy giảm và quota speech M12

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M12-SPEECH-QUOTA-DEGRADATION-1.1` |
| Task | M12-T020 |
| Đầu vào | M12-TTS-INTEGRATION-CONTRACT-1.0 (M12-T017), M12-PRONUNCIATION-STT-CONTRACT-1.0 (M12-T018) |
| Phạm vi | Quản lý hạn mức speech, circuit breaker và suy giảm an toàn không tạo điểm giả |
| Tự kiểm | C-G01, C-G02, REL-03 |
| Phiên bản | 1.1 — 2026-08-28 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa việc kiểm soát ngân sách dịch vụ giọng nói và cơ chế bảo đảm khả năng luyện tập không bị gián đoạn.

- **Bảo Vệ Ngân Sách Dịch Vụ Giọng Nói (`Speech Budget Cap Invariant`)**:
  - Hạn mức chi phí TTS/STT được kiểm soát theo tháng (ví dụ: $300/tháng).
  - Khi chi phí đạt 80% ngưỡng ngân sách: Gửi cảnh báo P3 sang M11.
  - Khi chi phí đạt 100%: tự động đóng cổng assessment. Audio mẫu đã duyệt và tự luyện cục bộ vẫn hoạt động.
- **Không dùng client fallback làm nguồn điểm**:
  - Web Speech hoặc heuristic client không được tạo score/classification/progress/reward. Khi provider lỗi/cạn quota, learner chỉ nghe mẫu, ghi/nghe lại cục bộ hoặc thử lại sau.

## 2. Mô hình Kiểm Soát Quota & Suy Giảm Giọng Nói (Speech Quota Circuit Breaker)

```mermaid
graph TD
    SpeechReq[Speech Assessment Request] --> CheckQuota{Monthly Quota Usage < 100%?}
    CheckQuota -->|Quota Exceeded| SafePause[Pause assessment; keep model playback/self-practice]
    CheckQuota -->|Quota OK| Breaker{Azure STT Breaker Closed?}
    Breaker -->|Open / Broken| SafePause
    Breaker -->|Closed| CallCloud[Call Azure Pronunciation Assessment]
    CallCloud --> RecordCost[Increment Redis Speech Cost Meter]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `SQD-G01`: Khi cạn quota, người học vẫn nghe mẫu/tự luyện nhưng không có điểm hoặc side effect giả.
- `SQD-G02`: Chi phí mỗi lượt hợp lệ chỉ được kết luận khi có billing receipt + pricing version; thiếu nguồn là unknown/partial.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `SQD20-01` | Hạn mức đạt 80% trong tháng | Phát cảnh báo `WARN_SPEECH_QUOTA_80_PERCENT` sang M11. |
| `SQD20-02` | Hạn mức đạt 100% | Assessment bị pause trước provider; model playback/tự luyện vẫn dùng được. |
| `SQD20-03` | Client có Web Speech API | Không dùng kết quả client làm score/classification/progress/reward. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M12-SQD-F01` | Triển khai `SpeechUsageMeteringService` bằng Redis Hash counter | Theo dõi chi phí theo ngày/tháng | M12-T020 |

## 5. Tự kiểm M12-T020
- Đã hoàn thành đặc tả `M12-SPEECH-QUOTA-DEGRADATION-1.1`.
- Chốt quota cap, cảnh báo/ngắt và suy giảm không chấm điểm.
- Ghi nhận 2 Regression Gates (`SQD-G01`–`SQD-G02`) và 3 Test Cases (`SQD20-01`–`SQD20-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới thiết kế suy giảm và quota speech M12-T020 | WSA-7K2 |
| 2026-08-28 | 1.1 | Loại Web Speech fallback khỏi nguồn điểm; đồng bộ D-445 và M05-T041 | WSA-7K2 |

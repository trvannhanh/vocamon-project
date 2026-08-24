# Thiết kế suy giảm và quota speech M12

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M12-SPEECH-QUOTA-DEGRADATION-1.0` |
| Task | M12-T020 |
| Đầu vào | M12-TTS-INTEGRATION-CONTRACT-1.0 (M12-T017), M12-PRONUNCIATION-STT-CONTRACT-1.0 (M12-T018) |
| Phạm vi | Quản lý hạn mức chi phí (Speech Quota) hàng tháng cho TTS/STT, thiết kế Circuit Breaker và chuyển hướng thông minh sang Web Speech API của trình duyệt |
| Tự kiểm | C-G01, C-G02, REL-03 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa việc kiểm soát ngân sách dịch vụ giọng nói và cơ chế bảo đảm khả năng luyện tập không bị gián đoạn.

- **Bảo Vệ Ngân Sách Dịch Vụ Giọng Nói (`Speech Budget Cap Invariant`)**:
  - Hạn mức chi phí TTS/STT được kiểm soát theo tháng (ví dụ: $300/tháng).
  - Khi chi phí đạt 80% ngưỡng ngân sách: Gửi cảnh báo P3 sang M11.
  - Khi chi phí đạt 100%: Tự động đóng cổng gọi Cloud STT/TTS và chuyển toàn bộ sang chế độ Client-side fallback.
- **Dự Phòng Bằng Web Speech API (`Client-Side Fallback Tier`)**:
  - Khi Cloud Speech gặp sự cố hoặc cạn quota, Client App kích hoạt Web Speech API (nhận dạng giọng nói trên thiết bị người dùng) để chấm điểm cơ bản, không gián đoạn buổi học.

## 2. Mô hình Kiểm Soát Quota & Suy Giảm Giọng Nói (Speech Quota Circuit Breaker)

```mermaid
graph TD
    SpeechReq[Speech Assessment Request] --> CheckQuota{Monthly Quota Usage < 100%?}
    CheckQuota -->|Quota Exceeded| ClientFallback[Trigger Client Web Speech API Fallback]
    CheckQuota -->|Quota OK| Breaker{Azure STT Breaker Closed?}
    Breaker -->|Open / Broken| ClientFallback
    Breaker -->|Closed| CallCloud[Call Azure Pronunciation Assessment]
    CallCloud --> RecordCost[Increment Redis Speech Cost Meter]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `SQD-G01`: Khi cạn quota dịch vụ Cloud, người học vẫn có thể tiếp tục luyện phát âm qua Web Speech fallback.
- `SQD-G02`: Chi phí gọi API giọng nói được ghi nhận chính xác theo từng request trong Redis Metering.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `SQD20-01` | Hạn mức đạt 80% trong tháng | Phát cảnh báo `WARN_SPEECH_QUOTA_80_PERCENT` sang M11. |
| `SQD20-02` | Hạn mức đạt 100% | Hệ thống tự động trả về cờ `UseClientSideFallback = true`. |
| `SQD20-03` | Client sử dụng Web Speech fallback thành công | Ghi nhận điểm số phát âm với nguồn `ENGINE = WEB_SPEECH_CLIENT`. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M12-SQD-F01` | Triển khai `SpeechUsageMeteringService` bằng Redis Hash counter | Theo dõi chi phí theo ngày/tháng | M12-T020 |

## 5. Tự kiểm M12-T020
- Đã hoàn thành đặc tả `M12-SPEECH-QUOTA-DEGRADATION-1.0`.
- Chốt cơ chế quota cap, cảnh báo 80%, ngắt 100% và fallback Web Speech API.
- Ghi nhận 2 Regression Gates (`SQD-G01`–`SQD-G02`) và 3 Test Cases (`SQD20-01`–`SQD20-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới thiết kế suy giảm và quota speech M12-T020 | WSA-7K2 |

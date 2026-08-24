# Thiết kế nghe mẫu và nghe lại M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-AUDIO-SAMPLE-PLAYBACK-1.0` |
| Task | M05-T007 |
| Đầu vào | M05-AUDIO-MODEL-DATA-1.0 (M05-T006) |
| Phạm vi | Thiết kế trải nghiệm nghe mẫu chuẩn (Native Playback), nghe chậm (Slow Playback 0.75x) và nghe lại không giới hạn trước/sau khi thu âm |
| Tự kiểm | C-G02 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa cơ chế phát âm thanh mẫu hỗ trợ người học nghe rõ chi tiết ngữ âm.

- **Nghe Lại Không Phạt Điểm (`Zero Penalty Playback Invariant`)**:
  - Người học được phép bấm nghe mẫu (tốc độ thường 1.0x hoặc tốc độ chậm 0.75x) không giới hạn số lần.
  - Số lần nghe mẫu KHÔNG làm trừ điểm phát âm cuối cùng hoặc trừ tài sản (Gold/Gems).
- **Bộ Nhớ Đệm Âm Thanh Phía Thiết Bị (`Client-side Audio Escrow Cache`)**:
  - Khi tải thẻ từ luyện phát âm, tệp MP3 mẫu được tải trước (Preload) và lưu cache cục bộ trên ứng dụng để giảm độ trễ phát âm thanh xuống < 50ms khi bấm nút Play.

## 2. Luồng Phát Mẫu Âm Thanh (Playback Flow)

```mermaid
graph TD
    User[User Clicks Play Sample Button] --> CheckCache{Audio Cached Locally?}
    CheckCache -->|Yes| PlayLocal[Play Audio Instantly SLA < 50ms]
    CheckCache -->|No| FetchCDN[Fetch MP3 from CDN & Cache Locally]
    FetchCDN --> PlayLocal
    User --> Mode{Select Playback Speed?}
    Mode -->|Normal 1.0x| PlayNormal[Play at 1.0x Pitch Preserved]
    Mode -->|Slow 0.75x| PlaySlow[Play at 0.75x Pitch Preserved via AudioContext]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `ASP-G01`: Độ trễ phát âm thanh mẫu từ bộ nhớ đệm cục bộ <= 50ms.
- `ASP-G02`: Thay đổi tốc độ phát 0.75x bảo toàn cao độ âm thanh (Pitch Preservation) không bị méo giọng.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `ASP07-01` | Người dùng bấm nghe mẫu 10 lần liên tiếp | Không phát sinh bất kỳ khoản trừ điểm hay trừ tài sản nào. |
| `ASP07-02` | Người dùng bật chế độ nghe chậm 0.75x | Âm thanh phát chậm rõ từng âm vị, cao độ giọng đọc giữ nguyên. |
| `ASP07-03` | Rớt mạng sau khi đã tải xong thẻ từ | Vẫn nghe lại được âm thanh mẫu nhờ bộ nhớ đệm client. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M05-ASP-F01` | Cấu hình ServiceWorker Cache cho domain CDN Audio trên Web Client | Tối ưu hóa offline playback | M05-T007 |

## 5. Tự kiểm M05-T007
- Đã hoàn thành đặc tả `M05-AUDIO-SAMPLE-PLAYBACK-1.0`.
- Chốt nguyên tắc không trừ điểm khi nghe lại, hỗ trợ 0.75x và client audio caching.
- Ghi nhận 2 Regression Gates (`ASP-G01`–`ASP-G02`) và 3 Test Cases (`ASP07-01`–`ASP07-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới thiết kế nghe mẫu và nghe lại M05-T007 | WSA-7K2 |

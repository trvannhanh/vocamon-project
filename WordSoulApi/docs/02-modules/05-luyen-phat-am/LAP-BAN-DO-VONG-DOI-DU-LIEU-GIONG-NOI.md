# Lập bản đồ vòng đời dữ liệu giọng nói M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-VOICE-DATA-LIFECYCLE-MAP-1.0` |
| Task | M05-T038 |
| Đầu vào | M05-VOICE-CONSENT-NOTICE-1.0 (M05-T009), M12-AUDIO-BUFFER-SECURITY-1.0 (M12-T019) |
| Phạm vi | Lập bản đồ chi tiết vòng đời dữ liệu âm thanh giọng nói (Thu nhận -> Mã hóa -> Chấm điểm -> Xóa tự động), đảm bảo tuân thủ GDPR và nguyên tắc giảm thiểu dữ liệu (Data Minimization) |
| Tự kiểm | C-G01, REL-01, REL-07 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa toàn bộ vòng đời của tệp dữ liệu giọng nói người dùng trong hệ thống.

- **Vòng Đời 4 Giai Đoạn Tuyệt Đối (`4-Stage Ephemeral Lifecycle Invariant`)**:
  1. `CAPTURE`: Thu âm trên thiết bị người dùng (Memory Buffer).
  2. `INGEST_ENCRYPT`: Tải lên Staging Bucket được mã hóa AES-256 kèm `VoiceAttemptId`.
  3. `ASSESS`: Chuyển tiếp tới STT Engine để trích xuất điểm số ngữ âm.
  4. `PURGE`: Xóa vĩnh viễn tệp âm thanh trong vòng tối đa 24 giờ kể từ thời điểm tạo.
- **Lưu Trữ Điểm Trừu Tượng Hóa (`Phoneme Metric Retention Only`)**:
  - Hệ thống chỉ lưu trữ các chỉ số điểm số trừu tượng (`AccuracyScore`, mảng âm vị lỗi `/θ/`); tuyệt đối KHÔNG lưu trữ file âm thanh giọng nói trong cơ sở dữ liệu học tập lâu dài.

## 2. Bản Đồ Vòng Đời Dữ Liệu Giọng Nói (Voice Data Lifecycle Map)

```mermaid
graph TD
    Client[Client Device Microphone] -->|Stream| LocalMem[Local Memory Buffer]
    LocalMem -->|POST Upload| S3Stage[S3 Staging Bucket: Encrypted AES-256, TTL 24h]
    S3Stage -->|Forward| STTEngine[M12 Speech Assessment STT]
    STTEngine -->|Extract Scores| Metrics[Store Phoneme Scores in UserPronunciationLogs]
    Metrics --> PurgeWorker[S3 Auto-Purge Lifecycle Rule / Worker Delete SLA <= 24h]
    PurgeWorker --> Deleted[Hard Deleted - Zero Raw Audio Kept]
```

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `VDL-G01`: 100% tệp âm thanh giọng nói người dùng được xóa sạch sau 24 giờ.
- `VDL-G02`: Bảng CSDL `UserPronunciationLogs` chỉ chứa các trường điểm số và âm vị, không lưu trữ trường binary audio blob.

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `VDL38-01` | Người dùng hoàn thành lượt thu âm phát âm | Bản ghi âm gửi lên S3 Staging, chấm điểm xong và được gắn cờ xóa sau 24h. |
| `VDL38-02` | Quét kiểm toán cơ sở dữ liệu sau 30 ngày | Chỉ thấy điểm số `AccuracyScore = 88`, không còn bất kỳ file audio thô nào. |
| `VDL38-03` | Người dùng yêu cầu xuất dữ liệu GDPR (M01-T034) | Gói xuất chỉ chứa lịch sử điểm số phát âm, xác nhận dữ liệu giọng nói đã được xóa theo chính sách. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M05-VDL-F01` | Rà soát cấu hình bucket lifecycle trên MinIO local và AWS S3 | Đảm bảo đồng bộ chính sách 24h | M05-T038 |

## 5. Tự kiểm M05-T038
- Đã hoàn thành đặc tả `M05-VOICE-DATA-LIFECYCLE-MAP-1.0`.
- Chốt bản đồ 4 giai đoạn, nguyên tắc Data Minimization và auto-purge trong 24h.
- Ghi nhận 2 Regression Gates (`VDL-G01`–`VDL-G02`) và 3 Test Cases (`VDL38-01`–`VDL38-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới lập bản đồ vòng đời dữ liệu giọng nói M05-T038 | WSA-7K2 |

# Lập bản đồ vòng đời dữ liệu giọng nói M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-VOICE-DATA-LIFECYCLE-MAP-1.1` |
| Task | M05-T038 |
| Đầu vào | M01-CROSS-MODULE-PII-MAP-1.1 (M01-T033), M05-VOICE-CONSENT-NOTICE-1.1 (M05-T009), M12-AUDIO-BUFFER-SECURITY-1.1 (M12-T019), M12-OUTBOUND-DATA-MAP-1.0 (M12-T042-A) |
| Phạm vi | Capture trên learner web, xử lý trong memory tại API/provider adapter, egress có điều kiện và dữ liệu chuẩn hóa lưu trong SQL |
| Phân loại | `INTERNAL`; không chứa audio, PII thật hoặc provider payload |
| Phiên bản | 1.1 — 2026-08-28 |

## 1. Invariant và ranh giới

- Raw learner audio là dữ liệu cá nhân nhạy cảm. Nó chỉ được dùng để chấm phát âm cho attempt đã có consent hiện hành; không dùng nhận dạng người dùng, huấn luyện mô hình, phân tích mục đích khác hoặc hỗ trợ thủ công.
- Baseline an toàn là **zero raw-audio persistence**: không tạo S3/MinIO/blob object, file tạm, cột audio, raw provider response hoặc presigned URL cho learner attempt.
- Audio chỉ tồn tại trong browser memory và process memory đủ lâu để validate/gửi một request. Buffer phải được thả khi request hoàn tất, timeout, bị hủy hoặc consent bị rút lại; không có SLA 24 giờ vì không có durable object cần chờ purge.
- Chỉ metadata attempt, fingerprint một chiều phục vụ idempotency và kết quả chuẩn hóa được lưu SQL. Chúng vẫn là dữ liệu liên kết người dùng và thuộc luồng export/erasure M01/M05.
- Provider thật vẫn bị khóa bởi C0-T002/D-010. Fake provider Development/Test không gửi dữ liệu ra mạng.

## 2. Bản đồ dữ liệu

| Loại dữ liệu | Mục đích | Nơi xử lý/lưu | Người hoặc thành phần được xem | Thời hạn | Xóa/kết thúc vòng đời |
|---|---|---|---|---|---|
| Quyết định consent | Chứng minh grant/withdraw theo policy | SQL append-only `VoiceConsentRecord` | Người dùng; API consent gate; hỗ trợ có quyền/case phù hợp | Theo policy consent/account | Không sửa history; account erasure xử lý theo M01, giữ tối thiểu bằng chứng pháp lý nếu có căn cứ |
| Blob ghi âm trên client | Preview và retry cùng `AudioAttemptId` | Browser memory/object URL; không IndexedDB/localStorage | Người dùng và tab hiện tại | Đến success, hủy, withdraw hoặc unmount | Dừng MediaRecorder/track, revoke object URL và bỏ reference |
| Multipart request/raw bytes | Validate và gọi provider | ASP.NET request/process memory; form threshold 3 MB, audio tối đa 2 MB | Pronunciation controller/service/provider adapter | Application giữ reference trong request/provider deadline tối đa 60 giây; physical reclaim do runtime quản lý | Dispose stream, bỏ reference; không log, cache, queue hoặc persist |
| Provider egress | Chấm pronunciation | TLS tới provider đã được phê duyệt; payload chỉ audio, reference text và accent | Provider adapter và provider theo DPA/terms | Không gửi ở fake mode; live phải dùng retention ngắn nhất/zero-retention đã xác minh | Provider phải xóa theo hợp đồng; không training/human review; không xác minh được thì fail-closed |
| Fingerprint attempt | Idempotency/conflict detection | SQL `PronunciationAttempt.Fingerprint` | API/repository; không trả client | Cùng vòng đời attempt | Xóa/ẩn danh theo M05-T039/account erasure; không dùng nhận dạng giọng nói |
| Reference/accent/policy/provider metadata | Tái hiện cohort và giải thích kết quả | SQL `PronunciationAttempt` | Owner API; support access có case và audit | Cùng vòng đời lịch sử phát âm | Xóa/ẩn danh theo M05-T039/account erasure |
| Điểm, classification, quality flags, phoneme feedback | Phản hồi và thống kê học tập | SQL dạng chuẩn hóa | Owner; consumer M04/M07/M06 chỉ qua event allowlist; support theo quyền | Theo policy lịch sử phát âm | Xóa/ẩn danh theo M05-T039; không giữ raw response để tái dựng |
| Technical failure metadata | Retry, vận hành và đối soát | SQL failure code + operational log allowlist | Owner nhận mã sạch; vận hành nhận correlation/status | SQL theo attempt; log theo retention vận hành | Xóa/ẩn danh theo policy; exception/body/provider payload không được ghi log |

Audio mẫu từ vựng là học liệu công khai có provenance và không phải learner voice data; nó theo `M05-AUDIO-MODEL-DATA-1.1`/M12 asset lifecycle riêng.

## 3. Luồng 4 giai đoạn

```mermaid
flowchart LR
    C[CAPTURE<br/>browser memory] --> V[VALIDATE<br/>consent, scope, MIME/magic, size, duration]
    V --> A[ASSESS<br/>fake local hoặc provider đã mở gate]
    A --> N[NORMALIZE<br/>SQL metadata + scores only]
    C -. withdraw/unmount .-> P[PURGE MEMORY]
    V -. reject/cancel .-> P
    A -. success/failure/timeout .-> P
```

Validation trước provider gồm MIME khớp magic bytes, tối đa 2 MB, từ đơn 0,5–6 giây và cụm/câu 1–15 giây. Payload bị từ chối không được ghi thành attempt có điểm và không đi provider.

## 4. Nghĩa vụ provider và release gate

Trước khi bật live adapter phải có bằng chứng cho từng mục:

1. DPA/terms xác nhận không dùng learner audio để training, quảng cáo, profiling hoặc human review ngoài xử lý sự cố đã kiểm soát.
2. Region, subprocessor, transit encryption, retention/deletion và incident notification được ghi nhận trong registry M12.
3. API mode/config thực tế khớp cam kết zero/shortest retention; không suy từ marketing page.
4. Request không chứa `UserId`, email, IP, device ID, consent record, fingerprint hoặc internal correlation có thể nhận diện trực tiếp.
5. Log/telemetry chỉ chứa provider name/version, status, latency, byte count và mã lỗi allowlist.
6. Staging/live trace của C0-T002 chứng minh route/credential/feature flag đúng. Thiếu một mục thì capability giữ disabled.

## 5. Export, withdraw và erasure

- Export trả consent history, attempt metadata và normalized results; không hứa trả raw audio vì hệ thống không lưu.
- Withdraw chặn capture/upload mới ngay, dừng micro và bỏ client blob. Request đang chạy phải nhận cancellation khi khả thi; dù provider không thể hủy tức thời, không được lưu hoặc phát hành late result sau withdraw policy gate.
- Account erasure/xóa lịch sử xử lý SQL attempt, fingerprint, outcome và consumer projection theo M05-T039; không có bucket scan cho baseline v1.1.
- Nếu tương lai cần lưu raw audio cho tính năng mới, phải có contract/version, mục đích/consent riêng, encryption/access/retention/deletion test và quyết định release mới. Không được âm thầm tái sử dụng `AUDIO_PRONUNCIATION_ATTEMPT` legacy.

## 6. Regression gates và test cases

- `VDL-G01`: EF current model và API DTO không có raw audio, raw provider response, audio path/URL hoặc presigned URL trên learner attempt.
- `VDL-G02`: fake mode không có network egress; live adapter không thể bật nếu release flag/credential/gate chưa đạt.
- `VDL-G03`: assessment logs không chứa request body/audio/reference snapshot/provider payload; chỉ metadata allowlist.
- `VDL-G04`: withdraw/unmount dừng media tracks, revoke object URL và chặn upload mới.

| Case | Kết quả bắt buộc |
|---|---|
| Success với fake provider | Buffer chỉ ở memory; SQL có metadata/kết quả chuẩn hóa, không raw audio |
| MIME giả/quá 2 MB/thời lượng sai | Reject trước provider, không lưu raw payload |
| Provider timeout/malformed | Technical failure không score; buffer được giải phóng và không lưu raw response |
| Retry cùng attempt | Dùng cùng ID/fingerprint; không tạo audio object hoặc attempt thứ hai |
| Export dữ liệu | Có consent/attempt/result chuẩn hóa và thông báo raw audio không được lưu |
| Withdraw khi đang ghi | Micro dừng, object URL bị revoke, upload mới bị khóa |

## 7. Đối chiếu hiện trạng

| Thành phần | Kết quả tĩnh | Trạng thái |
|---|---|---|
| Controller + `PronunciationPracticeService` | Form threshold 3 MB ngăn accepted upload spill ra temp disk; service đọc stream vào `byte[]`, validate rồi gọi provider | Phù hợp baseline memory-only; byte array được runtime reclaim sau khi bỏ reference |
| `PronunciationAttempt` + EF current model | Chỉ metadata/fingerprint/kết quả chuẩn hóa; migration an toàn đã drop `AzureRawResponse` | Phù hợp; migration lịch sử vẫn được giữ nguyên |
| Fake provider | Deterministic, không network | Phù hợp Development/Test |
| Azure adapter | Stream memory trực tiếp; activation bị feature flag/release gate khóa | Chưa được phép live theo C0-T002 |
| Browser recorder | Blob/object URL dùng trong phiên và được cleanup | Cần giữ regression test khi thay recorder |
| Provider retention/terms | Chưa có staging/live evidence | Release blocker, không phải blocker local implementation |

## 8. Lịch sử

| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Bản nháp dùng S3 staging và TTL 24 giờ | WSA-7K2 |
| 2026-08-28 | 1.1 | Thay bằng zero raw-audio persistence, map đủ consent/client/API/provider/SQL/log và nghĩa vụ provider | WSA-7K2 |

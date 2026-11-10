# Nghe mẫu và nghe lại M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-AUDIO-SAMPLE-PLAYBACK-1.1` |
| Task | M05-T007 |
| Đầu vào | `M05-AUDIO-MODEL-DATA-1.1` (M05-T006) |
| Phạm vi | Learner web phát audio mẫu ở 1.0x/0.75x, cache theo phiên và ghi telemetry tách khỏi attempt |
| Tự kiểm | ASP-G01, ASP-G02 |
| Phiên bản | 1.1 — 2026-08-27 |

## 1. Invariant

- Người học được nghe mẫu trước hoặc sau khi thu, kể cả khi chưa đồng ý xử lý giọng nói hoặc đã hết quota chấm điểm.
- Nghe mẫu không tạo `PronunciationAttempt`, không gọi assessment provider, không đổi SRS/tiến độ và không cấp hay trừ tài sản.
- Chỉ hai tốc độ được hỗ trợ: 1.0x và 0.75x. Cả `preservesPitch` và fallback WebKit được bật khi phát chậm.
- Audio URL và định dạng lấy nguyên từ `AudioModelSampleDto`; không ép WAV/OGG thành MP3.
- Chỉ ghi telemetry sau khi `audio.play()` bắt đầu thành công. Lỗi telemetry không chặn việc nghe.

## 2. Playback/cache flow

1. Khi thẻ từ hiện ra, client fetch audio và tạo object URL trong memory; đồng thời preload từ kế tiếp nếu đã có trong trang.
2. Nhiều lời gọi preload/play cùng URL dùng chung một promise và chỉ fetch một lần.
3. Cache hit phát từ object URL, đo `startLatencyMs` từ lúc bấm đến khi `play()` resolve.
4. Khi chuyển từ, audio đang phát được dừng. Khi rời màn hình, toàn bộ object URL được revoke.
5. Fetch/decode rỗng hoặc lỗi mạng trả `MODEL_AUDIO_LOAD_FAILED`, xóa entry lỗi và cho phép bấm lại để fetch mới.

Cache hiện tại có phạm vi phiên màn hình. Nó bảo đảm nghe lại khi mạng rớt sau khi preload xong trong cùng phiên, nhưng không tuyên bố offline bền vững qua reload/tab mới.

## 3. Telemetry tách khỏi attempt

`POST /api/pronunciation-attempts/model-playbacks` nhận:

- `playbackEventId`: GUID do client tạo cho lần phát thành công;
- `vocabularyId`: từ đang hiển thị;
- `playbackRate`: 1.0 hoặc 0.75;
- `cacheHit` và `startLatencyMs` (0–60.000 ms).

API xác minh từ vẫn đủ điều kiện và nằm trong phạm vi đã học hoặc starter catalog, sau đó ghi `ActivityLog` action `PronunciationModelPlayback`. Endpoint không yêu cầu voice consent vì không thu giọng người học; không đặt chỗ quota, không tạo attempt và không gọi provider. Dữ liệu không chứa audio, điểm số hoặc raw provider payload.

## 4. Trạng thái learner web

| Trạng thái | Hành vi |
|---|---|
| `loading` | Disable hai nút trong lúc preload. |
| `ready` | Cho phép phát 1.0x hoặc 0.75x không giới hạn. |
| `playing` | Hiển thị đúng chế độ đang phát và dừng audio cũ trước lần phát mới. |
| `error` | Hiển thị hướng kiểm tra kết nối; lần bấm sau retry một fetch mới. |

## 5. Regression gates và test cases

- `ASP-G01`: cache hit không fetch lại; latency bắt đầu được đo và fixture kiểm thử đạt dưới 50 ms.
- `ASP-G02`: 0.75x bật pitch preservation chuẩn và WebKit fallback.

| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `ASP07-01` | Nghe mẫu lặp lại | Một fetch cho URL đã preload; không tạo attempt/provider/quota hoặc side effect thưởng-phạt. |
| `ASP07-02` | Phát chậm 0.75x | Đúng playback rate và pitch preservation được bật. |
| `ASP07-03` | Fetch đầu lỗi rồi mạng phục hồi | Entry lỗi bị evict; lần bấm sau tải lại và phát được. |
| `ASP07-04` | Rời màn hình/chuyển audio | Dừng audio đang phát và revoke object URL khi dispose. |
| `ASP07-05` | Telemetry lỗi | Audio vẫn phát; UI không biến lỗi đo lường thành lỗi chấm điểm. |

## 6. Giới hạn nghiệm thu

- Unit test dùng clock/fetch/audio giả để kiểm tra cache hit và ngưỡng 50 ms một cách xác định.
- Telemetry `cacheHit/startLatencyMs` cho phép quan sát latency thật theo browser sau này; test local không được diễn giải thành staging/live SLA evidence.
- Cache bền vững qua reload/service worker nằm ngoài M05-T007 và chỉ được thêm khi có chính sách dung lượng, invalidation theo SHA-1 và privacy rõ ràng.

## 7. Lịch sử

| Ngày | Phiên bản | Thay đổi |
|---|---|---|
| 2026-08-24 | 1.0 | Chốt thiết kế ban đầu. |
| 2026-08-27 | 1.1 | Triển khai cache theo phiên, playback 1.0x/0.75x, retry/error, cleanup và telemetry tách khỏi attempt. |

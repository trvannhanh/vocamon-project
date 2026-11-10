# Bộ nghiệm thu xuyên chức năng M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-CROSS-FUNCTIONAL-ACCEPTANCE-1.0` |
| Task | `M05-T042` |
| Phụ thuộc | `C0-T003`; `M05-T016`, `M05-T025`, `M05-T027`, `M05-T035`–`M05-T041` |
| Phạm vi | API và learner web chạy local bằng fake provider; hợp đồng bàn giao M04/M06/M07 |
| Ngoài phạm vi đạt local | Provider thật, staging/live, exporter/alert distributed và thiết bị vật lý chưa có execution trace |
| Phiên bản | 1.0 — 2026-08-28 |

## 1. Nguyên tắc nghiệm thu

1. Một năng lực chỉ được gọi là đạt local khi có bằng chứng chạy lại được cho đường thành công và các rủi ro áp dụng: lỗi, retry/lặp, quyền, dữ liệu và truy vết.
2. Fake provider và fixture synthetic chứng minh tính xác định của code, không chứng minh chất lượng Azure, độ công bằng trên người thật hoặc khả năng tương thích thiết bị vật lý.
3. Không đưa raw voice, provider payload, secret, user ID, attempt ID thật hoặc thông tin thiết bị vào Git/evidence. Audio người học chỉ tồn tại trong browser/process memory và phải được purge sau xử lý.
4. Technical failure, input không đạt và kết quả confidence thấp không được biến thành điểm 0, `Wrong`, tiến độ, streak, quest hoặc reward.
5. `C0-T002` tiếp tục là release/runtime gate. Bằng chứng local trong tài liệu này không được dùng để tự đóng staging/live gate.

## 2. Cấp bằng chứng

| Cấp | Ý nghĩa | Được dùng để kết luận |
|---|---|---|
| `L1` | Unit test deterministic, không mạng/credential | Policy, mapping, invariant, lỗi và replay trong process |
| `L2` | Integration test với database local | Unique constraint, transaction, projection, history, audit và idempotency bền vững |
| `L3` | Learner test/build với browser API giả lập | Transport, MIME, audio guard, recorder policy và playback state |
| `L4` | Browser + thiết bị vật lý + staging/provider thật có trace | Khả năng tương thích, latency/cost, provider quality và fairness release |

Milestone local chỉ yêu cầu `L1`–`L3`. Release bắt buộc có `L4` theo `C0-T002` và các gate liên quan.

## 3. Ma trận chức năng và rủi ro

| Miền | Thành công | Lỗi | Lặp/đồng thời | Quyền | Dữ liệu | Truy vết |
|---|---|---|---|---|---|---|
| Danh sách luyện | Starter/adaptive, priority và cursor snapshot | Từ thiếu content/rights bị loại; cursor hỏng bị từ chối | Trang không lặp và snapshot không trôi | Owner lấy danh sách của chính mình | Không tạo synthetic progress | Policy/catalog/cursor version trong response; `PronunciationPracticeServiceTests` |
| Audio mẫu và phương ngữ | en-US/en-GB dùng đúng IPA/audio/reference | Variant thiếu fail closed trước provider | Replay dùng cache; đổi accent reset attempt | Learning-scope được kiểm tra server-side | Provenance/checksum, không lưu binary | `PronunciationStarterCatalogTests`, `modelAudioPlayback.test.ts` |
| Consent và micro | Consent append-only trước micro/assessment | Denied, blocked, missing device và recording failure tách riêng | Grant/withdraw lặp an toàn; auto-stop đúng 6 giây | Identity lấy từ phiên đăng nhập | Consent không IP/device; withdraw dừng luồng ghi | `Consent_decisions_are_appended`, `audioRecorderPolicy.test.ts` |
| Audio ingestion | MIME/container hỗ trợ, duration và kích thước hợp lệ | Spoofed magic byte, im lặng, clipping, noise, decode và >2 MB bị chặn | Fixture cho kết quả deterministic | Chỉ gửi sau consent | Blob/process-memory only; không spill disk | `PronunciationPracticeServiceTests`, `pronunciation.test.ts`, EF schema invariant |
| Assessment và feedback | Fake provider trả điểm chuẩn hóa, phoneme và phản hồi | Timeout/provider error/low confidence là technical/policy-rejected không score | Cùng attempt+fingerprint trả kết quả cũ; concurrent gọi provider một lần; payload khác trả 409 | Consent và vocabulary ownership được kiểm lại | Reference do server resolve; không raw payload/audio | Lifecycle/provider/policy version/failure code trong attempt và response |
| Quota và hủy | Reservation hợp lệ rồi hoàn tất | Hết quota chặn trước provider; stale/technical không tiêu quota | Unique reservation và retry-after ổn định | Quota theo owner và vocabulary | Không dùng failure trong learning stats | `PronunciationAttemptRepositoryTests`, withdrawal cancellation regression |
| Lịch sử, thống kê, trend | Owner xem scored/failure tách biệt và cohort tương thích | No-data/limited sample rõ; boundary không so sánh | Pagination/snapshot/order xác định | Self owner-only; support cần permission + grant scoped | Redacted normalized data; audit hash-chain không raw voice | History/access/stats repository và controller tests |
| Bàn giao M04/M06/M07 | Contract result event consumer-neutral | Invalid/technical bị consumer từ chối, không mutation | Inbox/digest chặn replay/conflict | Consumer không tin amount/progress từ client | Payload cấm audio/fingerprint/provider raw data | Message/profile/reward/quest contracts; runtime outbox còn tắt |
| Privacy và erasure | Withdraw commit trước, active assessment bị hủy/quiesce | Không lưu provider result đến muộn sau withdrawal | Request xóa dự kiến idempotent | Chỉ owner/account-erasure workflow | Hard-delete M05 user-linked; aggregate giữ lại phải vô danh | Voice lifecycle/erasure contracts; M01 worker còn release gap |
| Metrics, fairness, degradation | Metric low-cardinality và fixture balanced đạt gate | Metric lỗi không chặn assessment; bias vượt ngưỡng giữ release | Retry tách provider usage khỏi attempt denominator | Dashboard/incident theo M11 permission ở runtime | Metric không PII/raw voice; cost thiếu receipt là unknown | `PronunciationOperationalMetricsTests`, `PronunciationFairnessEvaluatorTests`, pause/playback regression |

## 4. Manifest mẫu và thiết bị

### 4.1 Fixture được phép trong Git

| Nhóm | Mẫu | Mục đích | Dữ liệu cá nhân |
|---|---|---|---|
| Bytes synthetic | Header WAV/WebM/Ogg tối thiểu và signature giả | MIME/magic byte, kích thước, duration boundary | Không |
| PCM synthetic | Silence, normal amplitude, clipping và noise deterministic | RMS/clipping/SNR guard | Không |
| Provider fixture | Success, timeout, malformed, low confidence, blocking quality flag | Lifecycle, normalization và safe failure | Không; không gọi mạng |
| Fairness fixture | Cặp score/pitch/device label synthetic cùng reference outcome | Kiểm tra công thức sample/delta gate | Không; không đại diện cohort người thật |
| Audio mẫu từ vựng | URL + provenance + license + checksum trong starter manifest | Playback và rights fail-closed | Không lưu binary trong Git |

Không tạo hoặc commit thư mục recording người dùng. Nếu cần mẫu giọng thật cho `L4`, dữ liệu phải có consent/license, mã dataset, retention và quyền truy cập riêng ngoài Git.

### 4.2 Ma trận thiết bị phát hành `L4`

| Nền tảng | Thiết bị vào | Container dự kiến | Ca bắt buộc |
|---|---|---|---|
| Chrome/Edge Windows | Mic laptop, USB headset, Bluetooth headset | WebM/Opus | grant/deny/block, record/stop/auto-stop, replay, retry cùng ID, withdraw |
| Firefox Windows | Mic laptop, USB headset | Ogg/Opus hoặc WebM/Opus | Các ca trên và MIME/magic khớp |
| Chrome Android | Mic tích hợp, Bluetooth headset | WebM/Opus | interruption, background/foreground, size/duration |
| Safari iOS | Mic tích hợp, Bluetooth headset | MIME thực tế do browser hỗ trợ | permission lifecycle, interruption và fallback không tạo file giả |

Ma trận này là yêu cầu chạy, không phải bằng chứng đã chạy. Mỗi execution trace phải ghi browser/OS version, loại thiết bị ở mức không nhận diện cá nhân, MIME thực tế, policy/provider version, kết quả và correlation đã làm sạch. Không ghi nội dung audio.

## 5. Gate chạy lại

### Gate local

1. `dotnet test WordSoulApi.sln --no-restore`: toàn bộ unit và integration pass, không test nào cần Azure/Gemini credential.
2. Trong `wordsoul-app`: `npm test`, `npm run build`; lint file thay đổi phải pass. Lỗi lint tồn tại ngoài phạm vi phải được ghi rõ, không được che giấu.
3. Secret/diff scan không phát hiện credential, raw audio/provider payload hoặc file ngoài batch.
4. Contract ID và Task ID duy nhất; liên kết module hợp lệ.

### Gate release còn mở

- `C0-T002`: staging/live execution trace B-G01–B-G06.
- Provider thật: credential đã rotate, vendor retention/no-training evidence, circuit/timeout và cost receipt.
- Fairness: tối thiểu 100 cặp phù hợp mỗi cohort theo contract M05-T025; fixture synthetic không được tính.
- Device matrix `L4`: chạy đủ browser/thiết bị đã chọn cho release.
- Durable outbox/inbox M04/M06/M07, erasure worker M01 và distributed observability M11/M12 phải có contract/integration/runtime evidence trước khi bật side effect.

## 6. Kết luận nghiệm thu

`M05-CROSS-FUNCTIONAL-ACCEPTANCE-1.0` là chỉ mục chạy lại và phân loại bằng chứng. Task M05-T042 được đóng khi gate local đạt và mọi khoảng trống `L4` tiếp tục được ghi là release gap. Việc đóng task không cho phép bật provider thật, phát thưởng/quest hoặc suy diễn rằng thiết bị vật lý đã được kiểm chứng.

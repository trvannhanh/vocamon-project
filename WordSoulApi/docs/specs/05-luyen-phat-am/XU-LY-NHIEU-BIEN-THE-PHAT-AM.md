# Xử lý nhiều biến thể phát âm M05

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M05-MULTI-ACCENT-VARIANTS-1.1` |
| Task | M05-T008 |
| Đầu vào | `M05-AUDIO-MODEL-DATA-1.1` (M05-T006), M12 pronunciation provider contract |
| Phạm vi | Chọn biến thể đã xác minh theo từng lần luyện, đồng bộ IPA/audio/locale chấm và lưu accent trong kết quả |
| Phiên bản | 1.1 — 2026-08-28 |

## 1. Kết quả triển khai

- API practice trả `defaultAccentCode` và `accentVariants`; mỗi variant gồm accent, IPA, audio, duration, waveform và provenance/license riêng.
- Learner chỉ hiển thị lựa chọn thật sự có trong `accentVariants`. Khi đổi accent, audio mẫu và IPA đổi cùng nhau; bản ghi và `AudioAttemptId` cũ được hủy để không tái dùng sai payload.
- `POST /api/pronunciation-attempts` nhận `TargetAccent` nhưng server tự tra reference đã xác minh. Client không được cung cấp reference text.
- Provider nhận đúng reference và locale của variant đã chọn. Variant không tồn tại bị chặn trước provider bằng `422 PRONUNCIATION_ACCENT_VARIANT_NOT_AVAILABLE`.
- Fingerprint idempotency gồm accent, IPA, SHA-1 nguồn và phiên bản dữ liệu. Cùng ID nhưng đổi accent trả `409 IDEMPOTENCY_CONFLICT`.
- `PronunciationAttempt.TargetAccent`, response, lịch sử, thống kê và trend đều giữ accent; không so sánh cohort qua ranh giới accent chưa được chứng minh tương đương.

## 2. Catalog hiện hành

Catalog `M05-NEWBIE-PRACTICE-LIST-1.4` có 20 từ và 21 audio variant:

- 20 variant `en-US` là mặc định.
- `water` có thêm variant `en-GB`: IPA `/ˈwɔː.tə/`, audio `En-uk-water.ogg`, duration 1.250 ms, SHA-1 `138388c677dc2f838e9935cfbda64c6cb457bd32`, giấy phép CC BY 3.0 US.
- 19 từ còn lại chỉ hiện `en-US`. Hệ thống không dựng IPA/audio `en-GB` bằng suy đoán.

Lựa chọn hiện tại có phạm vi phiên/lần thử. M05-T008 không thêm `PreferredAccent` bền vững vào hồ sơ người dùng; việc đó cần một contract settings/identity riêng nếu sản phẩm quyết định hỗ trợ sau này.

## 3. Luồng bắt buộc

```mermaid
flowchart LR
    A[API trả các variant đã xác minh] --> B[Người học chọn variant]
    B --> C[UI đổi IPA và audio]
    C --> D[Gửi audio + TargetAccent]
    D --> E[Server resolve đúng reference]
    E -->|không có| F[422, không gọi provider]
    E -->|có| G[Provider nhận reference + locale]
    G --> H[Lưu attempt và trả TargetAccent]
```

## 4. Invariant và nghiệm thu

| Gate | Điều kiện đạt |
|---|---|
| `MAV-G01` | Không thể gọi provider nếu vocabulary/accent không có reference đã xác minh. |
| `MAV-G02` | IPA, audio, provider locale, fingerprint, response và lịch sử cùng một accent. |
| `MAV-G03` | Đổi accent trên cùng `AudioAttemptId` tạo idempotency conflict, không chấm lần hai. |
| `MAV-G04` | UI chỉ cho chọn variant do API trả; thiếu variant thì khóa ghi/gửi chấm. |

Fake provider deterministic là chuẩn nghiệm thu local. Chất lượng chấm bằng provider thật và evidence staging/live vẫn thuộc release gate `C0-T002`, không được suy ra từ test local.

## 5. Test cases

| Case | Tình huống | Kết quả |
|---|---|---|
| `MAV08-01` | Chấm `water` với `en-GB` | Provider nhận `water` + `en-GB`; response trả `TargetAccent=en-GB`. |
| `MAV08-02` | Chấm `cat` với `en-GB` | Trả 422 stable error trước quota/provider. |
| `MAV08-03` | Cùng ID gửi `water/en-US`, sau đó `water/en-GB` | Lần hai trả 409; provider chỉ được gọi một lần. |
| `MAV08-04` | Đổi accent trên learner | Dừng audio, reset recording/attempt, đổi IPA/audio và gửi accent mới. |
| `MAV08-05` | Xem lịch sử/thống kê | Accent hiển thị và được dùng làm cohort boundary. |

## 6. Lịch sử

| Ngày | Phiên bản | Thay đổi |
|---|---|---|
| 2026-08-24 | 1.0 | Chốt contract đa accent ban đầu. |
| 2026-08-28 | 1.1 | Triển khai fail-closed API/web, variant `water/en-GB`, provenance theo variant và test idempotency. |

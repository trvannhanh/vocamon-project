# Chính sách thú cưng trùng M06

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M06-PET-DUPLICATE-POLICY-1.0` |
| Task | M06-T020 |
| Baseline | `M06-PET-OWNERSHIP-1.0`, `M06-VERSIONED-REWARD-CALCULATION-1.0` |
| Phiên bản | 1.0 — 2026-08-30 |

## Quyết định sản phẩm

Một acquisition có outcome `ALREADY_OWNED` tạo đúng một duplicate claim ở trạng thái `PENDING`; hệ thống không tự cộng XP, quest hoặc tự chọn cách chuyển đổi. Learner nhận claim ID, policy version, ảnh chụp độ hiếm/sao và ba lựa chọn:

- `STAR_PROGRESS`: chuyển claim thành tiến trình nâng sao của ownership hiện có.
- `KEEP_VARIANT`: giữ thành cá thể biến thể thuộc cùng loài nhưng không tạo thêm `UserOwnedPet`; biến thể không tự active hoặc nhân hiệu ứng.
- `GROWTH_MATERIAL`: chuyển thành vật phẩm tăng trưởng tổng quát.

## Bảng tỷ lệ phiên bản 1.0

| Độ hiếm | Star units | Growth material |
|---|---:|---:|
| Common | 1 | 10 |
| Uncommon | 2 | 20 |
| Rare | 3 | 35 |
| Epic | 5 | 60 |
| Legendary | 8 | 100 |

Chi phí nâng từ sao 1→2, 2→3, 3→4 và 4→5 lần lượt là 2, 3, 5 và 8 lần `Star units` của đúng độ hiếm. Sao tối đa là 5; phần dư được giữ làm tiến trình nhưng không vượt một ngưỡng nâng sao kế tiếp. `KEEP_VARIANT` có trần 5 cá thể biến thể cho mỗi ownership. `GROWTH_MATERIAL` có trần phát hành 1.000 đơn vị/user/ngày UTC; yêu cầu vượt trần bị giữ `PENDING`, không mất claim.

## Dữ liệu và chống lặp

- Claim unique theo `AcquisitionOperationId` và giữ rarity/star/policy snapshot tại lúc tạo.
- Resolve nhận `ResolutionOperationId` GUID và fingerprint bind user, claim, action, policy version.
- Cùng operation/cùng fingerprint trả kết quả cũ; cùng operation/khác payload trả 409; claim đã resolve bằng operation khác cũng trả 409.
- Resolution, ledger entry và projection đích commit trong một transaction. Mỗi claim có tối đa một ledger entry.
- Ledger append-only lưu action, unit code, amount, policy version, source acquisition, before/after projection và UTC; không sửa lịch sử khi policy đổi.

## Kết quả learner

Completion response phân biệt `GRANTED`, `NOT_GRANTED`, `DUPLICATE_PENDING` và `DUPLICATE_RESOLVED`. Kết quả resolve trả action, lượng nhận, star/variant/material trước-sau, policy version và thời điểm. Technical failure không được hiển thị như đã chuyển đổi.

## Ranh giới

M06-T021 tiếp tục chuẩn hóa XP/cấp pet và M06-T025 quản lý pet active. Variant ở task này chỉ là collection identity, chưa mang hiệu ứng riêng. Thay tỷ lệ/trần cần policy version mới, preview M11 và không hồi tố claim đã tạo.

## Kiểm thử nghiệm thu

- Mỗi acquisition trùng chỉ tạo một claim; replay không tạo claim hoặc ledger thứ hai.
- Ba action tạo đúng projection/ledger; trần sao, variant và daily material đều fail-closed.
- Resolve sai user, payload conflict và concurrent resolution không tiêu claim hai lần.
- Response hiển thị policy snapshot và kết quả đã commit.

# Chuẩn hóa kinh nghiệm và cấp thú cưng M06

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M06-PET-LEVEL-1.0` |
| Task | M06-T021 |
| Baseline | `M06-LEDGER-MODEL-1.0`, `M06-PET-CATALOG-1.0` |
| Phiên bản | 1.0 — 2026-08-30 |

## Quyết định sản phẩm

XP thú cưng tách hoàn toàn khỏi XP người dùng. Một lần tăng XP chỉ thay đổi đúng ownership được chỉ định, ghi ledger append-only và không tự tiến hóa. Tiến hóa thuộc M06-T022–T023 và phải là thao tác riêng có preview/điều kiện riêng.

## Công thức phiên bản 1.0

XP cần để đi từ cấp hiện tại `L` lên cấp kế tiếp:

`ceil((100 + 25 × (L - 1)) × rarityMultiplier)`

| Độ hiếm | Hệ số |
|---|---:|
| Common | 1,00 |
| Uncommon | 1,10 |
| Rare | 1,25 |
| Epic | 1,50 |
| Legendary | 2,00 |

Cấp tối đa là 100. Một lần nhận có thể tăng nhiều cấp; XP sau khi trừ từng ngưỡng được giữ nguyên làm tiến trình cấp kế tiếp. Ở cấp tối đa, XP mới vẫn được giữ trong `Experience` và `LifetimeExperience`, không bị cắt bỏ.

## Dữ liệu và chống lặp

- `UserOwnedPet` giữ level, XP dư, tổng XP trọn đời, policy version và `rowversion` để phát hiện cập nhật đồng thời.
- Mỗi nguồn gọi `AwardPetExperienceAsync` bằng `sourceModule + referenceEventId` ổn định.
- Fingerprint bind user, ownership, lượng XP và policy version. Cùng khóa/cùng payload trả kết quả ledger cũ; cùng khóa/khác payload trả 409 `PET_EXPERIENCE_IDEMPOTENCY_CONFLICT`.
- Projection ownership và `PetExperienceLedgerEntry` được lưu cùng một lần commit. Ledger giữ before/after của level, XP dư, lifetime XP, pet snapshot, policy và UTC.
- Unique index bảo vệ operation nguồn; optimistic concurrency ngăn hai phép tăng khác nhau ghi đè projection âm thầm.

## Tương thích và chuyển đổi dữ liệu

Migration tăng dần giữ nguyên cấp/XP hiện có. `LifetimeExperience` legacy được khởi tạo gần đúng bằng `(Level - 1) × 100 + Experience`; dữ liệu này chỉ làm mốc chuyển đổi, không dùng để hạ hoặc tính lại cấp đã đạt. Mọi lần tăng mới dùng policy 1.0 và có ledger đầy đủ.

Luồng hoàn thành phiên học dùng reference `learning-session:{sessionId}:active-pet-xp`, nên retry không cộng XP thú cưng lần hai. Endpoint nâng cấp tương thích cũ vẫn tạo operation ledger riêng cho mỗi yêu cầu thủ công.

## Ranh giới

- Không tự đổi `PetId`, tiêu vật phẩm hoặc tạo lịch sử tiến hóa trong task này.
- Không quy đổi qua lại giữa XP người dùng và XP thú cưng.
- Thay công thức, hệ số rarity hoặc trần cấp cần policy version mới, mô phỏng tác động và không làm giảm level đã đạt.
- SQL migration đã sinh và kiểm tra script/model; môi trường local hiện chưa áp dụng được vì MSSQLLocalDB runtime không khởi tạo automatic instance.

## Kiểm thử nghiệm thu

- XP dưới ngưỡng, đúng/vượt ngưỡng và tăng nhiều cấp giữ đúng phần dư.
- Rarity dùng đúng hệ số; cấp tối đa không làm mất XP.
- Replay không mutation/ghi ledger lần hai; payload khác cùng reference trả conflict.
- Pet đủ điều kiện tiến hóa vẫn không tự tiến hóa khi nhận XP.
- Build, unit, integration, EF model-drift và migration script đều đạt.

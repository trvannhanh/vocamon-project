# Xử lý pet đang dùng khi tiến hóa M06

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M06-PET-CONTEXT-SNAPSHOT-1.0` |
| Task | M06-T024 |
| Baseline | `M06-PET-EVOLUTION-COMMIT-1.0`, `M03-SESSION-CONTENT-SNAPSHOT-1.0`, `M08-FORMATION-SNAPSHOT-ENGINE-1.0` |
| Phiên bản | 1.0 — 2026-08-30 |

## Quyết định sản phẩm

Tiến hóa chỉ đổi dạng trên ownership bền vững cho các ngữ cảnh tạo sau thời điểm commit. Phiên học và trận đã khóa pet phải tiếp tục dùng snapshot cũ đến khi kết thúc; chúng không đọc lại catalog pet qua `UserOwnedPet.PetId` để thay đổi hiệu ứng, type, rarity, level, hình ảnh hoặc HP giữa chừng.

## Ranh giới snapshot

### Phiên học

Khi tạo phiên, M03 gọi M06 đúng một lần để lấy hiệu ứng của pet active còn hợp lệ. `LearningSession` lưu pet catalog ID, tên/mô tả/icon hiệu ứng, các giá trị XP/catch/hint/penalty, policy version, `PetEffectSnapshottedAtUtc` và hạn hiệu lực bằng thời điểm hết hạn phiên.

Tiếp tục một phiên cũ chỉ trả dữ liệu đã lưu; không gọi lại pet service. Vì vậy tiến hóa, đổi pet active hoặc thay catalog sau đó không nhân bản hay thay hiệu ứng của phiên đang mở. Pet catalog inactive không tạo snapshot hiệu ứng mới.

### Trận PvE và PvP

`BattlePetState` được tạo khi đội hình được khóa, không chờ lần gọi SignalR bắt đầu trận:

- PvE: snapshot đội người chơi và Gym trong cùng lần lưu tạo `BattleSession`.
- PvP challenger: snapshot khi tạo phòng.
- PvP opponent: snapshot khi join phòng.

Mỗi state lưu ownership reference nếu có, `PetIdSnapshot`, level, rarity, type/secondary type, tên, ảnh, MaxHp, policy version và UTC. Damage và response luôn dùng state này. Cùng một `(BattleSessionId, PlayerIndex, SlotIndex)` là duy nhất; lần start/reconnect đọc state cũ và không tạo thêm hiệu ứng hoặc pet state.

## Hành vi quanh thời điểm tiến hóa

| Thứ tự | Kết quả |
|---|---|
| Tạo phiên/trận → tiến hóa → tiếp tục | Ngữ cảnh giữ form và hiệu ứng trước tiến hóa |
| Tiến hóa commit → tạo phiên/trận mới | Ngữ cảnh mới snapshot form đích |
| Tiến hóa trong lúc chờ PvP | Người đã khóa đội giữ snapshot của mình; người join snapshot tại thời điểm join |
| Reconnect/start gọi lặp | Đọc lại snapshot hiện có; unique slot ngăn nhân bản |

Không sao chép ownership khi tiến hóa. Snapshot chỉ là dữ liệu giải thích và tính toán của ngữ cảnh; M03/M08 không sửa ownership hay tự tiến hóa pet.

## Dữ liệu legacy và migration

Migration `20260830125050_AddVersionedPetContextSnapshots` thêm metadata snapshot nullable để không bịa `PetId`, level, rarity, policy hoặc UTC cho lịch sử cũ. Các trường display/type/HP legacy đang có vẫn được giữ nguyên. Migration dừng rõ nếu đã tồn tại nhiều battle state cùng session/player/slot trước khi tạo unique index; không tự xóa hay gộp lịch sử.

M06-T027 sẽ tiếp tục chuẩn hóa snapshot dùng chung giữa mọi consumer. Task này chỉ chốt hành vi khi tiến hóa và các ranh giới runtime hiện có; không đánh dấu hoàn thành toàn bộ M03-T009 hoặc M08.

## Kiểm thử nghiệm thu

- Phiên mới ghi effect policy/time/expiry; resume trả snapshot cũ và không gọi lại pet service.
- Pet inactive không sinh hiệu ứng mới.
- Trận PvP snapshot form nguồn; sau khi cùng ownership tiến hóa, snapshot cũ giữ nguyên và phòng mới dùng form đích.
- Mỗi đội hình có đúng ba slot duy nhất; duplicate slot bị database từ chối.
- 551 unit test và 52 integration test đạt; build, EF model-drift và SQL migration script đạt.
- Áp migration local chưa chạy được vì MSSQLLocalDB runtime không tạo được automatic instance.

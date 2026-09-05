# Đặc tả luật trận chuẩn M08

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-STANDARD-MATCH-RULES-1.0` |
| Task | M08-T004 |
| Đầu vào | M08-MATCH-STATE-MACHINE-1.0 (M08-T003), M06-ASSET-ITEM-DICT-1.0 (M06-T001) |
| Phạm vi | Quy định chi tiết các công thức toán học và luật chơi: tính toán sát thương (Damage Calculation), hệ số tốc độ (Speed Multiplier), sát thương chí mạng (Critical Strike), thời gian lượt đánh và cơ chế hồi phục |
| Tự kiểm | C-G05, REL-04 |
| Phiên bản | 1.1 — 2026-09-05 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa bộ quy tắc và công thức toán học cho các trận đấu trong Đấu trường.

- **Công Thức Sát Thương Tính Toán Tại Server (`Server Combat Formula`)**:
  - Khi người chơi trả lời **ĐÚNG** câu hỏi từ vựng trong thời gian $t$ giây (giới hạn $T_{\max} = 10\text{s}$):
    $$\text{Damage} = \operatorname{round}(\text{BaseAtk} \times \text{SpeedMultiplier} \times \text{ComboMultiplier} \times \text{CritMultiplier} \times \text{PetBuffMultiplier})$$
    $$\text{SpeedMultiplier} = 1 + \frac{T_{\max} - \min(t,T_{\max})}{T_{\max}} \times 0.5$$
  - Trả lời **SAI** hoặc **HẾT GIỜ**: Người chơi nhận đòn phản công từ quái: $\text{PlayerHp} = \text{PlayerHp} - \text{BossAtk}$.
- **Tính Bất Biến Của Kiến Thức Học Thuật (`Pedagogical Primacy Invariant`)**:
  - Hiệu ứng thú cưng hoặc vật phẩm chỉ có thể tăng `BaseAtk` hoặc tăng `CritMultiplier`; TUYỆT ĐỐI KHÔNG làm biến câu trả lời sai thành gây sát thương cho Boss.

## 2. Bảng Thông Số Luật Trận Chuẩn (Standard Ruleset Parameters)

| Tham số | Giá trị chuẩn | Ý nghĩa |
|---|---|---|
| `TurnTimeLimitSec` | 10 giây | Thời gian tối đa cho 1 câu hỏi |
| `SpeedMultiplier` | Tuyến tính từ x1.5 tại 0 giây đến x1.00 tại 10 giây | Không có ngưỡng tốc độ dạng bật/tắt; ví dụ 2 giây nhận x1.40 |
| `BaseCritChance` | 10% | Tỷ lệ chí mạng cơ bản (nhận x1.5 sát thương) |
| `BaseAtk` | 100 | Sát thương cơ sở trước tốc độ, combo, chí mạng, hệ và hiệu ứng thú |
| `BossCounterAttack` | 30 | Đòn phản công PvE khi trả lời sai/hết giờ, trước hệ và hiệu ứng thú |
| `PvERoundCount` | 10 câu | Kết thúc sớm chỉ khi một đội hết HP |
| `PvPRoundCount` | 7 vòng | Kết thúc sớm chỉ khi một đội hết HP; cho phép hòa sau vòng 7 |
| `MaxCombatTurns` | 20 lượt | Giới hạn tối đa số lượt thi đấu để tránh vòng lặp vô hạn |
| `ConsecutiveComboBonus` | +10% / câu đúng liên tiếp | Tối đa +50% combo bonus |

### 2.1. Nguồn thời gian và thứ tự tính

- Server lưu `ActivatedAtUtc` của từng vòng và tự tính thời gian từ lúc kích hoạt đến lúc nhận đáp án. `ElapsedMs` do client gửi không tham gia điểm hoặc sát thương.
- Trả lời tại hoặc sau 10.000 ms là hết giờ. Sai/hết giờ có `Score = 0`, reset combo và không thể chí mạng.
- Combo của lượt đúng thứ `n` dùng `(n - 1) × 10%`, tối đa 50%. Kết quả sát thương được làm tròn `AwayFromZero` sau khi nhân các hệ số.
- Xác suất chí mạng được lấy tại server; client chỉ nhận kết quả `Critical` đã quyết định.
- PvP lấy chênh lệch sát thương chuẩn của hai bên; bằng nhau thì không ai mất HP. Sau 7 vòng, so điểm rồi trạng thái HP; nếu vẫn bằng nhau thì `DRAW`, tuyệt đối không dùng thời gian làm tiêu chí phá hòa.
- PvE tạm dừng thì đồng hồ vòng được dịch theo thời gian pause; PvP mất kết nối không dừng đồng hồ vòng và chỉ có 30 giây kết nối lại.

### 2.2. Ví dụ đối soát

| Đầu vào | Kết quả trước hệ/hiệu ứng thú |
|---|---|
| Đúng ở 2.000 ms, `BaseAtk=100`, combo 1, không crit | `100 × 1.40 = 140` damage |
| Lượt đúng thứ 3 ở 5.000 ms, không crit | `100 × 1.25 × 1.20 = 150` damage |
| Đúng ở 5.000 ms, combo 1, crit | `round(100 × 1.25 × 1.50) = 188` damage |
| Sai hoặc nhận tại 10.000 ms | 0 damage tấn công; PvE nhận phản công cơ sở 30 |

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `SMR-G01`: 100% kết quả sát thương được tính toán chính xác theo công thức chuẩn và không bị can thiệp bởi client.
- `SMR-G02`: Trận đấu luôn kết thúc trong tối đa 20 lượt đánh (không xảy ra trận đấu bất tận).

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `SMR04-01` | Người chơi trả lời đúng trong 2 giây (BaseAtk = 100) | Gây ra ít nhất 140 sát thương cho Boss nhờ bonus tốc độ. |
| `SMR04-02` | Người chơi trả lời sai câu hỏi | Boss không mất máu, người chơi bị trừ máu theo `BossAtk`. |
| `SMR04-03` | Người chơi đạt chuỗi 3 câu đúng liên tiếp | Nhận combo bonus +20% vào sát thương của lượt thứ 3. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M08-SMR-F01` | `CombatCalculator` thuần đóng gói tốc độ/combo/crit/điểm và chênh lệch PvP | Đã có unit test xác định cho công thức, biên timeout, trần và đầu vào lỗi | Đóng tại M08-T004 |
| `M08-SMR-F02` | `ArenaBattleService` từng tin `ElapsedMs` của client và dùng 50/30 câu | Đã chuyển sang `ActivatedAtUtc` phía server và đúng 10 câu PvE/7 vòng PvP | Đóng tại M08-T004 |
| `M08-SMR-F03` | Contract state cũ thiếu kết quả hòa dù M08-D003 yêu cầu | Bổ sung terminal `DRAW`, UI trung lập và ELO 0.5/0.5 | Đóng tại M08-T004 |

## 5. Tự kiểm M08-T004
- Đã hoàn thành đặc tả `M08-STANDARD-MATCH-RULES-1.0`.
- Chốt công thức tính sát thương, thời gian 10s/lượt, combo bonus và nguyên tắc bảo toàn học thuật.
- Ghi nhận 2 Regression Gates (`SMR-G01`–`SMR-G02`) và 3 Test Cases (`SMR04-01`–`SMR04-03`).

### 5.1. Hiện thực 1.1

- `CombatCalculator` là nguồn chuẩn cho thời hạn 10 giây, tốc độ tuyến tính, combo +10% tối đa +50%, crit 10% ×1.5 và phép làm tròn xác định.
- PvE tạo đúng 10 câu, PvP đúng 7 vòng; cả hai nhỏ hơn trần tuyệt đối 20 lượt. Server từ chối trả lời sai `CurrentRound` và không dùng thời gian do client khai báo.
- `BattleRound` lưu thời điểm kích hoạt cùng combo/crit/speed đã áp dụng; response trả `CombatRulesVersion` để đối soát công thức.
- PvP có terminal `DRAW`, ELO dùng kết quả 0.5/0.5 và không tăng số trận thắng/thua khi hòa.
- Migration `20260905141559_AddStandardMatchRules` bổ sung dữ liệu đối soát theo hướng tăng dần, không sửa lịch sử migration.

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới đặc tả luật trận chuẩn M08-T004 | WSA-7K2 |
| 2026-09-05 | 1.1 | Hiện thực calculator/server clock, 10 câu PvE, 7 vòng PvP, terminal hòa và migration đối soát | WSA-7K2 |

# Đặc tả luật trận chuẩn M08

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-STANDARD-MATCH-RULES-1.0` |
| Task | M08-T004 |
| Đầu vào | M08-MATCH-STATE-MACHINE-1.0 (M08-T003), M06-ASSET-ITEM-DICT-1.0 (M06-T001) |
| Phạm vi | Quy định chi tiết các công thức toán học và luật chơi: tính toán sát thương (Damage Calculation), hệ số tốc độ (Speed Multiplier), sát thương chí mạng (Critical Strike), thời gian lượt đánh và cơ chế hồi phục |
| Tự kiểm | C-G05, REL-04 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này chuẩn hóa bộ quy tắc và công thức toán học cho các trận đấu trong Đấu trường.

- **Công Thức Sát Thương Tính Toán Tại Server (`Server Combat Formula`)**:
  - Khi người chơi trả lời **ĐÚNG** câu hỏi từ vựng trong thời gian $t$ giây (giới hạn $T_{\max} = 10\text{s}$):
    $$\text{Damage} = \text{BaseAtk} \times \left(1 + \max\left(0, \frac{T_{\max} - t}{T_{\max}}\right) \times 0.5\right) \times \text{CritMultiplier} \times \text{PetBuffMultiplier}$$
  - Trả lời **SAI** hoặc **HẾT GIỜ**: Người chơi nhận đòn phản công từ quái: $\text{PlayerHp} = \text{PlayerHp} - \text{BossAtk}$.
- **Tính Bất Biến Của Kiến Thức Học Thuật (`Pedagogical Primacy Invariant`)**:
  - Hiệu ứng thú cưng hoặc vật phẩm chỉ có thể tăng `BaseAtk` hoặc tăng `CritMultiplier`; TUYỆT ĐỐI KHÔNG làm biến câu trả lời sai thành gây sát thương cho Boss.

## 2. Bảng Thông Số Luật Trận Chuẩn (Standard Ruleset Parameters)

| Tham số | Giá trị chuẩn | Ý nghĩa |
|---|---|---|
| `TurnTimeLimitSec` | 10 giây | Thời gian tối đa cho 1 câu hỏi |
| `FastAnswerThresholdSec` | 3 giây | Ngưỡng trả lời nhanh nhận thêm 50% sát thương thưởng |
| `BaseCritChance` | 10% | Tỷ lệ chí mạng cơ bản (nhận x1.5 sát thương) |
| `MaxCombatTurns` | 20 lượt | Giới hạn tối đa số lượt thi đấu để tránh vòng lặp vô hạn |
| `ConsecutiveComboBonus` | +10% / câu đúng liên tiếp | Tối đa +50% combo bonus |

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
| `M08-SMR-F01` | Triển khai class `CombatCalculator` đóng gói logic tính toán | Viết unit tests bao phủ 100% | M08-T004 |

## 5. Tự kiểm M08-T004
- Đã hoàn thành đặc tả `M08-STANDARD-MATCH-RULES-1.0`.
- Chốt công thức tính sát thương, thời gian 10s/lượt, combo bonus và nguyên tắc bảo toàn học thuật.
- Ghi nhận 2 Regression Gates (`SMR-G01`–`SMR-G02`) và 3 Test Cases (`SMR04-01`–`SMR04-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới đặc tả luật trận chuẩn M08-T004 | WSA-7K2 |

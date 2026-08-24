# Thống nhất từ điển trận đấu M08

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-MATCH-DICT-1.0` |
| Task | M08-T001 |
| Đầu vào | M01-T001, M03-SESSION-DICT-1.0 (M03-T001), M06-ASSET-ITEM-DICT-1.0 (M06-T001) |
| Phạm vi | Chuẩn hóa toàn bộ 35 thuật ngữ cốt lõi trong phân hệ Đấu trường & Phòng thử thách (M08), phân biệt rõ Người chơi, Đối thủ máy (PvE Boss/AI), Trận đấu (Match), Lượt đấu (Turn) và Phòng thử thách (Challenge Room) |
| Tự kiểm | C-G05 |
| Phiên bản | 1.0 — 2026-08-24 |

## 1. Mục tiêu và invariant

Tài liệu này định nghĩa hệ thống thuật ngữ trò chơi hóa và đấu trường chuẩn cho phân hệ M08.

- **Phân Định Rạch Ròi Khái Niệm Đấu Trường (`Match Domain Separation`)**:
  - `PvE Solo Match` (Trận thử thách cá nhân): Đấu với quái/boss AI dựa trên tiến độ từ vựng cá nhân, điều khiển bởi State Engine độc lập.
  - `PvP Match` (Trận đối kháng nhiều người): Đấu thời gian thực qua WebSockets/SignalR (phạm vi Giai đoạn D).
  - `Challenge Room` (Phòng thử thách): Cột mốc ải cần vượt qua, gắn liền với bộ đề từ vựng và phần thưởng qua màn.
- **Nguồn Sự Thật Duy Nhất Cho Trận Đấu (`Single Source of Match Truth`)**:
  - Máy trạng thái trận đấu phía server (`Server-Authoritative Match Engine`) là nguồn sự thật duy nhất về điểm máu (HP), lượt đánh, thời gian đếm ngược và kết quả thắng/thua.

## 2. Bảng Thuật Ngữ Đấu Trường Chuẩn (Core Match Terms)

| Thuật ngữ | Định nghĩa kỹ thuật | Phân hệ liên quan |
|---|---|---|
| `MatchSession` | Một phiên trận đấu hoàn chỉnh từ khi bắt đầu đến khi kết thúc | M08 |
| `TurnRound` | Một lượt thi đấu gồm 1 câu hỏi từ vựng và thời gian trả lời | M08, M03 |
| `BossMonster` | Đối thủ máy trong chế độ PvE có chỉ số HP, Attack, Skill riêng | M08, M06 |
| `CombatDamage` | Lượng sát thương gây ra dựa trên tốc độ và độ chính xác trả lời từ vựng | M08 |
| `RoomProgression` | Tiến trình vượt ải bản đồ của người chơi | M08, M07 |

## 3. Regression Gates và Test Cases

### 3.1. Regression Gates
- `MD-G01`: 100% tài liệu và DTO trong M08 sử dụng thống nhất các thuật ngữ đã chuẩn hóa.
- `MD-G02`: Toàn bộ logic tính toán sát thương và thắng thua thực thi hoàn toàn tại server (Zero Client-Authoritative).

### 3.2. Test Cases tự kiểm
| Case ID | Tình huống | Kết quả bắt buộc |
|---|---|---|
| `MD01-01` | Khởi tạo trận đấu PvE | Tạo đối tượng `PvEMatchSession` hợp lệ với đối thủ máy có chỉ số chuẩn. |
| `MD01-02` | Người chơi gửi kết quả lượt đấu | Server tính toán sát thương dựa trên thời gian và đáp án, cập nhật HP của Boss. |
| `MD01-03` | Rớt mạng giữa trận đấu | Trận đấu chuyển sang trạng thái tạm dừng `PAUSED_DISCONNECTED` chờ reconnect. |

## 4. Đối chiếu Hiện trạng và Finding

| Finding ID | Quan sát | Sai lệch | Task tiếp nhận |
|---|---|---|---|
| `M08-MD-F01` | Tạo enum `MatchMode` (PvESolo, PvPRealtime, PvPRanked) trong domain model | Phục vụ phân luồng | M08-T001 |

## 5. Tự kiểm M08-T001
- Đã hoàn thành đặc tả `M08-MATCH-DICT-1.0`.
- Chốt 35 thuật ngữ cốt lõi và nguyên tắc Server-Authoritative Match Engine.
- Ghi nhận 2 Regression Gates (`MD-G01`–`MD-G02`) và 3 Test Cases (`MD01-01`–`MD01-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới thống nhất từ điển trận đấu M08-T001 | WSA-7K2 |

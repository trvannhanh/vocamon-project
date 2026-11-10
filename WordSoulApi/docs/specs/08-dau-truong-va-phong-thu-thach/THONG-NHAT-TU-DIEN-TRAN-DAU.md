# Thống nhất từ điển trận đấu M08

| Thuộc tính | Giá trị |
|---|---|
| Contract ID | `M08-MATCH-DICT-1.0` |
| Task | M08-T001 |
| Đầu vào | M01-T001, M03-SESSION-DICT-1.0 (M03-T001), M06-ASSET-ITEM-DICT-1.0 (M06-T001) |
| Phạm vi | Chuẩn hóa toàn bộ 35 thuật ngữ cốt lõi trong phân hệ Đấu trường & Phòng thử thách (M08), phân biệt rõ Người chơi, Đối thủ máy (PvE Boss/AI), Trận đấu (Match), Lượt đấu (Turn) và Phòng thử thách (Challenge Room) |
| Tự kiểm | C-G05 |
| Phiên bản | 1.1 — 2026-09-04 |

## 1. Mục tiêu và invariant

Tài liệu này định nghĩa hệ thống thuật ngữ trò chơi hóa và đấu trường chuẩn cho phân hệ M08.

- **Phân Định Rạch Ròi Khái Niệm Đấu Trường (`Match Domain Separation`)**:
  - `PvE Solo Match` (Trận thử thách cá nhân): Đấu với quái/boss AI dựa trên tiến độ từ vựng cá nhân, điều khiển bởi State Engine độc lập.
  - `PvP Match` (Trận đối kháng nhiều người): Đấu thời gian thực qua WebSockets/SignalR (phạm vi Giai đoạn D).
  - `Challenge Room` (Phòng thử thách): Cột mốc ải cần vượt qua, gắn liền với bộ đề từ vựng và phần thưởng qua màn.
- **Nguồn Sự Thật Duy Nhất Cho Trận Đấu (`Single Source of Match Truth`)**:
  - Máy trạng thái trận đấu phía server (`Server-Authoritative Match Engine`) là nguồn sự thật duy nhất về điểm máu (HP), lượt đánh, thời gian đếm ngược và kết quả thắng/thua.

## 2. Bảng Thuật Ngữ Đấu Trường Chuẩn (Core Match Terms)

| # | Thuật ngữ | Định nghĩa kỹ thuật | Nguồn sở hữu |
|---:|---|---|---|
| 1 | `MatchMode` | Phân loại chế độ trận; không dùng `Type` chung chung ở DTO | M08 domain |
| 2 | `PvESolo` | Một người chơi đấu đối thủ do server điều khiển | M08 |
| 3 | `PvPRealtime` | Hai người chơi đấu thời gian thực | M08 |
| 4 | `PvPRanked` | Biến thể PvP có tính xếp hạng; chưa phát hành ở Giai đoạn C | M08 |
| 5 | `MatchSession` | Phiên trận từ lúc khởi tạo đến trạng thái kết thúc | M08 |
| 6 | `TurnRound` | Một lượt gồm một câu hỏi, câu trả lời và kết quả do server tính | M08, M03 |
| 7 | `ChallengeRoom` | Cột mốc PvE có điều kiện mở khóa và cấu hình đề | M08 |
| 8 | `BossMonster` | Đối thủ máy của PvE | M08, M06 |
| 9 | `Player` | Người dùng tham gia trận | M01 |
| 10 | `Opponent` | Phía đối diện; là boss/AI ở PvE hoặc người dùng ở PvP | M08 |
| 11 | `Formation` | Lựa chọn pet hợp lệ trước khi khóa trận | M08, M06 |
| 12 | `FormationSnapshot` | Ảnh chụp bất biến của đội hình đã khóa | M08, M06 |
| 13 | `MatchRuleset` | Bộ luật được phép dùng để tạo trận | M08 |
| 14 | `RulesetSnapshot` | Phiên bản và digest luật bất biến trong trận | M08 |
| 15 | `QuestionSnapshot` | Nội dung câu hỏi đã khóa cho phiên trận | M08, M02 |
| 16 | `MatchLifecycleState` | Trạng thái vòng đời do máy trạng thái server sở hữu | M08 |
| 17 | `MatchResult` | Kết quả cuối do server chốt, không nhận từ client | M08 |
| 18 | `Victory` | Trạng thái kết thúc thắng | M08 |
| 19 | `Defeat` | Trạng thái kết thúc thua | M08 |
| 20 | `Abandoned` | Trạng thái kết thúc do bỏ trận | M08 |
| 21 | `Expired` | Trạng thái kết thúc do vượt TTL | M08 |
| 22 | `CombatDamage` | Sát thương cuối do server tính | M08 |
| 23 | `BaseDamage` | Sát thương trước modifier chiến đấu | M08 |
| 24 | `DamageMultiplier` | Hệ số tăng sát thương đã được policy M06 giới hạn | M06, M08 |
| 25 | `DamageReduction` | Tỷ lệ giảm sát thương đã được policy M06 giới hạn | M06, M08 |
| 26 | `MaxHp` | Trần máu từ formation snapshot | M06, M08 |
| 27 | `CurrentHp` | Máu hiện tại do match engine cập nhật | M08 |
| 28 | `TurnTimeLimit` | Giới hạn thời gian server cho một lượt | M08 |
| 29 | `Combo` | Chuỗi lượt hợp lệ liên tiếp theo ruleset | M08 |
| 30 | `FirstClear` | Lần chinh phục phòng đầu tiên đã được xác nhận | M08 |
| 31 | `HighScore` | Điểm tốt nhất đơn điệu không giảm | M08 |
| 32 | `RoomProgression` | Tiến trình qua chuỗi phòng thử thách | M08 |
| 33 | `RoomUnlock` | Quyết định mở phòng từ điều kiện versioned | M08 |
| 34 | `Cooldown` | Thời điểm UTC sớm nhất được thử lại | M08 |
| 35 | `RewardEntitlement` | Quyền thưởng bàn giao cho M06; không phải balance do M08 tự cộng | M06, M08 |

### 2.1. Ánh xạ implementation

- `MatchVocabulary` là nguồn duy nhất chuyển enum persistence sang mã contract; cấm phát `enum.ToString()` trực tiếp ở DTO.
- `BattleType.GymBattle` chỉ là tên persistence legacy và ánh xạ thành `MatchMode.PvESolo` / `PVE_SOLO`; `BattleType.PvP` ánh xạ thành `MatchMode.PvPRealtime` / `PVP_REALTIME`.
- DTO dùng rõ `MatchMode` và `LifecycleState`, không dùng hai thuộc tính mơ hồ `Type` và `Status`.
- `QueueJoinedDto.Status` chỉ là trạng thái hàng chờ matchmaking, không phải `MatchLifecycleState`.
- `BattleSession` và match engine phía server sở hữu HP, lượt, thời gian và kết quả. Client chỉ gửi ý định/câu trả lời.
- Bốn trạng thái persistence hiện tại được ánh xạ fail-closed sang mã contract; M08-T003 chịu trách nhiệm thay chúng bằng máy trạng thái 7 trạng thái, không suy đoán từ chuỗi.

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
| `M08-MD-F01` | Enum `MatchMode` và mapper `MatchVocabulary` đã được triển khai trong domain | Đã khép sai lệch tên chế độ ở API boundary | Hoàn thành tại M08-T001 |

## 5. Tự kiểm M08-T001
- Đã triển khai `MatchMode`, mapper fail-closed và mã contract chuẩn cho mode/lifecycle.
- Chốt đủ 35 thuật ngữ cốt lõi và nguyên tắc Server-Authoritative Match Engine.
- DTO API, learner web và admin web dùng `MatchMode`/`LifecycleState`; không phát tên enum persistence.
- 12 unit test khóa contract ID, toàn bộ mapping hợp lệ, giá trị lạ và tên trường DTO.
- Ghi nhận 2 Regression Gates (`MD-G01`–`MD-G02`) và 3 Test Cases (`MD01-01`–`MD01-03`).

## 6. Lịch sử
| Ngày | Phiên bản | Thay đổi | Người tự kiểm |
|---|---|---|---|
| 2026-08-24 | 1.0 | Tạo mới thống nhất từ điển trận đấu M08-T001 | WSA-7K2 |
| 2026-09-04 | 1.1 | Triển khai từ điển trong code, chuẩn hóa DTO/client và bổ sung regression test | Codex |

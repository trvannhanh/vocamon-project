# Vertical Slice 01 — Biome `DailyLife` (Phố Nhịp Sống / Hearthlane)

> **Trạng thái:** `Ready for Production`  
> **Chuẩn áp dụng:** [CONTENT_BIBLE.md](./CONTENT_BIBLE.md) · [UI_GRIMOIRE_SYSTEM.md](./UI_GRIMOIRE_SYSTEM.md) · [LEARNING_GAMIFICATION.md](./LEARNING_GAMIFICATION.md)  
> **Mục tiêu:** Đóng gói hoàn chỉnh **100% nội dung mẫu cho Biome đầu tiên (`VocabularySetTheme.DailyLife`)** gồm Soulkin Guide mở đầu, 8 Soulkin bản địa, 1 Thủ Hộ Vùng (`Realm Warden`), 4 Bộ từ vựng (~100 từ A1–A2) và Prompt Template chuẩn hóa để kiểm chứng trọn bộ dây chuyền sản xuất solo trước khi nhân bản sang `Nature`, `Food`, `Weather`.

---

## 1. Bối cảnh Khu vực (Biome Profile)

| Thuộc tính | Giá trị |
| :--- | :--- |
| **`VocabularySetTheme`** | `DailyLife` |
| **3 Hệ Soulkin bản địa (`ThemePetTypePolicy`)** | **`Hearth`** *(Thường Nhật)* · **`Forge`** *(Cơ Khí)* · **`Pulse`** *(Nhịp Điệu)* |
| **Tên khu vực (`VI` / `EN`)** | **Phố Nhịp Sống** / **Hearthlane** |
| **Mốc CEFR trọng tâm** | `A1` – `A2` |
| **Vị trí trên `WorldMap`** | Vùng đồng bằng thị trấn cổ ấm áp ở khu vực trung tâm lục địa (mở tự do từ đầu, không phủ mây). |
| **Mô tả Biome (`VI`)** | Những con phố lát đá ấm nắng, nơi tiếng ấm trà sớm và nhịp đồng hồ đánh thức các Soulkin gắn với đời sống thường nhật. |
| **Mô tả Biome (`EN`)** | Sunlit cobblestone lanes where morning kettles and steady clocks awaken Soulkin tied to everyday routines. |

---

## 2. Soulkin Đồng hành Đầu tiên (First Companion / Guide)

Thay thế hoàn toàn `Prof. Lexi` và cơ chế chọn 1/3 starter. Người chơi vô tình gặp và ký khế ước với **Quillit** ngay khi mở chốt cuốn Grimoire lần đầu.

| Trường | Đặc tả |
| :--- | :--- |
| **Tên** | **`Quillit`** *(Quill + Lit — cú mực nhỏ đậu trên gáy cuốn Grimoire)* |
| **`PetType` / `Rarity`** | `Hearth` / `Uncommon` *(Unique Starter Companion — không rơi trùng ở bộ từ thường)* |
| **Kích thước & Animation** | `32×32px` · **2-frame Idle** (`soulkin_quillit_s1_base_f1.png`, `soulkin_quillit_s1_base_f2.png`) |
| **File chuẩn** | `soulkin_quillit_s1_base.png` |
| **Lore (`VI`, 22 từ)** | Chú cú mực nhỏ ẩn mình trên trang đầu cuốn Grimoire, thức giấc mỗi khi chủ nhân nghiêm túc ghi nhớ một từ mới. |
| **Lore (`EN`, 20 từ)** | A small ink-feathered owl tucked inside the Grimoire's first folio, waking whenever its keeper truly learns a new word. |
| **Vai trò hướng dẫn** | Xuất hiện dạng chân dung nhỏ góc trang để dẫn dắt Opening Arc, giải thích cơ chế ôn tập SRS, ký khế ước và mở đường sang các khu vực trên bản đồ. |

### Kịch bản Mở đầu (Opening Arc — 3 nhịp ngắn, đúng văn phong bình tĩnh)

1. **Nhịp 1 — Mở chốt Grimoire (Lớp 0 ➔ Lớp 1):**
   - `VI`: *"Chốt đồng đã mở. Cuốn sổ này tự đổi hình dạng theo bàn tay của bạn — và nó vừa nối sang phía bên kia."*
   - `EN`: *"The brass clasp opened. This Grimoire reshapes itself to your hands—and it just bridged the other side."*
2. **Nhịp 2 — Gặp gỡ & Ký Khế Ước Đầu tiên:**
   - `VI`: *"Mình là Quillit. Ở thế giới song song này, mỗi từ bạn thật sự hiểu sẽ đánh thức một Soulkin. Thử đọc vài từ đầu tiên để ký khế ước với mình nhé."*
   - `EN`: *"I'm Quillit. Across this parallel realm, every word you truly grasp calls a Soulkin closer. Learn a few words to seal our pact."*
3. **Nhịp 3 — Mở Bản đồ Tự do:**
   - `VI`: *"Khế ước đã đóng dấu. Toàn bộ lục địa đang mở sẵn trước mắt — bạn muốn ghé Phố Nhịp Sống trước hay chọn thẳng chủ đề mình cần?"*
   - `EN`: *"Our pact is sealed. The whole continent is open—shall we start at Hearthlane, or head straight to the topic you need?"*

---

## 3. Danh mục 8 Soulkin Bản địa `DailyLife`

Toàn bộ là **100% Original IP** (`ImageRightsCleared = true`). Chuỗi tiến hóa tuân thủ sàn kích thước pixel (`32px ➔ 48px ➔ 64px`).

| # | Slug & Tên | Chuỗi tiến hóa | `Rarity` | `Type` (+ Secondary) | Grid | Tên file chuẩn (`base`) | Lore `VI` (`<= 25` từ) | Lore `EN` (`<= 25` từ) |
| :-: | :--- | :--- | :--- | :--- | :-: | :--- | :--- | :--- |
| 1 | `mote` **Mote** | Cấp 1 ➔ `Loomis` (Lv.12) | `Common` | `Hearth` | `32×32` | `soulkin_mote_s1_base.png` | Hạt bụi nắng lơ lửng quanh bậu cửa mỗi sáng, hay đậu lên trang vở của người chịu khó ôn bài. | A warm sun-mote drifting by morning windowsills, settling on open notebooks during quiet study. |
| 2 | `loomis` **Loomis** | Cấp 2 ➔ `Hearthowl` (Lv.24) | `Uncommon` | `Hearth` / `Pulse` | `48×48` | `soulkin_loomis_s2_base.png` | Linh vật mang chiếc đèn sợi mảnh, thu gom những thói quen nhỏ hằng ngày thành quầng sáng bền bỉ. | A gentle lantern-weaver that gathers small daily habits into a steady, comforting glow. |
| 3 | `hearthowl` **Hearthowl** | Cấp 3 (Cuối) | `Rare` | `Hearth` / `Pulse` | `64×64` | `soulkin_hearthowl_s3_base.png` | Cú giữ lò sưởi trầm tĩnh của Phố Nhịp Sống; đôi mắt nó ghi nhớ từng khoảnh khắc đời thường không bao giờ phai. | Hearthlane's calm hearth-owl whose amber eyes keep ordinary moments from ever fading. |
| 4 | `ticklet` **Ticklet** | Cấp 1 ➔ `Pendulyn` (Lv.15) | `Common` | `Forge` | `32×32` | `soulkin_ticklet_s1_base.png` | Sinh vật tí hon hình quả lắc đồng, luôn gõ nhịp đều đặn nhắc chủ nhân giữ chuỗi ôn tập mỗi ngày. | A tiny brass pendulum creature that taps a steady beat to keep daily review streaks alive. |
| 5 | `pendulyn` **Pendulyn** | Cấp 2 (Cuối) | `Uncommon` | `Forge` / `Chrono` | `48×48` | `soulkin_pendulyn_s2_base.png` | Linh vật đồng hồ thanh lịch, biết cắt chia một ngày bận rộn thành những khoảng lặng vừa đủ để học. | A poised clockwork Soulkin that carves calm pockets of study out of busy days. |
| 6 | `teasprout` **Teasprout** | Cấp 1 ➔ `Kettlekin` (Lv.18) | `Uncommon` | `Hearth` / `Flora` | `32×32` | `soulkin_teasprout_s1_base.png` | Chồi lá trà mọc trên miệng tách sứ ấm, tỏa hương dịu giúp đầu óc tỉnh táo trước phiên học mới. | A tender tea sprout perched on a warm porcelain cup, clearing the mind before a lesson. |
| 7 | `kettlekin` **Kettlekin** | Cấp 2 (Cuối) | `Rare` | `Hearth` / `Ember` | `48×48` | `soulkin_kettlekin_s2_base.png` | Linh vật ấm đồng cổ luôn reo khe khẽ khi người học đạt chuỗi trả lời đúng liên tiếp. | An old copper kettle Soulkin that hums softly whenever its keeper lands an answer streak. |
| 8 | `vellumox` **Vellumox** | Độc lập (Hiếm) | `Rare` | `Hearth` / `Forge` | `64×64` | `soulkin_vellumox_s1_base.png` | Linh thú điềm đạm khoác tấm áo giấy vellum, bền bỉ gánh trọn kho từ vựng căn bản của cả vùng đất. | A steady vellum-cloaked beast that patiently carries the foundational vocabulary of the realm. |

### Cấu hình Biến thể (`OwnedPetVariant` — Palette Swap tự động)
Sinh tự động bằng `tools/pixel-pipeline/process_sprite.py --variants dawn,dusk,gilded` từ sprite `base`:
- `dawn`: Tông giấy bình minh ấm (vàng kem + cam đất nhạt).
- `dusk`: Tông mực đêm *Midnight Grimoire* (xanh chàm + bạc ánh trăng).
- `gilded`: Tông viền đồng thau cổ (vàng đồng + nâu gáy sách).

### Phân bổ Tỷ lệ Rơi mẫu (`SetRewardPet` cho các bộ từ `DailyLife`)
- **Nhóm `Common` (`Mote`, `Ticklet`):** `DropRate = 0.35` mỗi con (`0.70` tổng).
- **Nhóm `Uncommon` (`Teasprout`, `Loomis`, `Pendulyn`):** `DropRate = 0.08` mỗi con (`0.24` tổng).
- **Nhóm `Rare` (`Vellumox`, `Kettlekin`):** `DropRate = 0.03` mỗi con (`0.06` tổng — được hưởng `GetRarityMultiplier` đến `50x` sau nhiều phiên học).

---

## 4. Thủ Hộ Vùng `DailyLife` (`Realm Warden` — Bảng `GymLeader`)

| Trường (`GymLeader`) | Giá trị thiết kế |
| :--- | :--- |
| **`Name`** | **`Alden`** |
| **`Title` (`VI` / `EN`)** | **Thủ Hộ Phố Nhịp Sống** / **Warden of Hearthlane** |
| **`Theme` / `RequiredCefrLevel`** | `DailyLife` / `A1` |
| **`GymOrder` / `IsActive`** | `1` / `true` |
| **`BadgeName` (`VI` / `EN`)** | **Ấn Ký Nhịp Sống** / **Hearth Seal** |
| **`AvatarUrl` (tên file chuẩn)** | `warden_dailylife_portrait.png` (`64×64px`) |
| **`BadgeImageUrl` (tên file chuẩn)** | `seal_dailylife.png` (`32×32px` dấu sáp đồng) |
| **Tiểu sử (`Description`, `VI`)** | Người đầu tiên ký khế ước với các Soulkin tại Phố Nhịp Sống. Ông tin rằng vốn từ vững nhất bắt đầu từ những điều giản dị diễn ra mỗi ngày. |
| **Tiểu sử (`Description`, `EN`)** | Among the first to bond with Hearthlane's Soulkin, Alden believes lasting fluency begins with the quiet words spoken every day. |
| **Điều kiện mở Khảo hạch** | Đã học tối thiểu `VocabThreshold = 30` từ thuộc `Theme = DailyLife` (`RequiredMemoryState = "Learning"`), `RequiredLevel = 1`, `QuestionCount = 15` *(rút trực tiếp từ chính các từ `DailyLife` người chơi đã học)*. |
| **Đội hình 3 Soulkin (`GymLeaderPet`)** | Slot 0: `Pendulyn` (Lv.10, Acc `0.65`) · Slot 1: `Kettlekin` (Lv.12, Acc `0.70`) · Slot 2: `Hearthowl` (Lv.15, Acc `0.75`). |

### 3 Câu thoại Cố định của `Alden` (VI + EN)

| Thời điểm | Tiếng Việt (`VI`) | Tiếng Anh (`EN`) |
| :--- | :--- | :--- |
| **1. Trước Khảo hạch (Intro)** | *"Bạn đã gom đủ vốn từ của Phố Nhịp Sống rồi. Hãy để các Soulkin của bạn kiểm chứng lại chúng trong thực chiến."* | *"You've gathered enough of Hearthlane's words. Let your Soulkin put them to a quiet test."* |
| **2. Khi Người chơi Thắng (Victory)** | *"Vững vàng và tự nhiên. Ấn Ký Nhịp Sống này thuộc về cuốn Grimoire của bạn."* | *"Steady and natural. The Hearth Seal belongs in your Grimoire."* |
| **3. Khi Người chơi Thua (Defeat)** | *"Vài từ vẫn còn hơi ngập ngừng. Ôn lại một vòng rồi quay lại đây bất cứ lúc nào."* | *"A few words still hesitated. Take another review pass and return whenever you're ready."* |

---

## 5. Khung 4 Bộ Từ Vựng Mẫu `DailyLife` (~100 từ A1–A2)

Mỗi bộ gồm **25 từ**, chia theo tình huống thực tế. Cột **Tỷ lệ ảnh `LearningAsset`** áp dụng quy tắc *chỉ sinh ảnh cho từ cụ thể dễ hình dung* (giảm ~50% tải duyệt ảnh):

| # | Tên Bộ Từ (`VI` / `EN`) | Độ khó | Mô tả ngắn (`<= 300` ký tự) | Nhóm từ mẫu (25 từ/bộ) | Ảnh `LearningAsset` |
| :-: | :--- | :-: | :--- | :--- | :--- |
| 1 | **Nhịp Sáng & Tại Nhà**<br>*Morning & Home Routine* | `Easy` (A1) | Những vật dụng và hành động quen thuộc từ lúc thức dậy đến khi rời khỏi cửa. | `alarm, blanket, kettle, mirror, toothbrush, towel, window, curtain, slippers, breakfast, wake, stretch, tidy, lock, umbrella…` | ~20/25 từ cụ thể |
| 2 | **Phố Xá & Di Chuyển Gần**<br>*Around the Neighborhood* | `Easy` (A1) | Gọi tên địa điểm, biển chỉ đường và giao dịch nhỏ quanh khu phố hằng ngày. | `bakery, pharmacy, crosswalk, sidewalk, bench, mailbox, parcel, receipt, wallet, corner, borrow, deliver, queue, neighbor…` | ~18/25 từ cụ thể |
| 3 | **Gặp Gỡ & Trò Chuyện Nhỏ**<br>*Everyday Conversations* | `Easy` (A1–A2) | Các động từ và tính từ thiết yếu để hỏi thăm, hẹn gặp và diễn đạt cảm xúc tự nhiên. | `habit, schedule, polite, cheerful, patient, remind, invite, apologize, suggest, prefer, notice, promise, grateful, familiar…` | ~6/25 từ cụ thể *(đa số trừu tượng → bỏ ảnh)* |
| 4 | **Sắp Xếp Thời Gian & Việc Nhà**<br>*Errands & Timekeeping* | `Medium` (A2) | Từ vựng về quản lý lịch trình, sửa chữa lặt vặt và chăm sóc không gian sống. | `calendar, deadline, chore, laundry, pantry, shelf, repair, organize, budget, spare, routine, punctual, errand, clutter…` | ~14/25 từ cụ thể |

---

## 6. Prompt Template Chuẩn cho Pipeline Sinh Ảnh

Dùng chung 1 khuôn prompt để mọi asset đi qua script `tools/pixel-pipeline/process_sprite.py` đều giữ nguyên góc nhìn, ánh sáng và chất liệu Grimoire:

### 6.1. Prompt Sinh Soulkin
```text
16-bit pixel art creature sprite, original fantasy companion "{NAME}" ({VISUAL_DESCRIPTION}),
three-quarter front view facing slightly left, single centered character with full body visible,
warm parchment-friendly natural palette, top-left directional light, crisp dark colored outlines (no pure black),
solid flat bright magenta background (#FF00FF), zero text, zero frame, zero shadow on ground,
inspired by classic cozy tabletop field-journal bestiary, completely original design.
```

### 6.2. Prompt Sinh Chân dung Thủ Hộ Vùng (`Realm Warden`)
```text
16-bit pixel art character bust portrait, "{NAME}", {AGE_AND_ROLE_DESCRIPTION},
calm scholarly expression, wearing cozy practical linen and brass-clasp coat,
three-quarter view, warm natural colors matching vintage parchment grimoire,
top-left light, clean dark-brown pixel outlines, solid flat magenta background (#FF00FF),
no text, no border, original character design.
```

### 6.3. Lệnh Hậu kỳ Tự động (sau khi tải ảnh gốc từ AI)
```bash
python tools/pixel-pipeline/process_sprite.py raw/mote.png \
  --slug mote --stage 1 --size 32 --palette endesga32 \
  --variants dawn,dusk,gilded \
  --out artifacts/sprites/dailylife
```

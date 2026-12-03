# WordSoul Content Bible (Cốt truyện · Mỹ thuật · Âm thanh · Sản xuất Solo)

> **Trạng thái tài liệu:** `Approved v1.0 — Hoàn tất 4 vòng Brainstorm`  
> **Vai trò:** Nguồn chân lý duy nhất (Single Source of Truth) về **Cốt truyện (Lore)**, **Quy chuẩn Hình ảnh (Art)**, **Âm thanh (Audio)** và **Quy trình Sản xuất Nội dung** cho đội ngũ 1 người phát triển.  
> **Tài liệu liên quan:** [PROJECT.md](./PROJECT.md) · [UI_GRIMOIRE_SYSTEM.md](./UI_GRIMOIRE_SYSTEM.md) · [LEARNING_GAMIFICATION.md](./LEARNING_GAMIFICATION.md)

---

## 0. Nền tảng Đã Chốt trong Mã nguồn (Baseline Constraints)

Các quy chuẩn sau đã tồn tại trong codebase và được giữ làm khung cứng cho toàn bộ nội dung:

- **Bối cảnh giao diện (`wordsoul-app`):** **Grimoire Book OS** — cuốn sổ thực địa 5 chương đặt trên mặt bàn gỗ, hai chế độ *Daylight Parchment / Midnight Grimoire*, đa ngôn ngữ `VI / EN`.
- **Thẩm mỹ & Tỷ lệ Sprite:** 16-bit Pixel Art (`--px: 2px`, không dùng emoji hệ thống, không `border-radius` lạc tông). Sàn kích thước Sprite Pet:
  - Cấp 1 (Base): tối thiểu `32×32px`
  - Cấp 2 (Mid): `48×48px`
  - Cấp 3 / Boss / Gym Leader: `64×64px`
  - UI Icons: `16×16px`
- **Văn phong nền:** Ngắn gọn, trực diện, bình tĩnh; tránh văn phong giả tưởng sáo rỗng, tránh lạm dụng dấu `!`.
- **Hệ sinh thái dữ liệu sẵn có:**
  - `10` hệ Soulkin nguyên bản (`PetType`: `Hearth`, `Flora`, `Tide`, `Ember`, `Gale`, `Aether`, `Forge`, `Pulse`, `Umbra`, `Chrono`) ánh xạ **nhiều-nhiều** với `19` khu vực `VocabularySetTheme` qua `ThemePetTypePolicy` (mỗi Biome bốc từ 3 hệ tương thích; mỗi hệ xuất hiện ở 3–8 vùng).
  - `5` bậc hiếm (`Common`, `Uncommon`, `Rare`, `Epic`, `Legendary`) và hệ thống tiến hóa (`BaseFormId` ➔ `NextEvolutionId`).
  - `GymLeader` (Thủ Hộ Vùng / Realm Warden) thiết kế mở rộng 1:1 theo Biome `VocabularySetTheme` (kích hoạt dần bằng `IsActive`).
  - Theo dõi bản quyền asset tích hợp sẵn trên `Pet` (`ImageSource`, `ImageLicense`, `ImageAttribution`, `ImageRightsCleared`).

---

## 1. World & Lore Bible (Cốt truyện & Thế giới quan)

> **Trạng thái:** `Đã chốt (Vòng 1)`

### 1.1. Tóm tắt Thế giới & Mạch Mở đầu (Đã chốt)
- **Thế giới Song song (The Parallel Realm):** Song song với đời thực tồn tại một thế giới khác có bản đồ lục địa chia theo từng khu vực (Biome), nơi các **Soulkin** — sinh vật gắn liền với từng miền khái niệm ngôn ngữ — sinh sống.
- **Cuốn Grimoire Liên Giới (Morphing Grimoire):** Mỗi người dùng sở hữu một quyển Grimoire riêng — cánh cổng kết nối sang thế giới song song. Grimoire **tự biến hình theo ngữ cảnh của chủ nhân** (Đại Cổ Thư 2 trang trên bàn học Desktop ⇄ Sổ tay Thực địa bỏ túi Pocket Grimoire trên Mobile).
- **Cốt truyện Khởi đầu (Opening Arc — Thay thế hoàn toàn cơ chế chọn 1/3 starter & `Prof. Lexi`):**
  - Người chơi tình cờ kích hoạt cuốn Grimoire, bước sang thế giới song song và **vô tình gặp gỡ Soulkin đầu tiên rồi ký khế ước với nó**.
  - **Không dùng cơ chế chọn 1 trong 3 starter:** Chính Soulkin đầu tiên này trở thành **bạn đồng hành kiêm thực thể dẫn dắt** xuyên suốt giai đoạn đầu, hướng dẫn người chơi cách dùng Grimoire và ký khế ước với các Soulkin khác. *(Lợi thế solo dev: tập trung chiều sâu cho 1 companion duy nhất thay vì dàn trải 3 nhánh starter + 1 NPC giáo sư).*
- **Cơ chế Ký Khế Ước Triệu Hồi (Summoning Pact):** Người chơi học, hiểu và ghi nhớ từ vựng thuộc từng khu vực (SM-2 SRS) để **ký khế ước triệu hồi** Soulkin bản địa vào Grimoire; sự gắn kết ngôn ngữ tạo cộng hưởng giúp Soulkin trưởng thành và hỗ trợ ngược lại người chơi.
- **Cấu trúc Cốt truyện Mở (Open-Ended / Endless Frontier):** Có mở đầu rõ ràng, **không có hồi kết đóng** để nuôi dưỡng động lực học tiếng Anh lâu dài.
- **Tuyến mở rộng Cộng đồng (Giai đoạn sau — `UserGroup`):** Khái niệm **Hội Quán (Guild / Order)** được để dành tự nhiên cho tính năng tổ đội/nhóm người học cùng nhau về sau, không nhồi vào phần mở đầu.

### 1.2. Hệ thống Danh xưng, Vai trò & Bản đồ Thế giới (Đã chốt)
- **Người chơi (Player):** Chủ sở hữu Grimoire / Người du hành liên giới ký khế ước triệu hồi.
- **Tên riêng loài sinh vật (thay `Pet` / `Vocamon` ở Lore & UI):** **`Soulkin`** *(Soul + Kin — đồng loại linh hồn, đồng bộ 100% thương hiệu WordSoul, dùng chung cho cả VI & EN; Backend giữ nguyên bảng `Pet` để không breaking change).*
- **Soulkin Đồng hành Đầu tiên (First Companion / Guide):** Soulkin người chơi vô tình gặp & ký khế ước ở màn mở đầu, thay thế hoàn toàn vai trò của `Prof. Lexi`.
- **Thủ Hộ Vùng / Realm Warden (Tái định danh `GymLeader` về Lore & UI):**
  - **Bản chất:** Những người cũng đã ký khế ước với các Soulkin bản địa và đảm nhận vai trò cai quản thử thách của từng khu vực (Biome). *(Backend vẫn giữ nguyên bảng/entity `GymLeader` để tránh breaking change).*
  - **Tỷ lệ 1:1 với Khu vực (`VocabularySetTheme`):** Mỗi Biome trên bản đồ có 1 Thủ Hộ Vùng tương ứng. *Lưu ý triển khai solo:* dùng cờ `IsActive` để kích hoạt dần từng Thủ Hộ theo đợt, không bắt buộc vẽ toàn bộ 18 người cùng lúc.
  - **Điều kiện & Hình thức Khảo hạch:** Khi người chơi học đủ số lượng từ vựng thuộc `Theme` của khu vực đó, thử thách được mở khóa. Phiên khảo hạch sử dụng **toàn bộ hoặc một tập hợp các từ vựng thuộc `Theme` đó mà người chơi đã học**.
- **Cấu trúc Bản đồ Thế giới Song song (`WorldMap`):**
  - **Lục địa chia Biomes cố định, KHÔNG tuyến tính, KHÔNG phủ mây mờ:** Mỗi `VocabularySetTheme` tương ứng với 1 khu vực (Biome) riêng biệt trên bản đồ lục địa.
  - **Tự do tiếp cận ngay từ đầu:** Người dùng có thể đi tới bất kỳ khu vực nào để chọn học bộ từ vựng mình cần mà không bị cốt truyện chặn đường.

### 1.3. Quy chuẩn Viết Vi-Cốt truyện (Micro-Narrative Schema)
Mọi văn bản cốt truyện đều nằm trong schema cố định, không hardcode trong UI:

| Entity | Slot nội dung | Giới hạn độ dài | Ghi chú |
| :--- | :--- | :--- | :--- |
| `VocabularySet` / Khu vực (Biome) | `Description` + ghi chú nhập cảnh | `<= 300` ký tự | Mô tả đặc trưng địa lý/khí chất của `Theme` trên bản đồ |
| `Pet` (`Soulkin`) | `Description` (Hồ sơ Grimoire) | `15–25` từ (`<= 300` ký tự) | Tập tính tại thế giới song song & sợi dây liên kết ngôn ngữ |
| `GymLeader` *(Thủ Hộ Vùng)* | `Title`, `Description`, 3 câu thoại (Khảo hạch / Vượt qua / Chưa đạt) | `1–2` câu / thoại | Thể hiện vai trò cai quản khu vực & mối gắn kết với Soulkin bản địa |

### 1.4. Hệ thống 10 Hệ Soulkin Nguyên bản & Phân bổ Theo Vùng (`ThemePetTypePolicy`)
Tách biệt hoàn toàn khỏi 18 hệ Pokémon. Khi tạo bộ từ vựng (`VocabularySet`), hệ thống ưu tiên bốc Soulkin có `Type` hoặc `SecondaryType` thuộc **3 hệ tương thích của Theme**; đồng thời **mỗi hệ Soulkin xuất hiện tự nhiên ở nhiều vùng** để vừa tạo chiều sâu sinh thái vừa tối ưu tải thiết kế cho 1 người:

| Hệ (`PetType`) | Tên Tiếng Việt | Bản chất | Buff Học tập (`PetBuffService`) | Các Vùng (`VocabularySetTheme`) xuất hiện |
| :--- | :--- | :--- | :--- | :--- |
| **`Hearth`** *(0)* | Thường Nhật | Đời sống, nhà cửa, hơi ấm, thói quen | `Kindred Warmth`: `+5%×mult` XP | `DailyLife`, `Food`, `Health`, `Custom` |
| **`Flora`** *(1)* | Thảo Mộc | Cây cỏ, dược liệu, thiên nhiên, hương vị | `Rootbound`: `+5%×mult` tỉ lệ ký khế ước | `Nature`, `Food`, `Travel`, `Health`, `Art` |
| **`Tide`** *(2)* | Dòng Chảy | Sông biển, mưa gió, giao tiếp, dòng thông tin | `Current`: `+5%×mult` tỉ lệ ký khế ước | `Nature`, `Weather`, `Travel`, `Science`, `Communication` |
| **`Ember`** *(3)* | Nhiệt Hỏa | Lửa bếp, năng lượng, ý chí thi đấu, rèn luyện | `Ignite`: `+10%×mult` XP | `Food`, `Weather`, `Sports`, `Dark`, `Challenge` |
| **`Gale`** *(4)* | Phong Vân | Gió trời, tốc độ, viễn du, bầu không khí | `Tailwind`: `+6%×mult` tỉ lệ ký khế ước | `Nature`, `Weather`, `Travel`, `Sports`, `Communication` |
| **`Aether`** *(5)* | Tri Thức | Tư duy, khoa học, học thuật, chữ nghĩa | `Clarity`: 1 gợi ý miễn phí/phiên (`HintShield`) | `Technology`, `Business`, `Science`, `Mystery`, `Academic`, `TrapWords`, `System`, `Custom` |
| **`Forge`** *(6)* | Cơ Khí | Công nghệ, đồng hồ, tài chính, kỷ luật | `Tempered`: Trả lời sai không giảm tỉ lệ ký khế ước | `DailyLife`, `Technology`, `Sports`, `Business`, `Science`, `Dark`, `Challenge`, `System` |
| **`Pulse`** *(7)* | Nhịp Điệu | Nghệ thuật, âm sắc, sáng tạo, cảm xúc | `Harmony`: `+10%×mult` XP & `+5%×mult` ký khế ước | `DailyLife`, `Health`, `Art`, `Communication`, `TrapWords`, `Custom` |
| **`Umbra`** *(8)* | U Ảnh | Bí ẩn, bóng tối, từ bẫy (idioms/false friends) | `Veil`: `+8%×mult` tỉ lệ ký khế ước | `Art`, `Mystery`, `Dark`, `Academic`, `TrapWords` |
| **`Chrono`** *(9)* | Cổ Ấn | Thời gian, quy luật cổ đại, thử thách đỉnh cao | `Eon`: `+20%×mult` XP *(cap 1.4x)* | `Technology`, `Business`, `Mystery`, `Academic`, `Challenge`, `System` |

---

## 2. Visual & Art Bible (Quy chuẩn Mỹ thuật & Sản xuất Ảnh)

> **Trạng thái:** `Đã chốt (Vòng 2)`

### 2.1. Định hướng Bản quyền & Danh tính Sinh vật (IP Strategy)
- **100% Original IP (`Soulkin`):** Mọi hình ảnh sinh vật, Thủ Hộ Vùng và Ấn Ký đều thiết kế nguyên bản để đảm bảo `ImageRightsCleared = true` trên toàn bộ bảng `Pet` / `PetImageAsset`. Không sử dụng tài nguyên hay dáng hình phái sinh từ Pokémon.
- **Dấu ấn Thị giác:** Phong cách 16-bit Pixel Art ấm áp, cổ điển — ăn nhập trực tiếp với nền giấy da *Daylight Parchment* và *Midnight Grimoire* (`image-rendering: pixelated`, không `border-radius` lạc tông).

### 2.2. Bảng màu, Kích thước & Kỹ thuật Pixel Art
- **Sàn kích thước chuẩn (không trộn độ phân giải pixel — no mixels):**
  - `16×16px`: UI Icons, Ấn Ký nhỏ (`PixelIcons.tsx`).
  - `32×32px`: Soulkin cấp 1 (Base) & Soulkin đồng hành nhỏ.
  - `48×48px`: Soulkin cấp 2 (Mid Evolution).
  - `64×64px`: Soulkin cấp 3 (Final), Legendary, Boss & Chân dung Thủ Hộ Vùng (`Realm Warden`).
- **Bảng màu khóa (Fixed Palette):** Dùng 1 bảng màu pixel duy nhất (khuyến nghị **Endesga 32** hoặc **Resurrect 64** vì độ ấm hài hòa với giấy vellum + mực cổ) để ép mọi asset về cùng 1 thế giới màu.
- **Ánh sáng & Viền:** Nguồn sáng thống nhất từ trên-trái (`top-left`); nền trong suốt (`transparent PNG`); ưu tiên viền tối có sắc độ (hue-shifted dark outline) thay vì đen tuyền `#000000`.
- **Chiến lược Hoạt ảnh (Animation):**
  - **Mặc định toàn hệ thống:** **1 Sprite tĩnh sắc nét** + hoạt ảnh bằng code (`CSS / Framer Motion`: nhún thở `sprite-bob`, nảy khi chọn, rung lắc khi trúng đòn, lóe sáng trắng khi tiến hóa, tôn trọng `prefers-reduced-motion`).
  - **Nâng cấp chọn lọc:** Chỉ làm **2-frame Idle** cho **Soulkin đồng hành đầu tiên (Guide)** và các Soulkin bậc **Legendary**.

### 2.3. Pipeline Tạo & Hậu kỳ Asset (Solo Workflow)
- **Soulkin Sprite (`PetImageAsset`) & Thủ Hộ Vùng:**
  1. Sinh concept gốc bằng AI theo **1 Prompt Template cố định** (khóa góc nhìn 3/4, nền phẳng đồng màu, phong cách 16-bit fantasy).
  2. Chạy script hậu kỳ tự động (Python/Node): *xóa nền ➔ cắt viền vừa khung ➔ downsample nearest-neighbor về đúng grid `32/48/64px` ➔ lượng tử hóa (quantize) vào đúng bảng màu khóa*.
  3. Tinh chỉnh tay nhẹ (pixel cleanup) riêng cho các con chủ lực / Guide / Thủ Hộ Vùng, sau đó upload Cloudinary & ghi nhận nguồn gốc (`ImageSource`, `ImageRightsCleared = true`).
- **Biến thể (`OwnedPetVariant`):** Sinh tự động bằng kỹ thuật **Palette Swap** (hoán đổi nhóm màu chính/phụ bằng script) từ sprite gốc, không vẽ lại từ đầu.
- **Bản đồ Thế giới Song song (`WorldMap`):** Vẽ **1 bản đồ lục địa Pixel Art trung tâm** chia sẵn ranh giới các Biome theo `VocabularySetTheme`, phủ lớp vùng click tương tác bằng SVG/Canvas overlay.
- **Ảnh nền Biome cho Bộ từ vựng & Phiên học (`VocabularySet.ImageUrl` ➔ `LearningSessionDto.BackgroundImageUrl`):**
  - Tỷ lệ chuẩn **`16:9` landscape** (phong cách 16-bit Pixel Art cảnh quan Biome, không nhân vật, không chữ, vùng giữa thoáng để không cạnh tranh với thẻ từ).
  - Sinh trực tiếp bằng nút **Generate Biome Background (AI)** trong `wordsoul-admin/vocabularies` (tự động bơm bối cảnh vùng từ `BIOME_VISUAL_PROFILES` + tên/mô tả bộ từ).
  - **Cơ chế hiển thị 2 tầng trong `LearningSession` (`biomeBackdrop.ts`):** Tầng 1 dùng ảnh nền riêng của `VocabularySet` kèm lớp scrim làm dịu để bảo toàn độ tương phản chữ; Tầng 2 tự fallback về bảng màu khí quyển đặc trưng của Biome (`VocabularySetTheme`) khi bộ từ chưa có ảnh hoặc ảnh lỗi mạng.
- **Ảnh minh họa Từ vựng (`LearningAsset`):** **Chỉ sinh ảnh cho các từ cụ thể dễ hình dung** (danh từ/động từ/tính từ có hình ảnh rõ; bỏ qua từ quá trừu tượng để giảm ~50% khối lượng duyệt). Sinh theo 1 style thống nhất và duyệt hàng loạt trong `wordsoul-admin` giống luồng `ai-content`.

### 2.4. Quy ước Đặt tên File (Naming Convention)
Áp dụng thống nhất trên kho lưu trữ cục bộ & Cloudinary `PublicId`:

| Loại tài sản | Quy ước tên file | Ví dụ |
| :--- | :--- | :--- |
| Soulkin Sprite | `soulkin_{slug}_s{stage}_{variant}.png` | `soulkin_inkowl_s1_base.png` |
| Chân dung Thủ Hộ Vùng | `warden_{theme}_portrait.png` | `warden_dailylife_portrait.png` |
| Ấn Ký / Huy hiệu Vùng | `seal_{theme}.png` | `seal_dailylife.png` |
| Ảnh nền Biome / Bộ từ (16:9) | `biome_{theme}_bg.webp` *(hoặc `set_{id}_bg.webp`)* | `biome_dailylife_bg.webp` |
| Ảnh minh họa từ vựng | `vocab_{id}_{slug}.webp` | `vocab_1042_lantern.webp` |
| Bản đồ Lục địa | `worldmap_continent_v{version}.png` | `worldmap_continent_v1.png` |

### 2.5. Công thức 7 Lớp DNA Thị giác của Soulkin (`soulkinPromptBuilder.ts`)
Hình dáng một Soulkin **không sinh ngẫu nhiên từ 1 dòng tên**, mà được hợp thành cố định từ **7 lớp dữ liệu** ngay trên `wordsoul-admin/src/utils/soulkinPromptBuilder.ts` (gắn thẳng vào nút **Generate with AI** trong trang `Pets`):

| Lớp | Trường nguồn | Ảnh hưởng trực tiếp lên hình dáng sinh vật |
| :-: | :--- | :--- |
| **1** | `Name` + `Description` | Hình tượng cốt lõi, tư thế & tập tính (VD: cú mực đậu gáy sách, quả lắc đồng). |
| **2** | `Type` *(Hệ chính)* | **Vật liệu cơ thể & tông màu chủ đạo** (VD: `Hearth` = sứ/len/đèn ấm, `Forge` = bánh răng đồng/thép, `Aether` = tinh thể mực & ký tự cổ). |
| **3** | `SecondaryType` *(Hệ phụ)* | **Chi tiết điểm nhấn phụ**, không lấn át cơ thể chính (VD: `+ Ember` ➔ đốm than hồng, `+ Chrono` ➔ vòng cát vàng nhỏ). |
| **4** | `Rarity` | **Độ phức tạp silhouette, phụ kiện & trần hào quang** (`Common` tối giản không hào quang ➔ `Rare` có ấn ký đồng ➔ `Legendary` cổ đại uy nghiêm). |
| **5** | `BaseFormId` / `NextEvolutionId` / `RequiredLevel` | **Tỷ lệ giải phẫu theo cấp tiến hóa** (`Stage 1` trẻ trung 32px ➔ `Stage 2` cân đối 48px ➔ `Stage 3` trưởng thành 64px, kế thừa DNA từ `BaseForm`). |
| **6** | **Biome (`VocabularySetTheme`) + Bối cảnh Bộ từ** | **Đạo cụ & khí chất vùng đất** (tự gợi ý Biome bản địa từ `ThemePetTypePolicy`, VD: `DailyLife / Hearthlane` ➔ tách sứ, đồng hồ bỏ túi, vải lanh ấm). |
| **7** | **Grimoire Art Lock** | Khóa góc nhìn 3/4 hướng trái nhẹ, sáng trên-trái, viền tối có sắc độ, nền `#FF00FF` cho `tools/pixel-pipeline/process_sprite.py`, 100% Original IP. |

---

## 3. Audio & Voice Bible (Phát âm · SFX · Nhạc nền)

> **Trạng thái:** `Đã chốt (Vòng 3)`

### 3.1. Giọng đọc Từ vựng & Ví dụ (Academic Voice / TTS)
- **Chiến lược sinh 1 lần – Cache vĩnh viễn:** Tự động gọi Cloud TTS (Azure Speech / Google Cloud TTS / OpenAI TTS) **duy nhất 1 lần** tại bước duyệt từ trong `wordsoul-admin`, sau đó lưu vĩnh viễn file `.mp3` lên Cloudinary / Azure Blob (tuyệt đối không gọi TTS runtime khi người dùng đang học).
- **Phạm vi giai đoạn đầu:** Chuẩn hóa **1 giọng Mỹ (en-US)** rõ, tự nhiên cho cả từ đơn và câu ví dụ; kiến trúc lưu hỗ trợ mở rộng thêm giọng Anh (en-GB) về sau.
- **Cơ chế Ghi đè Thủ công (Manual Override):** Trên `wordsoul-admin` luôn có nút upload file `.mp3` thay thế cho các từ chuyên ngành, tên riêng hoặc từ mà TTS đọc chưa tự nhiên.

### 3.2. Bộ Hiệu ứng Âm thanh Cốt lõi (Core SFX Kit — ~18 âm)
- **Chất âm chủ đạo:** **Modern UI Acoustic / Tự nhiên, ấm áp & nhẹ nhàng** (không dùng bleep/chiptune retro để tránh gây mệt tai khi học 15–30 phút liên tục, đồng thời hài hòa với chất liệu bàn gỗ & giấy vellum của Grimoire).
- **Nguồn tài sản:** 1–2 gói SFX UI Acoustic / Organic bản quyền thương mại (itch.io, Kenney, Soniss/Ovani) — ưu tiên định dạng `.ogg` / `.mp3` siêu nhẹ (`< 50KB/file`), chuẩn hóa âm lượng thống nhất (`-14 LUFS` / peak nhẹ).
- **Mẹo giảm số file:** Âm trả lời đúng dùng **1 file chuông/marimba gốc duy nhất**, kết hợp Web Audio API tăng nhẹ `playbackRate` (`1.0 ➔ 1.05 ➔ 1.10 ➔ 1.15...`) theo chuỗi Combo.

| Nhóm | Mã file chuẩn (`sfx_*.ogg`) | Sự kiện kích hoạt | Gợi ý chất âm Acoustic |
| :--- | :--- | :--- | :--- |
| **Grimoire UI** | `sfx_book_open` | Mở chốt đồng bìa sách (Lớp 0 ➔ 1) | Tiếng chốt kim loại nhẹ + giấy mở |
| | `sfx_book_page_flip` | Chuyển Chương I–V / lật Folio A⇄B | Tiếng lật trang giấy dày êm |
| | `sfx_ui_tap` | Bấm nút `SoulButton` / chọn thẻ | Tiếng gõ gỗ/nhấn cơ mềm |
| | `sfx_ui_tab` | Đổi tab / mở drawer thông báo | Tiếng gạt giấy nhỏ, gọn |
| **Learning** | `sfx_learn_correct` | Trả lời đúng *(tăng pitch theo Combo)* | Chuông gỗ/marimba ấm, trong |
| | `sfx_learn_wrong` | Trả lời sai *(nhẹ, không gây áp lực)* | Tiếng gỗ trầm ngắn, êm |
| | `sfx_learn_nearmiss` | Trả lời gần đúng (`NearMiss` retry) | Hai nốt gõ nhẹ mang tính gợi mở |
| | `sfx_learn_bonus` | Đúng câu `BonusChallenge` | Hợp âm đàn dây/chuông sáng ngắn |
| | `sfx_learn_complete` | Hoàn thành phiên học / ôn tập | Đoạn hợp âm acoustic 2–3 giây ấm áp |
| **Gamification** | `sfx_xp_tick` | Cộng XP / nạp thanh EXP | Tiếng hạt gỗ/giọt nước giòn nhẹ |
| | `sfx_level_up` | Lên cấp Người chơi / Soulkin | Hợp âm vươn lên rạng rỡ |
| | `sfx_pact_success` | Ký khế ước Soulkin thành công | Tiếng đóng dấu sáp + hợp âm cộng hưởng |
| | `sfx_pact_miss` | Chưa đủ duyên ký khế ước | Tiếng gió nhẹ / trang giấy khép lại |
| | `sfx_evolve` | Soulkin tiến hóa | Âm cộng hưởng tăng dần + hợp âm mở |
| | `sfx_berry_feed` | Cho Soulkin ăn Berry / nhận quà | Tiếng giòn vui tai, thân thiện |
| **Đấu trường** | `sfx_battle_start` | Bắt đầu khảo hạch Thủ Hộ Vùng / PvP | Tiếng trống trầm + chuông đồng ngắn |
| | `sfx_battle_hit` | Gây sát thương / trả lời đúng trong trận | Tiếng chạm mạnh gọn, sắc nét |
| | `sfx_seal_unlock` | Nhận Ấn Ký Thủ Hộ Vùng / Achievement | Tiếng dấu sáp dập + hợp âm trang trọng |

### 3.3. Nhạc nền (BGM) & Quy tắc Âm lượng
- **Phạm vi tối giản (3 bản royalty-free):**
  1. `bgm_grimoire_sanctuary.ogg` *(1–2 phút, loop mượt)*: Acoustic / piano / đàn dây ấm áp nhẹ nhàng cho Lớp 1 (Sanctuary, Bản đồ, Vocadex).
  2. `bgm_trial_arena.ogg` *(1–2 phút, loop mượt)*: Nhịp dồn dập tinh tế (orchestral/percussion nhẹ, không chói gắt) cho Đấu trường & Khảo hạch Thủ Hộ Vùng.
  3. `bgm_pact_victory.ogg` *(jingle 3–5 giây, không loop)*: Phát khi vượt qua Thủ Hộ Vùng hoặc ký khế ước Soulkin hiếm.
- **Quy tắc Bảo vệ Trải nghiệm Học tiếng Anh (Bắt buộc):**
  - Tự động **tắt (mute) hoặc hạ sâu xuống `<= 10%` (auto-ducking)** ngay khi người dùng vào `LearningSession` và `Pronunciation` để tuyệt đối không át giọng đọc từ vựng hay mic luyện phát âm.
  - Có nút bật/tắt âm thanh nhanh trên `DeskCornerBar`, tách 2 thanh trượt riêng trong Cài đặt: **Giọng đọc từ vựng** (luôn ưu tiên cao nhất) và **Nhạc nền & Hiệu ứng**.

---

## 4. Lộ trình Sản xuất Solo & Vertical Slice (Vùng 1)

> **Trạng thái:** `Đã chốt (Vòng 4)`

### 4.1. Phạm vi Vertical Slice Đầu tiên — Biome Mẫu `DailyLife`
Mục tiêu là hoàn thiện trọn vẹn **100% một lát cắt dọc end-to-end** để kiểm chứng toàn bộ dây chuyền sản xuất (Lore ➔ Pixel Art ➔ TTS/SFX/BGM ➔ `wordsoul-admin` ➔ Runtime) trước khi nhân bản sang các Biome tiếp theo (`Nature`, `Food`, `Weather`…):

- **Bản đồ Lục địa (`WorldMap`):** 1 artwork Pixel Art trung tâm chia sẵn các vùng Biome (mở tự do, không phủ mây mờ); các vùng chưa mở khảo hạch vẫn học được từ vựng, hiển thị nhẹ trạng thái Thủ Hộ Vùng sắp ra mắt (`IsActive = false`).
- **Bộ từ vựng (`VocabularySet` thuộc `DailyLife`):** **3–5 bộ từ** (~100 từ cốt lõi A1–A2), đủ TTS `en-US` cache sẵn và ảnh minh họa cho các từ cụ thể.
- **Soulkin:**
  - **1 Soulkin Đồng hành Đầu tiên (First Companion / Guide):** Có cốt truyện gặp gỡ & ký khế ước mở đầu, hỗ trợ **2-frame Idle** và chuỗi thoại hướng dẫn thay thế `Prof. Lexi`.
  - **6–8 Soulkin bản địa `DailyLife`** (đủ các bậc `Common` ➔ `Rare` và ít nhất 1 chuỗi tiến hóa 2–3 cấp + 1 biến thể `OwnedPetVariant` bằng palette swap).
- **Thủ Hộ Vùng (`Realm Warden` của `DailyLife`):** 1 chân dung `64×64`, 1 Ấn Ký (`seal_dailylife.png`), 3 câu thoại (Khảo hạch / Vượt qua / Chưa đạt), đội hình 3 Soulkin, khảo hạch bằng chính các từ `DailyLife` người học đã học.
- **Âm thanh:** Đủ trọn bộ **18 Core SFX** (Modern UI Acoustic) + **3 bản BGM** có auto-ducking/mute trong `LearningSession` & `Pronunciation`.

### 4.2. Asset Readiness Matrix (Quản lý trực tiếp trên `wordsoul-admin`)
Thay vì theo dõi rời rạc trên Excel/Notion, mỗi đơn vị nội dung (`Soulkin`, `VocabularySet`, `Realm Warden`) được kiểm soát trạng thái trực tiếp trên `wordsoul-admin` qua **4 cột sẵn sàng (Asset Readiness)**:

- [ ] **Data:** Đủ trường dữ liệu & cân bằng chỉ số (`CEFR`, `Rarity`, `DropRate`, `UnlockCriteria`, `IsActive`).
- [ ] **Lore (`VI` + `EN`):** Đủ mô tả/thoại theo schema mục 1.3, đúng văn phong bình tĩnh/trực diện, không sáo rỗng.
- [ ] **Visual:** Đúng sàn kích thước (`32/48/64px`), ép đúng bảng màu khóa, đúng quy ước đặt tên, `ImageRightsCleared = true`.
- [ ] **Audio:** Đủ file TTS `en-US` đã cache (hoặc file ghi đè thủ công) cho từ vựng; SFX/BGM gắn đúng sự kiện.

### 4.3. Nhịp Vận hành Solo Dev (Role Batching)
- **Chu kỳ theo tuần (tránh chuyển ngữ cảnh Code ⇄ Art trong cùng một buổi):**
  - **3–4 ngày Code:** Tập trung kỹ thuật trên API, App, Mobile, Admin.
  - **1 ngày Content & Asset Day:** Chuyên chạy batch sản xuất nội dung — sinh Lore theo prompt, sinh ảnh AI + chạy script hậu kỳ pixel, lọc âm thanh, và duyệt/publish hàng loạt trên `wordsoul-admin`.
- **Trình tự mở rộng sau Vertical Slice `DailyLife`:** Nhân bản đúng dây chuyền sang 3 Biome còn lại của nhóm Basic (`Nature`, `Food`, `Weather`), sau đó mở rộng dần theo nhu cầu người học thực tế (nhóm Intermediate ➔ Advanced).

---

## 5. Nhật ký Quyết định Nội dung (Brainstorm Log)

| Ngày | Vòng | Quyết định chính |
| :--- | :--- | :--- |
| `2026-12-03` | Khởi tạo | Tạo khung `CONTENT_BIBLE.md` đồng bộ với `UI_GRIMOIRE_SYSTEM.md`, `LEARNING_GAMIFICATION.md` và Domain entities hiện có. |
| `2026-12-03` | Vòng 1A | Chốt thế giới song song có bản đồ, Grimoire biến hình (Desktop/Mobile), cơ chế ký khế ước triệu hồi, cốt truyện mở không hồi kết; quyết định thiết kế lại hướng dẫn viên (thay `Prof. Lexi`) và tái định danh `GymLeader`. |
| `2026-12-03` | Vòng 1B | Chốt bản đồ Lục địa chia Biomes cố định theo `VocabularySetTheme` (mở tự do, không tuyến tính, không phủ mây); Thủ Lĩnh khu vực 1:1 theo Biome là người từng ký khế ước và khảo hạch bằng chính từ vựng người học đã học trong Theme. |
| `2026-12-03` | Vòng 1C | Chốt mở đầu gặp & ký khế ước sinh vật đầu tiên làm Guide (bỏ chọn 1/3 starter & `Prof. Lexi`); để dành Hội Quán cho tính năng tổ đội nhóm; chốt danh xưng `Thủ Hộ Vùng` / `Realm Warden`. |
| `2026-12-03` | Vòng 2 | Chốt tên loài sinh vật `Soulkin` (100% Original IP); chốt pipeline AI + script hậu kỳ pixel (grid `32/48/64px`, bảng màu khóa); chốt 1 sprite tĩnh + code animation (2-frame cho Guide/Legendary); chốt WorldMap 1 artwork + overlay & chỉ sinh ảnh từ vựng cho từ cụ thể. |
| `2026-12-03` | Vòng 3 | Chốt Cloud TTS sinh 1 lần cache vĩnh viễn (US trước + manual override); chốt bộ 18 Core SFX chất âm Modern UI Acoustic (không retro để tránh mệt tai khi học lâu); chốt 3 bản BGM + auto-mute/ducking khi học & phát âm. |
| `2026-12-03` | Vòng 4 | Chốt Vertical Slice đầu tiên tập trung 100% vào Biome mẫu `DailyLife` (3–5 set ~100 từ, 1 Soulkin Guide + 6–8 Soulkin bản địa, 1 Thủ Hộ Vùng, đủ 18 SFX + 3 BGM); quản lý Asset Readiness 4 cột trên `wordsoul-admin`; nhịp vận hành Role Batching (3–4 ngày Code / 1 ngày Content). |

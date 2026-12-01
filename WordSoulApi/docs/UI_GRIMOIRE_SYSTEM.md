# Tài liệu Tổng hợp Thiết kế UI Hệ thống WordSoul

Tài liệu hợp nhất toàn bộ kiến trúc giao diện, hệ thống Design Tokens, vật liệu Grimoire Book OS, cấu trúc Responsive Mobile (Pocket Grimoire), thư viện Component/Pixel Icons, quy chuẩn văn phong và ranh giới giữa các ứng dụng khách trong hệ sinh thái **WordSoul**.

---

## 1. Phạm vi & Ranh giới Giao diện Toàn Hệ thống

Hệ sinh thái WordSoul gồm 3 ứng dụng giao diện người dùng phục vụ 3 mục đích khác nhau:

| Ứng dụng | Tech Stack | Phong cách & Triết lý UI | Nguồn mã chính |
| :--- | :--- | :--- | :--- |
| **`wordsoul-app`** *(Web người học — Trọng tâm)* | React 19, TypeScript 5.8, Vite 7, Tailwind CSS v4, Framer Motion, i18next | **Grimoire Book OS** (Desktop 2 trang mở rộng / Mobile Pocket Grimoire) + **16-bit Pixel Art** không dùng emoji hệ thống, dual-theme *Daylight Parchment / Midnight Grimoire*. | `wordsoul-app/src/styles/`, `src/shared/components/` |
| **`wordsoul-admin`** *(Cổng vận hành)* | Next.js 16, React 19, Ant Design 6, Tailwind v4, Recharts | **Clean Operational Dashboard**: ưu tiên năng suất nhập liệu, duyệt bộ từ, quản lý Pet/Settings và biểu đồ vận hành. Không áp dụng lớp vỏ Grimoire. | `wordsoul-admin/src/app/` |
| **`wordsoul-mobile`** *(Ứng dụng Native)* | Expo SDK 56, React Native 0.85, React Navigation 7, NativeWind, Reanimated 4 | **Mobile-First Companion**: đồng bộ bảng màu, token và mô hình Pocket Grimoire / Bottom Tabs với Web người học. | `wordsoul-mobile/` |

---

## 2. Kiến trúc Không gian 3 Lớp (`wordsoul-app`)

Toàn bộ route trong `wordsoul-app/src/app/router.tsx` được tổ chức theo 3 lớp không gian (Spatial Layers) dựa trên ẩn dụ vật lý của cuốn sổ thực địa đặt trên mặt bàn gỗ:

```mermaid
flowchart LR
    L0["Lớp 0: Bàn học & Bìa Sổ Đóng\n/ · /login · /register · Onboarding"] -->|"Mở chốt đồng"| L1["Lớp 1: Bên trong Sổ (Book OS)\nBookShellLayout (Chương I–V + Phụ lục)"]
    L1 <-->|"Rời bàn ra thực địa / Sàn đấu"| L2["Lớp 2: Không gian Tập trung Toàn màn hình\nLearningSession · Pronunciation · BattleArena · PvP"]
```

| Lớp | Tuyến đường (Routes) | Hành vi Bố cục & Ngôn ngữ Thị giác |
| :--- | :--- | :--- |
| **Lớp 0: Bìa Sổ & Cổng vào** | `/`, `/login`, `/register`, `/auth/callback` | • Landing `/` giới thiệu thế giới và bộ từ trên nền bàn gỗ `.desk-bg`.<br>• `/login` và `/register` hiển thị hình tượng **Bìa Sổ đóng kín** (`SealedBookAuthShell`) có khung Nameplate ở giữa.<br>• `OnboardingFlow` sử dụng khung hội thoại Double-Ink với `Prof. Lexi`. |
| **Lớp 1: Bên trong Sổ (Book OS)** | Bọc trong `BookShellLayout`: `/home`, `/journal`, `/vocabularySet`, `/pets/:id?`, `/gym`, `/pvp`, `/community` và các Phụ lục (`/vocabularySet/:id`, `/vocabulary-sets/create`, `/profile`, `/pronunciation`, `/gym/:gymId`, ...) | • Khóa chặt khung nhìn `fixed inset-0 h-[100dvh]`, **không Header/Footer web**, **không cuộn trang tổng**.<br>• Desktop (`>= 768px`): **Cặp trang đôi (2-Page Spread)** kiểu Master–Detail chia 5 Chương.<br>• Mobile (`< 768px`): Gập thành **Pocket Grimoire** (1 Folio đơn, vuốt ngang & góc gập giấy).<br>• Màn hình phụ nhiều cột dùng `AppendixPageFrame` (tờ phụ lục toàn khổ sách kèm nút quay lại chương). |
| **Lớp 2: Không gian Hành động Sâu** | `/learningSession/:id`, `/pronunciation/session`, `/arena/:sessionId`, `/pvp/arena/:sessionId` (+ màn hình Result) | • Thoát khung viền sách để bung toàn màn hình tập trung tuyệt đối.<br>• Phiên học & phát âm: thẻ từ tương phản cao trên `.desk-bg`.<br>• Đấu trường: sân khấu pixel retro với góc vuông sắc cạnh (đã loại bỏ `rounded` lạc điệu) và hộp câu hỏi Double-Ink. |

---

## 3. Cấu trúc 5 Chương Sách & Quy chuẩn Mở rộng

Nội dung chính trong `BookShellLayout` (`bookChapters.ts`) được chia cố định **5 Chương** để giữ trí nhớ cơ bắp (*muscle memory*) và tránh tình trạng "tab lồng tab":

| Chương | Route chính | Màu nhấn | Trang Trái (Folio A) | Trang Phải (Folio B) |
| :--- | :--- | :--- | :--- | :--- |
| **I. Trạm chính** (`station`) | `/home` | `--ws-amber` | Sanctuary Ngày/Đêm, Pet đồng hành, EXP bar, tóm tắt hồ sơ | Bàn Ôn tập Hôm nay: từ đến hạn, mẫu từ chờ, 1 nút CTA Amber duy nhất |
| **II. Nhật ký học** (`journal`) | `/journal` | `--ws-soul` | Thống kê SM-2 SRS, biểu đồ tuần, lối vào phòng luyện phát âm | Từ dễ nhầm (`StruggleWordsBox`) & Nhiệm vụ ngày (`QuestList`) |
| **III. Cổ thư & Bản đồ** (`atlas`) | `/vocabularySet` | `--ws-emerald` | Bản đồ Thế giới tương tác (`WorldMap`) | Thư viện Bộ từ vựng tự động lọc theo vùng chọn ở trang trái |
| **IV. Sinh vật** (`vocadex`) | `/pets/:id?` | `--ws-legendary` | Lưới sưu tầm Vocadex: tìm kiếm, lọc sở hữu/hệ/độ hiếm | Hồ sơ Chi tiết (`PetDetailPanel`): cho ăn Berry, chỉ số, đặt đồng hành (giữ vị trí cuộn) |
| **V. Đấu trường & Xã hội** (`arena`) | `/gym`, `/pvp`, `/community` | `--ws-crimson` | Bản đồ Gym & Hộp huy hiệu (`GymMap`) | Sảnh PvP 1v1 & Bảng xếp hạng / Cộng đồng |

### Quy tắc mở rộng (Scalability Rules)
- **Không vượt quá 5–6 tai bookmark** ở cạnh phải Desktop / cạnh đáy Mobile.
- Tính năng mới gắn vào đúng chương chủ quản (ví dụ: *Đội hình & Túi đồ* ➔ Chương IV; *Thành tựu* ➔ Chương II; *Nhóm học tập* ➔ Chương V) thông qua phân trang phụ trong Folio B hoặc mở `AppendixPageFrame`.

---

## 4. Hệ thống Vật liệu & Design Tokens (`tokens.css` · `book.css`)

### 4.1. Bảng màu Kép (Dual-Theme Material Tokens)

| Nhóm Token | Biến CSS | Light: *Daylight Parchment* | Dark: *Midnight Grimoire* | Vai trò |
| :--- | :--- | :--- | :--- | :--- |
| **Đơn vị Pixel** | `--px` | `2px` | `2px` | Lưới pixel chuẩn toàn cục (`image-rendering: pixelated`) |
| **Mặt bàn gỗ** | `--ws-desk` / `--ws-desk-grain` | `#c8b99f` / `rgba(64,42,20,0.15)` | `#070b16` / `rgba(30,41,59,0.4)` | Nền mặt bàn ván gỗ sồi học giả (Desktop & Lớp 0/2) |
| **Bìa da cổ** | `--ws-cover` / `--ws-cover-edge` | `#442516` / `#231209` | `#121829` / `#060911` | Bìa cứng bọc da dập nổi + rãnh chỉ vàng |
| **Giấy Vellum** | `--ws-paper` / `--ws-paper-alt` / `--ws-paper-back` | `#fbf7ed` / `#f3ecda` / `#ede2cb` | `#101729` / `#162038` / `#17213b` | Bề mặt trang sách, thẻ nổi, lớp nền thụt |
| **Xấp giấy mép** | `--ws-paper-stack` | `#dfd1b5` | `#1e2a48` | Lớp giấy xếp dày động theo vị trí Chương I–V |
| **Mực & Viền** | `--ws-ink` / `--ws-ink-muted` / `--ws-border` | `#1e232c` / `#5a534a` / `#2c231b` | `#f3ead8` / `#9aa7bd` / `#3a4a6b` | Chữ chính, chữ phụ, khung viền Double-Ink |
| **Màu Ngữ nghĩa** | `--ws-brass` · `--ws-amber` · `--ws-soul` · `--ws-emerald` · `--ws-crimson` · `--ws-legendary` | `#b45309` · `#f59e0b` · `#0e7490` · `#047857` · `#b91c1c` · `#7e22ce` | `#fbbf24` · `#f59e0b` · `#22d3ee` · `#34d399` · `#f87171` · `#c084fc` | Nhấn đồng thau, CTA chính, liên kết, đúng/thành công, nguy hiểm/sai, hiếm |

### 4.2. Chi tiết Chế tác Vật lý (Crafted Book Shell — FND-011)
- **Mặt bàn gỗ sồi (`.desk-bg`)**: Kết hợp 3 lớp CSS thuần (quầng sáng đèn dầu `radial-gradient` + vi hạt sớ gỗ 8px + ván gỗ sồi ghép bản 56px có rãnh chìm & gờ sáng), loại bỏ hoàn toàn lưới ô vuông kỹ thuật số (tránh AI tell `L10`).
- **Thước kẻ đồng (`.desk-ruler`)**: Thanh thước đồng thau có vạch chia pixel phân tách `DeskCornerBar` với cuốn sách.
- **Bìa sách da cổ (`.book-cover`)**: Viền 4px bevel, rãnh chìm dập nhiệt (`inset 0 0 0 6px`), đường chỉ khâu vàng đứt nét (`::before`), 4 góc bọc đồng chạm rỗng 16-bit (`PixelBookClasp`).
- **Gáy sách & Dải lụa**: Gáy khâu chỉ dọc chính giữa kèm **4 gờ da lồi** (`.spine-raised-band`) và **ruy-băng lụa đỏ thêu chỉ vàng dài 160px** vát đuôi cá.
- **Bề mặt trang giấy (`.page-left`, `.page-right`)**: Loại bỏ dot-matrix; dùng hiệu ứng ố màu trà quanh mép (`inset 0 0 28px -6px rgba(120, 96, 68, 0.12)`), bóng gáy cong sâu và 4 họa tiết góc trang `PixelPageCorner` 14×14px.
- **Xấp giấy động & Lật lá 3D**: Độ dày `.paper-stack-left` tăng dần và `.paper-stack-right` giảm dần theo chỉ số Chương (`2 + (index - 1) * 4 px`); hiệu ứng lật lá 3D 2 mặt (`.flip-leaf-3d`, `420ms`) chạy trên lớp `pointer-events-none` không chặn thao tác bấm.
- **Tai Bookmark (`.thumb-tab`)**: Vát góc 45° bằng `clip-path`, gắn đinh tán đồng, nhô ra `6px` khi active.

### 4.3. Hệ thống Chữ viết (Typography — Đầy đủ Tiếng Việt)
Định nghĩa trong `tokens.css` & `index.css`:
1. **`--font-pixel`** (`Chakra Petch`, fallback `Noto Sans`): Tiêu đề Chương, tên Pet, tiêu đề thẻ, nút bấm chính.
2. **`--font-bitmap`** (`Silkscreen`, fallback `Chakra Petch`): Nhãn ngắn tiếng Anh/số La Mã (`FOLIO 1 · A`, `I..V`, badge cấp độ, `VI/EN`).
3. **`--font-sans`** (`Noto Sans`): Nghĩa từ vựng tiếng Việt, câu ví dụ, mô tả dài — đảm bảo dễ đọc ở cỡ nhỏ.
4. **`--font-mono`** (`JetBrains Mono`): Phiên âm IPA, số liệu XP/HP, tỷ lệ phần trăm, mã phòng PvP.

---

## 5. Thiết kế Responsive Mobile: Pocket Grimoire (FND-012)

Trên màn hình `< 768px`, cuốn đại từ điển chuyển sang hình thái **Sổ tay Thực địa Bỏ túi (Pocket Grimoire)** với trải nghiệm khóa khung giống Native App:

1. **Khóa khung nhìn & Chống cuộn tổng (Zero Outer Scroll)**:
   - `index.html`: `viewport-fit=cover`, `maximum-scale=1.0, user-scalable=no`, `apple-mobile-web-app-capable`.
   - `index.css` & `BookShellLayout`: `html, body, #root` khóa `height: 100dvh; overflow: hidden; overscroll-behavior: none;`, lớp bọc chính `fixed inset-0`.
   - Cuộn cục bộ trong trang giấy (`.book-scroll`) dùng `overscroll-behavior-y: contain` để không kéo lan ra ngoài trình duyệt.
   - Tự động tôn trọng vùng an toàn thiết bị: `env(safe-area-inset-top)` trên `DeskCornerBar` và `env(safe-area-inset-bottom)` dưới thanh chương đáy.
2. **Tối ưu diện tích nội dung**:
   - Ẩn `paper-stack-left/right`, gáy sách giữa và ruy-băng dọc.
   - Thu gọn `PixelBookClasp` xuống `16×16px` ốp sát mép ngoài.
3. **Trang đơn (Single Folio) & Bóng gáy động**:
   - Thanh chọn Folio trên đầu trang (`A` / `B`) dạng thẻ giấy da có đinh tán.
   - Xem Folio A: đổ bóng gáy sang mép phải; xem Folio B: đổ bóng gáy sang mép trái.
4. **Cử chỉ Lật trang**:
   - **Touch Swipe ngang** (`BookSpread.tsx`, ngưỡng `|dx| > 42px`) để lật Folio A ⇄ B.
   - **Góc gập giấy tương tác** (`.curl-corner-right` ở Folio A, `.curl-corner-left` ở Folio B).
5. **5 Thẻ kẹp chương dưới đáy (`.mobile-chapter-tab`)**:
   - Vát góc pixel phía trên, chương đang chọn nhô cao `-4px`, hiển thị số La Mã, icon pixel, đinh tán và đường nhấn màu chương.

---

## 6. Thư viện Component & Pixel Icons (`src/shared/components/`)

### 6.1. `book-shell/` (Khung Sổ)
- `BookShellLayout.tsx`: Khung persistent 3D, desktop rail 5 chương, mobile bottom ribbons, 4 clasps, gáy sách & lật trang.
- `BookSpread.tsx`: Cặp trang đôi Master–Detail (Desktop) / Single Folio + Swipe + Dog-ear (Mobile).
- `DeskCornerBar.tsx`: Tiện ích góc bàn (Logo, đường dẫn chương, thông báo drawer, đổi theme Ngày/Đêm, `LanguageSwitcher`, hồ sơ, đăng xuất).
- `AppendixPageFrame.tsx`: Khung trang phụ lục toàn khổ với nút quay lại chương chủ quản.

### 6.2. `soul-ui/` (Primitives Tái sử dụng)
- `SoulButton`: 4 biến thể (`amber`, `soul`, `ghost`, `danger`), 3 cỡ (`sm`, `md`, `lg`, tối thiểu `44px` chuẩn touch target), trạng thái `isLoading` pixel 3 chấm.
- `SoulCard`: 3 bề mặt (`raised`, `flat`, `sunken`), tùy chọn viền bậc thang `notched` (`.pixel-notched`), khe `title/subtitle/action/footer`.
- `SoulBadge`: 11 biến thể ngữ nghĩa (`b1`, `b2`, `c1`, `easy`, `medium`, `hard`, `streak`, `struggle`, `success`, `soul`, `legendary`), tự đính kèm Pixel Icon.
- `SoulProgressBar`: 3 loại thanh bình pixel (`.pixel-bar-track` chia vạch 10%, chuyển động `steps(10, end)`): `hp`, `mana`, `exp`.
- `SoulTabs`: Thanh tab nội bộ sắc cạnh chuẩn mực giấy da.

### 6.3. `pixel-icons/PixelIcons.tsx` (39 Icon & Hoa văn SVG 16-bit)
- **Nguyên tắc bắt buộc (FND-010):** **0% emoji hệ thống** trong toàn bộ giao diện người học (`GymMap`, `GymDetail`, `PronunciationPetSelect`, `SoulBadge`... đều dùng SVG `shapeRendering="crispEdges"`).
- **Nhóm điều hướng & tiện ích:** `PixelBookIcon`, `PixelMoonIcon`, `PixelSunIcon`, `PixelBellIcon`, `PixelGlobeIcon`, `PixelUserIcon`, `PixelCloseBookIcon`, `PixelCompassIcon`, `PixelQuillIcon`, `PixelCreatureIcon`, `PixelSwordIcon`, `PixelArrowIcon`, `PixelSearchIcon`, `PixelPlusIcon`, `PixelCloseIcon`, `PixelRefreshIcon`.
- **Nhóm học tập & game:** `PixelFlameIcon`, `PixelStarIcon`, `PixelShieldIcon`, `PixelCheckIcon`, `PixelAlertIcon`, `PixelLockIcon`, `PixelTrophyIcon`, `PixelMicIcon`, `PixelHeartIcon`, `PixelBoltIcon`, `PixelScrollIcon`, `PixelClockIcon`, `PixelWaxSealIcon`, `PixelMedalIcon`, `PixelCrownIcon`, `PixelCrossedSwordsIcon`, `PixelSparkleIcon`, `PixelPawIcon`, `PixelAntennaIcon`.
- **Nhóm đồ họa động & chế tác sách:** `PixelElementIcon` (hệ nguyên tố), `PixelGymBadgeIcon` (huy hiệu phòng Gym), `PixelBookClasp` (góc bọc đồng 28×28), `PixelPageCorner` (hoa văn góc trang 14×14).

---

## 7. Quy chuẩn Mỹ thuật, Văn phong & Đa ngôn ngữ (Anti-AI-Slop & i18n)

1. **Kỷ luật thẩm mỹ (kết hợp `pixel-art-css` + `pixel-art-studio` + `avoid-ai-design`):**
   - Toàn bộ khung viền sắc nét (`border-radius: 0`), dùng bóng đổ bậc thang và bevel 2px.
   - Không dùng nền lưới kỹ thuật số mờ ảo, không dùng màu neon tím/xanh chói lạc tông, không dùng emoji hệ thống thay cho icon.
   - Sàn kích thước Sprite Pet (GDD v3): Cấp 1 tối thiểu `32×32px`, Cấp 2 `48×48px`, Cấp 3 / Boss `64×64px` (chỉ dùng `16×16px` cho UI icons).
2. **Quy chuẩn Văn phong (Anti-Cheesy Copywriting):**
   - Ngắn gọn, trực diện, bình tĩnh; tránh văn phong giả tưởng sáo rỗng, tránh lạm dụng dấu `!` hay mũi tên ASCII `➝`.
   - 100% văn bản tĩnh quản lý qua `wordsoul-app/src/i18n/locales/{vi,en}/` với đúng 10 namespaces đồng bộ: `auth`, `common`, `community`, `dashboard`, `gym`, `header`, `learning`, `pets`, `pvp`, `vocabulary`.
3. **Khả năng truy cập (Accessibility) & Hiệu năng:**
   - Focus ring rõ ràng (`.pixel-focusable:focus-visible`, `outline: 2px solid var(--ws-focus-ring)`).
   - Nút tương tác tối thiểu `44px` chiều cao.
   - Tôn trọng `@media (prefers-reduced-motion: reduce)`: tắt tự động toàn bộ hiệu ứng lật lá 3D, nảy nút và hoạt ảnh nổi (`sprite-bob`).

---

## 8. Hạng mục Hoàn thiện & Lưu ý Kiểm thử Thực tế

Các hạng mục đã hoàn tất (`FND-004`, `FND-005`, `FND-010`, `FND-011`, `FND-012`) đều vượt qua `vitest` (39/39) và `tsc -b && vite build`. Các điểm kỹ thuật cần lưu ý trong đợt nâng cấp tiếp theo:

1. **Vùng an toàn cử chỉ Mobile (Safe-Zone Swipe):** Giới hạn lắng nghe vuốt lật Folio trong `BookSpread.tsx` bỏ qua vùng mép `0–30px` trái/phải để không xung đột với cử chỉ Back hệ thống của iOS Safari và Android.
2. **Kiểm thử trên thiết bị thật (iOS Safari):** Xác minh trực tiếp hành vi `100dvh` và `overscroll-behavior` trên Safari iOS (nơi bounce vật lý vẫn có thể xảy ra ở thanh công cụ hệ thống).
3. **Chế độ Fast Mode & Kiểm tra tương phản:** Bổ sung tùy chọn tắt nhanh hoạt ảnh mở/lật sách cho người học lâu năm và kiểm tra độ tương phản chữ WCAG AA trên nền giấy vellum ở cả hai chế độ Ngày/Đêm.
4. **Dọn dẹp nốt các cảnh báo `avoid-ai-design` mức P1/P2** còn lại ở một số màn hình nội bộ (`PvpLobby`, `LearningSession`, `DesignSystemShowcase` — vốn chỉ tải ở môi trường `DEV`).

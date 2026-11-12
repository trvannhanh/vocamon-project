# Kiến trúc Giao diện & Mạch Trải Nghiệm "Grimoire Book OS"

Tài liệu lưu giữ chuẩn thiết kế giao diện, mạch cốt truyện tương tác, hệ điều hướng, mô hình mở rộng tính năng và quy chuẩn văn phong cho ứng dụng Web học từ vựng **`wordsoul-app`**.

---

## 1. Cốt truyện Hệ thống & Mạch Chuyển Cảnh (Diegetic World Loop)

WordSoul theo nguyên tắc **"Show, don't preach"** (kể chuyện bằng luồng chuyển cảnh và vật phẩm giao diện, không dùng văn phong giả tưởng sến sẩm).

- **Bối cảnh:** Thế giới WordSoul gồm nhiều vùng đất chủ đề ngôn ngữ (*Làng Khởi Đầu, Rừng Xanh, Thành Phố Điện, Tháp Tri Thức...*). Mỗi vùng có những loài sinh vật (**Vocamon**) sinh sống; người học sử dụng tri thức từ vựng để giao tiếp và thu phục chúng.
- **Tại sao là Cuốn Sổ (Field Atlas)?** Đây là cuốn sổ thực địa cá nhân lưu trữ toàn bộ bản đồ vùng đất đã đi, hồ sơ các loài sinh vật đã bắt, nhật ký trí nhớ SRS và dấu mộc huy hiệu đạt được.

### Luồng chuyển cảnh khép kín từ ngoài vào trong

```mermaid
flowchart LR
    A["1. Trang chủ (/)\nBìa giới thiệu vùng đất"] -->|"Bắt đầu khám phá"| B["2. Thực địa đầu tiên\n(Prologue + TrialQuiz)"]
    B -->|"Thu phục bạn đầu tiên\n(StarterPicker)"| C["3. Trao Sổ Thực Địa\n(Outro nhận sổ)"]
    C -->|"Ghi tên lên bìa"| D["4. Bìa Sổ đóng kín\n(Register / Login)"]
    D -->|"Mở khóa bìa"| E["5. Mở Sổ vào Chương I\n(Book OS 5 Chương)"]
    E <-->|"Bước ra thực địa / Sàn đấu"| F["LearningSession & BattleArena"]
```

1. **Ngoài trang chủ (`/`, `Home.tsx`):** Không gian giới thiệu cho người chưa có tài khoản xem trước thế giới và các chủ đề từ vựng; cung cấp 2 lối vào: *"Ra thực địa ngay"* (người mới) hoặc *"Mở sổ đã có"* (`/login`).
2. **Tiếp xúc thực địa đầu tiên (`OnboardingFlow` -> `TrialQuiz`):**
   - Người hướng dẫn thống nhất một cái tên duy nhất: **`Prof. Lexi`** (bỏ "Giáo sư Oak", bỏ thoại sến).
   - 3 câu hỏi đầu tiên mô phỏng tình huống thực địa: giải đúng từ vựng để kéo thanh tiến độ tiếp cận/thu phục sinh vật đầu tiên.
3. **Chọn bạn đồng hành & Nhận Sổ (`StarterPicker` + Outro):**
   - Chọn 1 trong 3 sinh vật khởi đầu (`Bulbasaur`, `Charmander`, `Squirtle`).
   - Sau khi thu phục xong, người dùng nhận được **Cuốn Sổ Thực Địa** trống bìa và được dẫn tới bước ghi danh lên bìa sổ.
4. **Trang Bìa Sổ đóng kín (`Register.tsx` / `Login.tsx`):**
   - Thay thế form trắng trên nền mây bằng hình ảnh **Cuốn Sổ đóng bìa** đặt trên mặt bàn (`desk-bg`), có khung **Nameplate** ở chính giữa để điền thông tin tài khoản (hoặc đăng nhập Google).
   - Nếu đi từ Onboarding (`onboarding_starter_pet_id`), Nameplate đính kèm huy hiệu/ảnh của sinh vật vừa chọn.
   - Đăng ký/Đăng nhập thành công ➔ chuyển sang `/home`, mở bìa vào bên trong cuốn sổ tại Chương I.
5. **Bên trong Sổ ↔ Bước ra Thực địa / Đấu trường:**
   - Chọn vùng trên Bản đồ & bấm học (`LearningSession`): thoát khung sổ ra thực địa toàn màn hình ➔ tăng `catchRate` bắt Pet ➔ quay về Sổ thấy sinh vật xuất hiện trong Chương IV (Vocadex).
   - Bấm Ôn tập (`Review Session`) hoặc Thách đấu (`BattleArena` / `PvpBattleArena`): mở chế độ tập trung toàn màn hình ➔ hoàn thành xong quay về Sổ thấy cập nhật EXP, Berry, Huy hiệu Gym hoặc điểm AP/ELO.

---

## 2. Kiến trúc Không gian 3 Lớp (Trong Sách & Ngoài Sách)

Toàn hệ thống `wordsoul-app` chia sẻ chung bộ token Ngày/Đêm (**Daylight Parchment / Midnight Grimoire**) nhưng phân tách thành 3 lớp không gian rõ ràng:

| Lớp | Phạm vi màn hình | Bố cục & Ngôn ngữ hình ảnh |
| :--- | :--- | :--- |
| **Lớp 0: Bìa Sổ & Cổng vào** | `Home`, `Login`, `Register`, `OnboardingFlow` | • Landing `/` gọn gàng trên nền bàn học.<br>• Login/Register đóng vai trò Bìa Sổ đóng kín.<br>• Onboarding dùng khung đối thoại Double-Ink đồng nhất. |
| **Lớp 1: Bên trong Sổ (Book OS)** | Persistent `BookShellLayout` bọc các route chính (`/home`, `/vocabularySet`, `/pets`, `/gym`, `/pvp`, `/community`) | • Khung cố định `100dvh`, **không thanh Header web**, **không cuộn trang tổng** (chỉ cuộn nội bộ từng khung danh sách).<br>• Bố cục **Cặp trang đôi (2-Page Spread)** gồm 5 Chương.<br>• Các màn hình phụ nhiều cột (`VocabularySetDetail`, `CreateVocabularySet`, `ProfilePage`) mở như **Tờ phụ lục toàn khổ sách** với nút `"← Quay lại chương"`. |
| **Lớp 2: Không gian Hành động Sâu** | `LearningSession`, `PronunciationSession`, `BattleArena`, `PvpBattleArena` | • Thoát khỏi khung sách để bung toàn màn hình tập trung.<br>• **Học & Phát âm:** Thẻ từ vựng là **phiến giấy/đá độ tương phản cao** trên nền mặt bàn (`desk-bg`).<br>• **Đấu trường:** Giữ sân khấu HG/SS retro, đồng nhất hộp câu hỏi & nút đáp án theo Double-Ink. |

*(Lưu ý: `wordsoul-admin` giữ nguyên giao diện quản trị Ant Design sạch sẽ để tối ưu tác vụ vận hành dữ liệu.)*

---

## 3. Cấu trúc 5 Cặp Trang Đôi & Điều hướng Chuẩn Sách

Thay cho thanh `Header` cũ và tình trạng "tab lồng tab", nội dung bên trong Sổ được thiết kế theo mô hình **Master–Detail trên 2 trang đối diện**:

| Chương (Tai chỉ mục mép phải) | Trang Trái (Chẵn) | Trang Phải (Lẻ) |
| :--- | :--- | :--- |
| **I. Trạm chính** | **Sanctuary Ngày/Đêm:** Pet đồng hành sống động, EXP bar, tóm tắt hồ sơ Trainer | **Bàn Ôn tập Hôm nay:** Số từ đến hạn, mẫu từ chờ, 1 nút CTA Amber duy nhất |
| **II. Nhật ký học** | **Trí nhớ SRS & Phát âm:** Phân tầng SM-2, biểu đồ tuần, lối tắt phòng luyện nói | **Từ dễ nhầm & Nhiệm vụ ngày:** Danh sách từ sai nhiều + tiến độ Daily Quests |
| **III. Cổ thư & Bản đồ** | **Bản đồ Thế giới (`WorldMap`):** 16 vùng chủ đề tương tác | **Thư viện Bộ từ vựng:** Tự động lọc ngay theo vùng vừa chạm ở trang trái |
| **IV. Sinh vật (Vocadex)** | **Lưới sưu tầm Pet (`Pets`):** Tìm kiếm, lọc sở hữu/hệ/độ hiếm | **Hồ sơ Chi tiết (`PetDetail`):** Cho ăn Berry, xem chỉ số, đặt đồng hành (không mất vị trí cuộn) |
| **V. Đấu trường & Xã hội** | **Lộ trình 16 Gym (`GymMap`):** Hộp huy hiệu Johto & Kanto | **Sảnh PvP & Bảng xếp hạng:** Ghép trận 1v1 và thứ hạng XP / AP |

### Quy chuẩn Vật lý & Công thái học Điều hướng
1. **1 Cột Tai Chỉ Mục Cố Định bên mép Phải:** Giữ cố định 5 vị trí từ trên xuống dưới (đảm bảo *muscle memory*, giải phóng hoàn toàn bìa gáy bên trái).
2. **Phụ kiện Góc Bàn (Thay thế tiện ích trên Header):**
   - Góc trên trái: Logo WordSoul + chỉ báo Chương hiện tại.
   - Góc trên phải: Chuông thông báo (drawer nổi), Nút Sáng/Đêm, Ngôn ngữ (`VI`/`EN`), Thoát/Tài khoản.
3. **Độ dày xấp giấy động & Góc lật trang:**
   - Hai mép ngoài hiển thị các lớp giấy xếp chồng; độ dày mép Trái tăng dần và mép Phải giảm dần khi lật từ Chương I sang Chương V.
   - Hai góc dưới cùng có **nếp gấp góc trang** (`←` / `→`) kèm hỗ trợ phím mũi tên bàn phím.
4. **Hiệu ứng lật lá 3D hai mặt không chặn click:**
   - Nội dung mới render ngay lập tức; hiệu ứng lật giấy hai mặt (`preserve-3d` + `backface-visibility`, `~340–420ms`, hỗ trợ riffle nhiều tờ khi nhảy chương) chạy trên lớp phủ `pointer-events-none` và tự tắt khi bật `prefers-reduced-motion`.
5. **Responsive Mobile (`< 768px`):** Tự động gập thành chế độ **1 Trang đơn** với thanh chuyển Chương / Trang gọn nhẹ.

---

## 4. Kiến trúc Mở rộng Tính năng Tương lai (Roadmap Scalability)

Khi triển khai các hạng mục tiếp theo trong [`ROADMAP.md`](./ROADMAP.md) & [`TASKS.md`](./TASKS.md), **tuyệt đối không tăng số tai bookmark ngoài mép phải vượt quá 5–6 mục**. Thay vào đó áp dụng 3 quy tắc chứa:

1. **Gắn đúng Chương chủ quản:**
   - *Túi đồ Vật phẩm (Berry, Đá tiến hóa, Kẹo EXP)* & *Quản lý Đội hình 3 Pet (`PET-205`)* ➔ đặt trong **Chương IV (Sinh vật)**.
   - *Thành tựu tích lũy (`QST-402`)* ➔ đặt trong **Chương II (Nhật ký)**.
   - *Nhóm học tập (`SOC-404`)* ➔ đặt trong **Chương V (Đấu trường & Xã hội)**.
   - *Streak Freeze* ➔ hiển thị cạnh chỉ số Streak ở **Chương I (Trạm chính)**.
2. **Phân trang phụ bên trong Chương (`1/2 ⇄ 2/2`):** Dùng một nút chuyển nhỏ ngay ở đầu/chân Trang Phải (ví dụ trong Chương IV chuyển giữa *Chi tiết Pet* và *Đội hình & Túi đồ*).
3. **Tờ Note kẹp chéo (Desk Overlay Sheet) cho AI (`AI-501`):** Trợ lý Gemini giải thích lỗi sai / sinh câu ví dụ mở dạng tờ ghi chú nổi đặt chéo trên mặt sách, gọi được từ mọi chương (đặc biệt ở *Từ dễ nhầm* và *Chi tiết bộ từ*).

---

## 5. Hệ thống Vật liệu & Bảng màu Kép (Daylight / Midnight)

- **Light Mode — *Daylight Parchment*:** Nền bàn cát ấm (`#d6cbb5`), mặt giấy ngà (`#fbf7ed`), mực xanh than (`#1e232c`), nhấn đồng thau (`#b45309`), Amber CTA (`#f59e0b`), Soul Cyan đậm (`#0e7490`), Ngọc lục bảo (`#047857`). *Tránh nền trắng tinh công nghiệp gây chói mắt.*
- **Dark Mode — *Midnight Grimoire*:** Nền bàn đêm sâu (`#050811`), mặt trang đá phiến (`#101729`), chữ kem ngà (`#f3ead8`), viền xanh xám (`#3a4a6b`), nhấn vàng hổ phách (`#fbbf24`), Soul Cyan (`#22d3ee`).
- **Hình khối & Font:**
  - Viền **Double-Ink** + góc sắc nét pixel (`border-radius: 0` hoặc góc vát `.pixel-notched`), loại bỏ hoàn toàn `rounded-xl` rời rạc cũ.
  - 3 tầng chữ: `Pixelify Sans` (tiêu đề chương, tên Pet, CTA chính) · `Noto Sans` (nghĩa từ, câu ví dụ, mô tả) · `Monospace` (chỉ số XP/AP, cấp độ, số trang Folio, phiên âm IPA).

---

## 6. Quy chuẩn Giọng văn & Chuẩn hóa Văn bản Tĩnh (Anti-Cheesy Copywriting)

1. **Nguyên tắc viết:** Ngắn, trực diện, bình tĩnh và tự nhiên. Không dùng văn phong tiên hiệp/giả tưởng sáo rỗng, không dùng câu dài rườm rà, bỏ dấu chấm than (`!`) và biểu tượng mũi tên ASCII (`➝`) ở các nhãn nút.
2. **Từ điển Thuật ngữ Thống nhất (100% qua `src/i18n/` cho cả `vi` và `en`):**
   - `Bạn đồng hành` / `Thú cưng` / `Vocamon` *(không dùng "Linh thú", "chiến binh")*.
   - `Từ dễ nhầm` *(thay "từ yếu" nếu cần trang nhã, trung tính)*.
   - `Mới` · `Đang học` · `Ghi nhớ` · `Thành thạo` *(không dùng "vẽ biểu đồ não bộ")*.
   - Đồng bộ toàn bộ chuỗi hardcode tiếng Anh đang lẫn ở `Home`, `GymMap`, `Community`, `BattleArena`, `Card` vào `src/i18n/locales/{vi,en}`.
3. **Ví dụ đối chiếu chuẩn hóa:**
   - **Tagline Trang chủ (`Home.tsx`):**
     - *Tránh:* *"Hành trình giải mã những văn tự cổ, giải thoát những sinh vật bí ẩn, xây dựng kiến thức lâu dài."*
     - *Chuẩn:* *"Học từ vựng theo lịch ôn tập thông minh, thu thập thú cưng và thử sức qua các trận đấu kiến thức."*
   - **Onboarding (`OnboardingFlow.tsx`):**
     - *Tránh:* *"Ta là Giáo sư Oak, người đã dành cả đời nghiên cứu các từ ngữ kỳ diệu... Ta thấy ở bạn tiềm năng..."*
     - *Chuẩn:* *"Chào mừng đến khu thực địa đầu tiên. Giải đúng các thẻ từ trước mặt để tiếp cận và chọn người bạn đồng hành đầu tiên của bạn."*
   - **Trạng thái hoàn thành / trống (`dashboard.json`):**
     - *Tránh:* *"Tuyệt vời! Bạn đã trả lời đúng tất cả..."* / *"Khám phá thêm bộ từ mới nhé!"*
     - *Chuẩn:* *"Chưa có từ dễ nhầm. Các từ bạn trả lời sai trong phiên học sẽ xuất hiện tại đây."* / *"Đã hoàn thành lượt ôn hôm nay. Bạn có thể chọn học thêm bộ từ mới."*

---

## 7. Lộ trình Triển khai trên `wordsoul-app` (4 Chặng)

1. **Chặng 1 — Nền tảng Design System & i18n Copy:** Cập nhật Daylight/Midnight tokens (`tokens.css`, `pixel.css`) và chuẩn hóa văn bản tĩnh vào `src/i18n/`.
2. **Chặng 2 — Persistent Book Shell & Luồng Cổng vào:** Xây dựng `BookShellLayout` (lật lá 3D, stack giấy, góc lật, tiện ích góc bàn, Mobile fallback) + chỉnh sửa Bước 1 (`Home` ➔ `OnboardingFlow` ➔ Bìa Sổ `Login`/`Register`).
3. **Chặng 3 — Chuyển đổi 5 Cặp Trang Đôi bên trong Sổ:** Tổ chức lại `UserDashboard`, `SrsStatsDashboard` + `StruggleWordsBox` + `QuestList`, `WorldMap` + `VocabularySet`, `Pets` + `PetDetailPage` (Master–Detail), `GymMap` + `PvpLobby` + `Community`.
4. **Chặng 4 — Đồng bộ Lớp 2 Ngoài Sách:** Thống nhất palette & khung Double-Ink cho `LearningSession`, `PronunciationSession`, `BattleArena`, `VocabularySetDetail`, `ProfilePage`.

# Bộ Dữ Liệu Nạp Nhanh — Vertical Slice 01 (`DailyLife` / Phố Nhịp Sống)

Bộ file JSON chuẩn schema để nạp trực tiếp vào `wordsoul-admin` theo đúng đặc tả [VERTICAL_SLICE_DAILYLIFE.md](../../../docs/VERTICAL_SLICE_DAILYLIFE.md).

## Danh sách file

| Thứ tự | File | Nội dung | Trang nhập trong `wordsoul-admin` |
| :-: | :--- | :--- | :--- |
| 1 | `01_pets_dailylife.json` | **9 Soulkin** (`Quillit` + 8 Soulkin bản địa `DailyLife`, đầy đủ chuỗi tiến hóa `TempKey`/`BaseFormKey`/`NextEvolutionKey`) | `/pets` ➔ **Bulk Import Pets** |
| 2 | `02_vocabulary_sets_dailylife.json` | Metadata 4 Bộ từ vựng `DailyLife` + bảng `DropRate` gợi ý + gợi ý nền Biome 16:9 | `/vocabularies` ➔ **Add Set** (tạo 4 bộ) |
| 3 | `03_words_set1_morning_home.json` | **25 từ A1** — *Nhịp Sáng & Tại Nhà* | `/words` ➔ **Bulk Import Words** |
| 4 | `03_words_set2_neighborhood.json` | **25 từ A1** — *Phố Xá & Di Chuyển Gần* | `/words` ➔ **Bulk Import Words** |
| 5 | `03_words_set3_conversations.json` | **25 từ A1–A2** — *Gặp Gỡ & Trò Chuyện Nhỏ* | `/words` ➔ **Bulk Import Words** |
| 6 | `03_words_set4_errands_time.json` | **25 từ A2** — *Sắp Xếp Thời Gian & Việc Nhà* | `/words` ➔ **Bulk Import Words** |
| 7 | `04_warden_dailylife_alden.json` | **Thủ Hộ Vùng `Alden`** (`Theme = DailyLife`, đội hình 3 Soulkin `Pendulyn`, `Kettlekin`, `Hearthowl`) | `/gyms` ➔ **Bulk Import Gyms** |

---

## Thứ tự thao tác trong `wordsoul-admin`

### Bước 1 — Nạp 9 Soulkin (`Quillit` + 8 Soulkin `DailyLife`)
1. Mở trang `/pets`, bấm **Bulk Import Pets**.
2. Bấm **Upload .json / .csv** và chọn `01_pets_dailylife.json`.
3. Bấm **Dry-Run Validate** để kiểm tra toàn bộ chuỗi tiến hóa (`Mote -> Loomis -> Hearthowl`, `Ticklet -> Pendulyn`, `Teasprout -> Kettlekin`).
4. Khi báo `9 succeeded, 0 failed`, bấm **Import Commit**.
5. *(Ghi chú)*: Tất cả Soulkin được khởi tạo tạm bằng `/assets/pet-default.svg` để qua vòng kiểm duyệt bản quyền (`ImageRightsCleared = true`). Sau đó bạn bấm **Edit** từng Soulkin ➔ **Generate with AI (7-Layer DNA)** hoặc upload ảnh đã qua `tools/pixel-pipeline/process_sprite.py`.

### Bước 2 — Tạo 4 Bộ từ vựng `DailyLife` & Nền Biome 16:9
1. Mở trang `/vocabularies`, tạo lần lượt 4 bộ từ dựa theo `02_vocabulary_sets_dailylife.json`:
   - `Nhịp Sáng & Tại Nhà` (`Theme: DailyLife`, `DifficultyLevel: Easy`)
   - `Phố Xá & Di Chuyển Gần` (`Theme: DailyLife`, `DifficultyLevel: Easy`)
   - `Gặp Gỡ & Trò Chuyện Nhỏ` (`Theme: DailyLife`, `DifficultyLevel: Easy`)
   - `Sắp Xếp Thời Gian & Việc Nhà` (`Theme: DailyLife`, `DifficultyLevel: Medium`)
2. Trong modal tạo/sửa từng bộ từ, dùng nút **Generate Biome Background (16:9)** để sinh nền Phố Nhịp Sống làm background cho phiên học `LearningSession`.
3. Nếu muốn cấu hình chính xác tỷ lệ rơi Soulkin theo Content Bible (thay vì auto theo hệ), chỉnh `Reward Pets` của từng bộ theo `recommendedRewardPets` trong `02_vocabulary_sets_dailylife.json` *(không gắn `Quillit` vào pool rơi của bộ từ thường)*.

### Bước 3 — Nạp 100 từ vựng A1–A2 và gắn thẳng vào 4 Bộ từ
1. Mở trang `/words`, bấm **Bulk Import Words**.
2. Chọn **Duplicate word: `Skip`** (hoặc `Update` nếu muốn ghi đè).
3. Chọn **Attach to Set** đúng với từng file:
   - `03_words_set1_morning_home.json` ➔ *Nhịp Sáng & Tại Nhà*
   - `03_words_set2_neighborhood.json` ➔ *Phố Xá & Di Chuyển Gần*
   - `03_words_set3_conversations.json` ➔ *Gặp Gỡ & Trò Chuyện Nhỏ*
   - `03_words_set4_errands_time.json` ➔ *Sắp Xếp Thời Gian & Việc Nhà*
4. Với mỗi file: **Upload .json** ➔ **Dry-Run Validate** ➔ **Import Commit**. Toàn bộ 100 từ đã bật `markPublished: true` và `rightsCleared: true`.

### Bước 4 — Nạp Thủ Hộ Vùng `Alden` (Đội hình 3 Soulkin tự động)
1. Đảm bảo đã xong **Bước 1** (vì `Alden` tham chiếu trực tiếp `Pendulyn`, `Kettlekin`, `Hearthowl` qua `petName`).
2. Mở trang `/gyms`, bấm **Bulk Import Gyms** ➔ upload `04_warden_dailylife_alden.json`.
3. Bấm **Dry-Run Validate** ➔ **Import Commit**.
   - *Lưu ý:* Nếu DB hiện tại đã có một Gym cũ chiếm `gymOrder = 1`, Dry-Run sẽ báo `DUPLICATE_OR_INVALID_GYM_ORDER`. Khi đó hãy chỉnh `gymOrder` trong JSON hoặc xóa/đổi số thứ tự Gym cũ trước khi Commit.

### Bước 5 — Kiểm tra Độ Sẵn Sàng
Mở trang `/asset-readiness` trong `wordsoul-admin`: nhóm `DailyLife` sẽ hiển thị đủ 9 Soulkin, 4 bộ từ (100 từ Published), và Thủ Hộ Vùng `Alden` đã sẵn sàng — bạn chỉ cần bổ sung dần sprite pixel 16-bit và nền 16:9 theo tiến độ solo.

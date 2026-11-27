# WordSoul Seed & Clean-Deploy Starter Packs

## 1. Cross-Database Starter JSON Packs (`Scripts/packs/` — Khuyến nghị cho PostgreSQL / SQL Server / SQLite)

Các file JSON trong `Scripts/packs/` hoạt động qua **API / Admin Web (`wordsoul-admin`)** nên **độc lập với loại Database** (dùng chung cho PostgreSQL, SQL Server, SQLite) và đi qua đầy đủ Domain Policy validation (PetCatalogIntegrity, LongTermAchievementDefinition, RoomDependencyGraph, RightsCleared):

1. `packs/01-items.json` → Import tại `wordsoul-admin /items` (`Bulk Import`) hoặc `POST /api/items/bulk` (`{ "items": [...], "skipExistingNames": true, "dryRun": false }`)
2. `packs/02-pets.json` → **21 Pet đủ 5 rarity** (`10 Common / 5 Uncommon / 3 Rare / 2 Epic / 1 Legendary`) + chuỗi tiến hóa `tempKey` / `baseFormKey` / `nextEvolutionKey`. Import tại `wordsoul-admin /pets` (`Bulk Import`) hoặc `POST /api/pets/bulk-import` (`{ "pets": [...], "dryRun": false }`)
3. Tạo Vocabulary Set tại `wordsoul-admin /vocabularies` (chế độ `AutoAvailable` hoặc `AutoStrict21`)
4. `packs/03-vocabularies.json` → Import tại `wordsoul-admin /words` (`Bulk Import Words` + chọn Attach to Set) hoặc `POST /api/vocabularies/bulk` (`{ "items": [...], "duplicateStrategy": "Skip", "attachToSetId": 1, "dryRun": false }`)
5. `packs/04-quests.json` → Import tại `wordsoul-admin /quests` (tab Daily Quests) hoặc `POST /api/admin/quests-achievements/quests/bulk`
6. `packs/05-achievements.json` → Import tại `wordsoul-admin /quests` (tab Achievements) hoặc `POST /api/admin/quests-achievements/achievements/bulk`
7. `packs/06-gyms.json` → Import tại `wordsoul-admin /gyms` (`Bulk Import Gyms`, đã gắn đủ 3 boss pets qua `petName` sau khi import `02-pets.json`) hoặc `POST /api/admin/gyms/bulk`

---

## 2. Legacy SQL Server Scripts (`*.sql` / `*.py`)

Các script `seed_pokemon_gen1.sql`, `seed_vocabularies.sql`, `SeedGymLeaders.sql`, `seed_system_data.sql` sử dụng cú pháp **T-SQL (`SET IDENTITY_INSERT ...`)** dành riêng cho Azure SQL / SQL Server trước đây. Không chạy trực tiếp các file `.sql` này trên PostgreSQL; hãy dùng `Scripts/packs/*.json` qua API/Admin UI ở trên.

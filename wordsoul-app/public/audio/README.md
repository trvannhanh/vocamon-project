# WordSoul Audio Drop-In Folder (`public/audio/`)

Thư mục này dùng để thả trực tiếp **18 file Core SFX (Modern UI Acoustic)** và **3 bản BGM** theo [CONTENT_BIBLE.md](../../../WordSoulApi/docs/CONTENT_BIBLE.md).  
Khi chưa thả file `.ogg`, `src/shared/audio/soundEngine.ts` tự động phát âm thanh **Modern UI Acoustic** tổng hợp bằng Web Audio API để app vẫn có phản hồi âm thanh êm tai. Khi bạn thả file đúng tên dưới đây, engine sẽ tự ưu tiên dùng file thật mà **không cần sửa code**.

## 1. Core SFX (`public/audio/sfx/*.ogg`, khuyến nghị `< 50KB/file`)
- **Grimoire UI:** `sfx_book_open.ogg`, `sfx_book_page_flip.ogg`, `sfx_ui_tap.ogg`, `sfx_ui_tab.ogg`
- **Learning:** `sfx_learn_correct.ogg` *(tự tăng pitch theo combo)*, `sfx_learn_wrong.ogg`, `sfx_learn_nearmiss.ogg`, `sfx_learn_bonus.ogg`, `sfx_learn_complete.ogg`
- **Gamification:** `sfx_xp_tick.ogg`, `sfx_level_up.ogg`, `sfx_pact_success.ogg`, `sfx_pact_miss.ogg`, `sfx_evolve.ogg`, `sfx_berry_feed.ogg`
- **Arena / Trials:** `sfx_battle_start.ogg`, `sfx_battle_hit.ogg`, `sfx_seal_unlock.ogg`

## 2. Nhạc nền BGM (`public/audio/bgm/*.ogg`, 1–2 phút loop mượt)
- `bgm_grimoire_sanctuary.ogg` — Ấm áp nhẹ nhàng cho Lớp 1 (Sanctuary / Sổ Grimoire)
- `bgm_trial_arena.ogg` — Nhịp kịch tính tinh tế cho Đấu trường & Khảo hạch Thủ Hộ Vùng
- `bgm_pact_victory.ogg` — Jingle 3–5 giây (không loop)

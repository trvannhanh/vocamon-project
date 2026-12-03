namespace WordSoul.Domain.Enums
{
    /// <summary>
    /// Các khu vực (Biome) trên bản đồ Thế giới Song song ứng với chủ đề bộ từ vựng.
    /// Ánh xạ nhiều-nhiều sang hệ Soulkin (PetType) được quản lý tập trung tại ThemePetTypePolicy.
    /// </summary>
    public enum VocabularySetTheme
    {
        // ── BASIC (Beginner) ─────────────────────────────────
        DailyLife,      // Hearth, Forge, Pulse   — Cuộc sống hàng ngày, thói quen, phố xá
        Nature,         // Flora, Tide, Gale      — Thiên nhiên, cây cỏ, động vật
        Food,           // Ember, Flora, Hearth   — Ẩm thực, nấu nướng, hương vị
        Weather,        // Gale, Tide, Ember      — Thời tiết, bầu trời, khí hậu

        // ── INTERMEDIATE ─────────────────────────────────────
        Technology,     // Forge, Aether, Chrono  — Công nghệ, điện tử, kỹ thuật
        Travel,         // Gale, Tide, Flora      — Địa lý, du lịch, di chuyển qua các vùng đất
        Health,         // Flora, Hearth, Pulse   — Sức khỏe, y tế, chữa lành
        Sports,         // Ember, Gale, Forge     — Thể thao, rèn luyện, vận động

        // ── ADVANCED / SPECIALIZED ───────────────────────────
        Business,       // Forge, Chrono, Aether  — Kinh doanh, công nghiệp, tài chính
        Science,        // Aether, Forge, Tide    — Khoa học, triết học, tư duy logic
        Art,            // Pulse, Flora, Umbra    — Nghệ thuật, sáng tạo, thủ công
        Communication,  // Tide, Pulse, Gale      — Giao tiếp, truyền thông, dòng thông tin

        // ── ABSTRACT ─────────────────────────────────────────
        Mystery,        // Umbra, Chrono, Aether  — Bí ẩn, truyền thuyết, điều chưa giải mã
        Dark,           // Umbra, Ember, Forge    — Tội phạm, pháp luật, góc tối xã hội
        Academic,       // Aether, Chrono, Umbra  — Học thuật, lý trí, chuyên ngành

        // ── SPECIAL ──────────────────────────────────────────
        Challenge,      // Chrono, Ember, Forge   — Luyện thi, từ vựng khó, thử thách đỉnh cao
        TrapWords,      // Umbra, Pulse, Aether   — Idioms, False friends, từ dễ gây nhầm lẫn
        System,         // Chrono, Aether, Forge  — Hệ thống vĩ mô, chính trị, quy luật cổ đại

        // ── ARTIFICIAL ───────────────────────────────────────
        Custom          // Hearth, Aether, Pulse  — Bộ từ do người dùng tự tạo
    }
}

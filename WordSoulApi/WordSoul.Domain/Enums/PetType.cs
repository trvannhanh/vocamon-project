namespace WordSoul.Domain.Enums
{
    /// <summary>
    /// 10 hệ bản chất nguyên bản của Soulkin trong thế giới song song WordSoul.
    /// Thiết kế tách biệt hoàn toàn khỏi 18 hệ Pokémon; mỗi hệ có thể xuất hiện ở nhiều Biome (VocabularySetTheme).
    /// </summary>
    public enum PetType
    {
        /// <summary>Thường Nhật — Hơi ấm, nhà cửa, thói quen, sự gắn bó đời thường (mặc định = 0).</summary>
        Hearth = 0,

        /// <summary>Thảo Mộc — Rừng cây, hoa lá, hương vị tự nhiên, dược liệu và sinh thái.</summary>
        Flora = 1,

        /// <summary>Dòng Chảy — Sông biển, mưa gió, dòng thông tin, giao tiếp và luân chuyển.</summary>
        Tide = 2,

        /// <summary>Nhiệt Hỏa — Lửa bếp, năng lượng, ý chí rèn luyện và nhiệt huyết thi đấu.</summary>
        Ember = 3,

        /// <summary>Phong Vân — Gió trời, bầu không khí, tốc độ, viễn du và tự do.</summary>
        Gale = 4,

        /// <summary>Tri Thức — Tư duy, khoa học, học thuật, chữ nghĩa và quy luật.</summary>
        Aether = 5,

        /// <summary>Cơ Khí — Công nghệ, đồng hồ, chế tác, tài chính và kỷ luật hệ thống.</summary>
        Forge = 6,

        /// <summary>Nhịp Điệu — Nghệ thuật, âm sắc, sáng tạo, cảm xúc và biểu đạt tinh tế.</summary>
        Pulse = 7,

        /// <summary>U Ảnh — Bí ẩn, bóng tối, góc khuất, từ bẫy (idioms/false friends) chưa giải mã.</summary>
        Umbra = 8,

        /// <summary>Cổ Ấn — Thời gian, quy tắc cổ đại, thử thách đỉnh cao và huyền thoại.</summary>
        Chrono = 9
    }
}

# WordSoul Project

## 1. Mục tiêu

WordSoul (Vocamon) là hệ sinh thái học từ vựng tiếng Anh kết hợp phương pháp lặp lại ngắt quãng (SM-2 SRS), tiến độ cá nhân hóa, gamification thú cưng và đấu trường thời gian thực. 

Repository gồm 4 subproject:
- `WordSoulApi/`: Backend .NET 10 (LTS) API, domain, application, infrastructure, background workers và tests.
- `wordsoul-app/`: Ứng dụng Web người học (React 19 + TypeScript + Vite + Tailwind v4).
- `wordsoul-admin/`: Cổng quản trị và vận hành nội dung (Next.js 16 + React 19 + Ant Design 6).
- `wordsoul-mobile/`: Ứng dụng di động đa nền tảng (Expo SDK 56 + React Native).

---

## 2. Ranh giới Kỹ thuật (Technical Boundaries)

- **Luồng Clean Architecture**: `Domain` ➔ `Application` ➔ `Infrastructure` ➔ `API Composition`.
- **Lưu trữ**: SQL Server đảm bảo dữ liệu quan hệ bền vững; Redis dùng làm distributed cache và rate-limiter; Cloudinary/Azure Blob quản lý media và audio.
- **Source of Truth**: Backend API là nguồn sự thật duy nhất cho danh tính, quyền hạn, sở hữu pet, tiến độ học tập, tính toán chỉ số và phần thưởng.
- **An toàn & Toàn vẹn**: Mọi mutation nhạy cảm phải đi qua xác thực JWT, phân quyền theo Role/Ownership, đảm bảo tính bất biến (idempotency) và có kiểm toán phù hợp.
- **Bảo mật**: Tuyệt đối không đưa secret, API key, JWT token hoặc dữ liệu cá nhân thật vào Git hay tài liệu.

---

## 3. Quy trình Làm việc Thực tế (Developer Workflow)

Quy trình chuẩn 5 bước của một Software Engineer:
```text
Chọn Task ➔ Lập Kế hoạch Kỹ thuật ➔ Viết Code Sạch ➔ Kiểm tra Tự động ➔ Commit & Cập nhật Task
```

1. **Pick Task**: Nhận task từ [TASKS.md](./TASKS.md), làm rõ yêu cầu và tiêu chí nghiệm thu (Acceptance Criteria).
2. **Technical Plan**: Thiết kế luồng dữ liệu theo Clean Architecture, xác định các layer cần can thiệp.
3. **Implementation**: Tự quyết định các chi tiết triển khai thông thường; bảo toàn thay đổi sẵn có của người dùng; tuân thủ chuẩn code (C# .NET 10 nullable, async/await, Problem Details).
4. **Verification**: Chạy unit/integration test phù hợp với phạm vi thay đổi; đảm bảo build thành công và lint sạch.
5. **Commit & Task Status**: Commit atomic theo Conventional Commits (`feat:`, `fix:`, `refactor:`); cập nhật trạng thái ngắn gọn trong [TASKS.md](./TASKS.md).

> [!NOTE]
> Không bắt buộc reviewer, agent review, hội đồng, chữ ký, Evidence ID, checklist REL/CT hay biên bản bàn giao. Lập trình viên tập trung 100% vào mã nguồn, kiểm thử thực tế và chất lượng runtime.

---

## 4. Definition of Done (DoD)

Một task được coi là hoàn thành khi:
1. Mã nguồn đáp ứng đầy đủ yêu cầu nghiệp vụ và tuân thủ ranh giới Clean Architecture.
2. Kiểm tra phù hợp (Unit Tests / Integration Tests) đã chạy và đạt; không suy đoán hoặc báo cáo ảo.
3. Cập nhật kết quả ngắn gọn vào [TASKS.md](./TASKS.md) (và [DECISIONS.md](./DECISIONS.md) nếu có quyết định kiến trúc lâu dài mới).
4. Các file liên quan được stage và commit sạch sẽ vào Git.

---

## 5. Bản đồ Tài liệu Tham khảo

- 🏛️ [Kiến trúc Hệ thống (ARCHITECTURE.md)](./ARCHITECTURE.md)
- 🛠️ [Hướng dẫn Phát triển & Setup (DEVELOPMENT_GUIDE.md)](./DEVELOPMENT_GUIDE.md)
- 🗺️ [Lộ trình Sản phẩm (ROADMAP.md)](./ROADMAP.md)
- 📋 [Bảng Backlog & Task (TASKS.md)](./TASKS.md)
- ⚖️ [Sổ Quyết định Kiến trúc ADR (DECISIONS.md)](./DECISIONS.md)
- 📖 [Đặc tả nghiệp vụ chi tiết các module (specs/)](./specs/README.md)
- 📦 [Kho tài liệu lưu trữ giai đoạn cũ (archive/)](./archive/)

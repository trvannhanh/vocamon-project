# WordSoul Documentation

Chào mừng đến với tài liệu kỹ thuật của hệ sinh thái **WordSoul (Vocamon)** — Nền tảng học từ vựng tiếng Anh kết hợp thuật toán lặp lại ngắt quãng (SM-2 SRS) và cơ chế Gamification đấu trường Pokémon (PvE Gym Leader & Realtime PvP 1v1).

---

## 1. Cấu trúc Hệ thống

Dự án được tổ chức dạng monorepo gồm 4 subproject chính:

| Dự án | Công nghệ | Vai trò |
|---|---|---|
| **`WordSoulApi/`** | .NET 10 (LTS), ASP.NET Core 10, EF Core 10, SignalR | Backend REST API, Domain Engine, Realtime Hubs, Background Workers |
| **`wordsoul-app/`** | React 19, TypeScript, Vite 7, Tailwind CSS v4, Redux Toolkit | Ứng dụng Web dành cho người học (Learner Web SPA) |
| **`wordsoul-admin/`** | Next.js 16, React 19, TypeScript, Ant Design 6 | Cổng thông tin quản trị nội dung và vận hành hệ thống |
| **`wordsoul-mobile/`** | Expo SDK 56, React Native 0.85, TypeScript, NativeWind | Ứng dụng di động đa nền tảng (iOS / Android) |

---

## 2. Bản đồ Tài liệu (Core Docs)

Toàn bộ tài liệu vận hành và phát triển của dự án được tập trung tại các tài liệu cốt lõi sau:

1. 🏛️ **[ARCHITECTURE.md](./ARCHITECTURE.md)**: Kiến trúc hệ thống toàn diện, Clean Architecture 4 tầng, mô hình dữ liệu quan hệ (31 bảng), cơ chế cache/coordination Redis, giao tiếp Real-time SignalR và hệ thống xác thực.
2. 🛠️ **[DEVELOPMENT_GUIDE.md](./DEVELOPMENT_GUIDE.md)**: Hướng dẫn thiết lập môi trường, cấu hình LocalDB SQL Server, chạy migrations, kiểm thử Unit/Integration và quy chuẩn code (Code Standards).
3. 🗺️ **[ROADMAP.md](./ROADMAP.md)**: Lộ trình phát triển sản phẩm theo các Milestone thực tế (Core Learning Loop, Pet System, Battle Arena, Gamification & AI Integration).
4. 📋 **[TASKS.md](./TASKS.md)**: Bảng theo dõi công việc và Backlog tính năng đang thực hiện.
5. ⚖️ **[DECISIONS.md](./DECISIONS.md)**: Sổ ghi nhận các quyết định kiến trúc cốt lõi (Architecture Decision Records - ADR) có hiệu lực lâu dài.
6. 🎨 **[UI_GRIMOIRE_SYSTEM.md](./UI_GRIMOIRE_SYSTEM.md)**: Đặc tả kiến trúc giao diện **Grimoire Book OS**, mạch cốt truyện 6 bước (Bắt đầu từ thực địa ➔ Nhận sổ ➔ Mở bìa), cấu trúc 3 tầng không gian, quy chuẩn mở rộng tính năng và ngôn ngữ văn bản.
7. 🧭 **[LEARNING_QUESTION_FLOW.md](./LEARNING_QUESTION_FLOW.md)**: Tài liệu tổng hợp luồng câu hỏi phiên học và ôn tập qua các phiên bản `FlowVersion` 1 ➔ 5 (stage, biến thể, adaptive fast-track, sửa sai tại chỗ, speaking, dynamic interleaving, contrastive bonus challenge, cooldown fallback và SRS).
8. 🧠 **[SRS_MEMORY_LIFECYCLE.md](./SRS_MEMORY_LIFECYCLE.md)**: Đặc tả kỹ thuật thuật toán ghi nhớ SRS SM-2, vòng đời `MemoryState`, cô lập `InitialRecall`, ưu tiên hàng đợi ôn tập, các điểm mù hiện tại, đối chiếu benchmark và lộ trình nâng cấp 3 giai đoạn (SM-2 ➔ FSRS ➔ Đa phương thức) chuẩn Pre-launch / Post-launch.
9. 🎮 **[LEARNING_GAMIFICATION.md](./LEARNING_GAMIFICATION.md)**: Đặc tả hệ thống gamification trong phiên học và ôn tập (chọn & bắt Pet, `CatchRate`, Pet Buff & Boundary Policy, XP/Level/Tiến hóa, Outbox Daily Quest/Gym, Streak & Hint, phân tích tâm lý học động lực và lộ trình nâng cấp 2 giai đoạn).
10. ☁️ **[DEPLOY_FREE.md](./DEPLOY_FREE.md)**: Chiến lược và hướng dẫn triển khai WordSoul trên Microsoft Azure theo luồng `Local ➔ Dev ($0 Always Free) ➔ Prod (tương lai)`, kèm chốt chặn Policy/Kill-Switch và bản đồ thực hành AZ-104.
11. 📖 **[specs/](./specs/README.md)**: Đặc tả chi tiết các module nghiệp vụ (Học từ vựng, SRS SM-2, Pet & Tiến hóa, Đấu trường, Daily Quest, Thành tựu).
12. 📦 **[archive/](./archive/)**: Kho lưu trữ các tài liệu, biên bản và báo cáo của các giai đoạn trước đây.

---

## 3. Khởi động nhanh (Quick Start)

### Backend API (`WordSoulApi`)
```bash
# Build toàn bộ solution
dotnet build WordSoulApi.sln

# Chạy toàn bộ 1,119 tests (Unit + Integration)
dotnet test

# Cập nhật database SQL Server LocalDB
dotnet ef database update --project WordSoul.Infrastructure --startup-project WordSoul.Api

# Khởi chạy API Server (Swagger / Scalar & Background Workers)
dotnet run --project WordSoul.Api
```

### Learner Web (`wordsoul-app`)
```bash
cd wordsoul-app
npm install
npm run dev      # http://localhost:5173
npm test         # Chạy Vitest
npm run build    # Kiểm tra production build
```

### Admin Portal (`wordsoul-admin`)
```bash
cd wordsoul-admin
npm install
npm run dev      # http://localhost:3000
npm run build
```

### Mobile App (`wordsoul-mobile`)
```bash
cd wordsoul-mobile
npm install
npx expo start
```

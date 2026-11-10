# Hướng dẫn tiếp nhận dự án WordSoul

## Tổng quan nhanh

WordSoul là hệ sinh thái học từ vựng tiếng Anh kết hợp ôn tập lặp lại (SM-2) với gamification (thu thập thú cưng, trận đấu PvP/PvE, nhiệm vụ, thành tựu). Repository gồm bốn subproject:

| Subproject | Stack | Port mặc định |
|---|---|---|
| `WordSoulApi` | ASP.NET Core 10, EF Core 10, SignalR, SQL Server | `63982` |
| `wordsoul-app` | React 19, Vite 7, Tailwind 4, Redux Toolkit | `5173` |
| `wordsoul-admin` | Next.js 16, Ant Design 6, Zustand | `3000` |
| `wordsoul-mobile` | Expo SDK 56, React Native 0.85, NativeWind | Expo Dev |

## Cấu trúc thư mục chính

```
vocamon-project/
├── WordSoulApi/              ← Backend API (.NET 10)
│   ├── WordSoul.Domain/      ← Entities, enums
│   ├── WordSoul.Application/ ← Use cases, DTOs, interfaces
│   ├── WordSoul.Infrastructure/ ← EF Core, repos, workers, integrations
│   ├── WordSoul.Api/         ← Controllers, Hubs, middleware
│   ├── WordSoul.Tests/       ← 974 unit tests (xUnit)
│   ├── WordSoul.IntegrationTests/ ← 145 integration tests
│   ├── Scripts/              ← Seed data, verification harness
│   └── docs/                 ← TASKS.md, DECISIONS.md, PROJECT.md, specs
├── wordsoul-app/             ← Learner web (39 Vitest tests)
├── wordsoul-admin/           ← Admin panel (25 routes)
├── wordsoul-mobile/          ← Mobile app
├── context/                  ← Ngữ cảnh phát triển (architecture, code standards, UI)
└── README.md                 ← Hướng dẫn Getting Started đầy đủ
```

## Bắt đầu nhanh

### Yêu cầu
- .NET 10 SDK, Node.js 18+, SQL Server (hoặc LocalDB)

### Chạy Backend
```powershell
cd WordSoulApi/WordSoul.Api
dotnet run
# API: https://localhost:63982 | Docs: https://localhost:63982/scalar
```

### Chạy Learner Web
```powershell
cd wordsoul-app
npm install && npm run dev    # http://localhost:5173
```

### Chạy Admin Panel
```powershell
cd wordsoul-admin
npm install && npm run dev    # http://localhost:3000
```

### Chạy Mobile
```powershell
cd wordsoul-mobile
npm install
cp .env.example .env          # Chỉnh endpoint theo thiết bị
npx expo start
```

### Chạy kiểm tra
```powershell
# Backend (.NET)
dotnet test WordSoulApi/WordSoulApi.sln

# Learner Web
cd wordsoul-app && npm test -- --run

# Admin
cd wordsoul-admin && npm run build

# Mobile
cd wordsoul-mobile && npx tsc --noEmit
```

## Cấu hình môi trường

Mỗi subproject có file `.env.example` mẫu. Copy thành `.env` (hoặc `.env.local`) và điền giá trị thực:
- `wordsoul-app/.env.example` — `VITE_API_URL`
- `wordsoul-admin/.env.example` — `NEXT_PUBLIC_API_URL`
- `wordsoul-mobile/.env.example` — `EXPO_PUBLIC_API_URL`

Backend cấu hình qua `WordSoulApi/WordSoul.Api/Appsettings/appsettings.Development.json`.

## Seed dữ liệu

```powershell
cd WordSoulApi/Scripts
pip install -r requirements.txt
python seed_system_data.py       # Cấu hình hệ thống
python seed_vocabularies.py      # ~200 từ vựng
python seed_pokemon_gen1.py      # Pets Gen 1
python seed_pokemon_gen2.py      # Pets Gen 2
```

## Tài liệu tham khảo

| File | Nội dung |
|---|---|
| `WordSoulApi/docs/TASKS.md` | **Nguồn trạng thái duy nhất** — task, dependency, kết quả |
| `WordSoulApi/docs/DECISIONS.md` | Quyết định kiến trúc/nghiệp vụ lâu dài |
| `WordSoulApi/docs/PROJECT.md` | Hướng dẫn quy trình phát triển |
| `context/architecture.md` | Stack, ranh giới hệ thống, storage model |
| `context/code-standards.md` | Quy ước code C#, TypeScript, API routes |
| `context/ui-context.md` | Theme tokens, typography, component library |
| `STATUS.md` | Tổng hợp kiến trúc và domain entities |
| `README.md` | Getting Started, Key Features, Tech Stack |

## Trạng thái hiện tại (Giai đoạn C)

Phần lớn module core (M01–M08, M10–M12) đã hoàn thành baseline.

**Công việc đang mở:**
- `M02-T045` — Nghiệm thu xuyên chức năng M02 (học liệu, AI content)
- `M03-T046` — Nghiệm thu xuyên chức năng M03 (phiên học, SRS)
- `M05-T042` — Nghiệm thu xuyên chức năng M05 (chấm phát âm)

**Bị chặn bởi môi trường:**
- `C0-T002` — Cần staging/live environment để thu thập runtime evidence

Chi tiết đầy đủ xem `WordSoulApi/docs/TASKS.md`.

## Quy trình làm việc

1. Chọn task từ `TASKS.md`, giải quyết dependency
2. Đọc mã nguồn liên quan, implement
3. Chạy test/build phù hợp với phần đã thay đổi
4. Ghi kết quả ngắn gọn vào task, commit

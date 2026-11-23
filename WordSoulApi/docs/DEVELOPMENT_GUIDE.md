# WordSoul Development Guide

Hướng dẫn chi tiết dành cho lập trình viên phát triển hệ thống **WordSoul**.

---

## 1. Yêu cầu Môi trường (Prerequisites)

- **.NET 10 SDK** (phiên bản `10.0.300` trở lên): Kiểm tra bằng lệnh `dotnet --version`.
- **Node.js** (phiên bản LTS 20.x hoặc 22.x) & npm.
- **SQL Server LocalDB** (đi kèm Visual Studio hoặc cài đặt độc lập `SqlLocalDB.msi`).
- **Git** (đã cấu hình name và email).
- **Trình soạn thảo / IDE**: Visual Studio 2026, VS Code (kèm C# Dev Kit), hoặc JetBrains Rider.

---

## 2. Thiết lập Môi trường Local (Local Setup)

### 2.1 Cấu hình `appsettings.Development.json` & Chọn Database Provider
Hệ thống hỗ trợ song song hai Database Provider: **SQL Server** (mặc định) và **PostgreSQL** (`Npgsql`). Lựa chọn provider qua key `Database:Provider`:

```json
{
  "Database": {
    "Provider": "SqlServer" // hoặc "PostgreSql"
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=wordsoul-sql-dev-local;Trusted_Connection=True;TrustServerCertificate=True;",
    "PostgreSqlConnection": "Host=localhost;Port=5432;Database=wordsoul_dev;Username=wordsoul;Password=wordsoul_dev_pw"
  }
}
```

#### Sử dụng SQL Server (Mặc định):
> [!NOTE]
> Instance `(localdb)\MSSQLLocalDB` chạy dưới tài khoản Windows của bạn. Nếu instance chưa được khởi chạy:
> ```powershell
> sqllocaldb start MSSQLLocalDB
> ```

#### Sử dụng PostgreSQL (Docker Compose):
> [!TIP]
> Khởi chạy PostgreSQL 17 (kèm pgvector) và Redis cục bộ:
> ```bash
> docker compose up -d
> ```
> Đổi cấu hình `"Database:Provider": "PostgreSql"` để kết nối tới PostgreSQL container (host port `5432` hoặc `5433`).
> Migrations của PostgreSQL được tách riêng độc lập tại assembly `WordSoul.Infrastructure.PostgreSql`.

### 2.2 Cập nhật Database (EF Core Migrations)

Hệ thống quản lý 2 bộ migration tách biệt hoàn toàn theo từng provider:

#### Cho SQL Server:
```bash
# Áp dụng migration lên SQL Server
dotnet ef database update --project WordSoul.Infrastructure --startup-project WordSoul.Api

# Thêm migration mới cho SQL Server
dotnet ef migrations add <TenMigration> --project WordSoul.Infrastructure --startup-project WordSoul.Api
```

#### Cho PostgreSQL:
```bash
# Áp dụng migration lên PostgreSQL container
dotnet ef database update --project WordSoul.Infrastructure.PostgreSql --startup-project WordSoul.Infrastructure.PostgreSql

# Thêm migration mới cho PostgreSQL
dotnet ef migrations add <TenMigration> --project WordSoul.Infrastructure.PostgreSql --startup-project WordSoul.Infrastructure.PostgreSql

# Xuất file script SQL idempotent
dotnet ef migrations script --idempotent --project WordSoul.Infrastructure.PostgreSql --startup-project WordSoul.Infrastructure.PostgreSql -o docs/postgres/<ten_script>.sql
```

### 2.3 Di chuyển & Đối soát Dữ liệu (SQL Server → PostgreSQL)

Dự án cung cấp công cụ console chuyên dụng `tools/WordSoul.DataMigration` (sử dụng .NET 10, streaming `SqlDataReader` sang `NpgsqlBinaryImporter` COPY Binary) để di chuyển dữ liệu và đối soát 5 tầng tự động:

```bash
# 1. Chạy thử nghiệm (Dry-Run: quét dữ liệu, kiểm tra chuyển đổi kiểu/ký tự, không ghi DB):
dotnet run --project tools/WordSoul.DataMigration/WordSoul.DataMigration.csproj -- --dry-run

# 2. Thực hiện nạp dữ liệu đầy đủ và đối soát:
dotnet run --project tools/WordSoul.DataMigration/WordSoul.DataMigration.csproj

# 3. Nạp dữ liệu có ẩn danh hóa thông tin cá nhân (Email, Username, gỡ token) - khuyên dùng cho Cloud Free:
dotnet run --project tools/WordSoul.DataMigration/WordSoul.DataMigration.csproj -- --anonymize

# 4. Chỉ nạp dữ liệu danh mục tĩnh/seed (không nạp người dùng):
dotnet run --project tools/WordSoul.DataMigration/WordSoul.DataMigration.csproj -- --seed-only

# 5. Chỉ chạy đối soát và smoke test trên cơ sở dữ liệu đã có:
dotnet run --project tools/WordSoul.DataMigration/WordSoul.DataMigration.csproj -- --verify-only

# Tùy biến chuỗi kết nối nguồn và đích:
dotnet run --project tools/WordSoul.DataMigration/WordSoul.DataMigration.csproj -- \
  --sql-conn "Server=(localdb)\MSSQLLocalDB;Database=wordsoul-sql-dev-local;Trusted_Connection=True;ApplicationIntent=ReadOnly;" \
  --pg-conn "Host=localhost;Port=5433;Database=wordsoul_dev;Username=wordsoul;Password=wordsoul_dev_pw"
```

Hướng dẫn triển khai chi tiết lên đám mây miễn phí: xem tại [`docs/DEPLOY_FREE.md`](./DEPLOY_FREE.md).

> [!IMPORTANT]
> - Nguồn SQL Server luôn được mở ở chế độ chỉ đọc (`ApplicationIntent=ReadOnly`).
> - Công cụ sử dụng `session_replication_role = replica` để vô hiệu hóa tạm thời FK và trigger trong phiên nạp dữ liệu, sau đó reset 43 sequences theo `MAX(Id)` và chạy `VACUUM ANALYZE`.

> [!IMPORTANT]
> - Nếu thêm cột `NOT NULL` hoặc `CHECK constraint` lên bảng đã có dữ liệu, hãy luôn viết câu lệnh `UPDATE` backfill dữ liệu cũ trong phương thức `Up()` trước khi gọi `AddCheckConstraint`.
> - Nếu bảng có Database Trigger (như `BattleSessions`), hãy luôn đăng ký `table.HasTrigger(...)` trong `WordSoulDbContext` để EF Core không dùng mệnh đề `OUTPUT` gây lỗi SQL Server.

---

## 3. Quy trình Kiểm thử (Testing)

Dự án sở hữu bộ test toàn diện với hơn 1,100 automated tests.

### Chạy kiểm thử Backend:
```bash
# Chạy toàn bộ tests (mặc định dùng SQLite cho Integration Tests - 1,159 tests)
dotnet test

# Chạy riêng Unit Tests (WordSoul.Tests - 998 tests)
dotnet test WordSoul.Tests

# Chạy riêng Integration Tests trên SQLite (WordSoul.IntegrationTests - 161 tests)
dotnet test WordSoul.IntegrationTests

# Chạy Integration Tests trực tiếp trên PostgreSQL container (161 tests)
$env:TEST_DB_PROVIDER="PostgreSql"; dotnet test WordSoul.IntegrationTests
```

### Chạy kiểm thử Frontend:
```bash
# Trong thư mục wordsoul-app
cd wordsoul-app
npm test
```

---

## 4. Quy chuẩn Viết Code (Code Conventions)

### 4.1 C# / .NET 10 Standards
- **Nullable Reference Types**: Bật `Nullable` trên toàn bộ dự án. Không sử dụng toán tử dập tắt cảnh báo `!` tùy tiện trừ khi đã kiểm tra an toàn.
- **Clean Architecture Boundaries**:
  - Không truy vấn trực tiếp `DbContext` từ Controller; luôn gọi qua Application Service.
  - Không truyền trực tiếp Domain Entity ra ngoài API; luôn ánh xạ (map) qua DTO.
- **Xử lý Ngoại lệ**:
  - Ném các Exception nghiệp vụ được định nghĩa trong `WordSoul.Application.Exceptions` (ví dụ: `ActiveMatchExistsException`, `PetAlreadyClaimedException`).
  - Middleware `ApiProblemDetailsExceptionHandler` sẽ tự động chuyển đổi thành phản hồi HTTP Problem Details (RFC 7807) chuẩn mực.
- **Async/Await**: Sử dụng `async`/`await` cho tất cả các thao tác I/O (Database, Network, File), truyền `CancellationToken` xuyên suốt.

### 4.2 TypeScript / React Standards
- Bật Strict Mode trong `tsconfig.json`. Không sử dụng kiểu `any`.
- Giữ logic gọi API và quản lý State tách biệt khỏi giao diện (tách vào custom hooks và services).
- Sử dụng Tailwind CSS utilities cho styling đồng nhất.

### 4.3 Quy tắc Commit (Git Commits)
Sử dụng chuẩn **Conventional Commits**:
- `feat: <nội dung>` — Thêm tính năng mới.
- `fix: <nội dung>` — Sửa lỗi.
- `refactor: <nội dung>` — Tối ưu hóa code mà không thay đổi hành vi nghiệp vụ.
- `test: <nội dung>` — Bổ sung hoặc sửa test.
- `docs: <nội dung>` — Cập nhật tài liệu.
- `chore: <nội dung>` — Thay đổi cấu hình build, dependency packages.

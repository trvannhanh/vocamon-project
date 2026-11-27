# Hướng dẫn Triển khai WordSoul Web API Miễn phí (PostgreSQL + Render)

Tài liệu hướng dẫn triển khai hệ thống **WordSoul API** lên môi trường cloud hoàn toàn **miễn phí 100%**, không yêu cầu nhập thẻ tín dụng (credit card).

---

## 1. Kiến trúc Hệ thống Gói Miễn phí (Free Tier Topology)

Hệ thống được thiết kế theo mô hình tách rời Compute và Database để tối ưu hoá tài nguyên miễn phí:

```
+-----------------------------------------------------------------------------------+
|                                  INTERNET / CLIENTS                               |
+-----------------------------------------------------------------------------------+
                                         │
                                         ▼ (HTTPS)
+-----------------------------------------------------------------------------------+
|  Render Web Service (Free Tier)                                                   |
|  - RAM: 512 MB, CPU: ~0.1 vCPU                                                    |
|  - Runtime: Docker (.NET 10 Web API)                                              |
|  - Chi phí: 0$ (750 free instance hours/tháng, đủ chạy 1 service 24/7)            |
|  - Trạng thái idle: Ngủ sau 15 phút không có request; tự động thức dậy trong ~50s   |
|  - Endpoint kiểm tra sức khỏe: GET /health (kiểm tra runtime & kết nối DB)        |
+-----------------------------------------------------------------------------------+
                  │                                         │
                  │ Runtime queries                         │ Startup DDL / Migrations
                  ▼ (Pooled connection)                     ▼ (Direct connection)
+----------------------------------------------------+  +----------------------------+
|  Neon Serverless PostgreSQL (Free Tier)            |  |  Cache: In-Memory /        |
|  - Phiên bản: PostgreSQL 17 (hỗ trợ citext)        |  |         Upstash Redis Free |
|  - Dung lượng: 1 GB SSD (hiện tại DB chỉ ~16 MB)   |  |  - API tự động fallback    |
|  - Tài nguyên: 100 Compute Unit-hours/tháng        |  |    nếu không cấu hình      |
|  - Tự động ngủ: Sau 5 phút không hoạt động         |  |    Redis hoặc Redis ngắt   |
|  - Tự động thức dậy: Trong ~500ms khi có kết nối   |  |    kết nối                 |
|  - Built-in Pooler: PgBouncer (cổng 5432/6543)     |  +----------------------------+
|  - Chi phí: 0$ vĩnh viễn (không hết hạn 30 ngày)   |
+----------------------------------------------------+
```

---

## 2. Vì sao chọn Neon + Render? (Cập nhật tháng 11/2026)

| Tiêu chí | Neon PostgreSQL | Supabase | Render PostgreSQL |
| :--- | :--- | :--- | :--- |
| **Dung lượng miễn phí** | **1 GB SSD** | 500 MB | 1 GB |
| **Cơ chế Idle** | Ngủ sau 5 phút, **tự thức dậy trong ~500ms** | Tạm dừng sau 7 ngày, **phải bấm nút Resume bằng tay** | Xóa hoàn toàn database sau 30 ngày |
| **Thẻ tín dụng** | **Không cần** | Không cần | Không cần |
| **Connection Pooler** | Có sẵn PgBouncer (cổng 5432) | Có sẵn Supavisor | Không có sẵn pooler |
| **Thời hạn** | **Vĩnh viễn** | Vĩnh viễn (nếu bấm resume) | Hết hạn sau 30 ngày |

*Kết luận: Kết hợp **Render** (chạy Web API) và **Neon** (lưu trữ database) là lựa chọn tối ưu, ổn định và tự động nhất.*

---

## 3. Các bước Chuẩn bị & Triển khai

### Bước 1: Tạo Database trên Neon (Làm trên trình duyệt)
1. Truy cập [neon.tech](https://neon.tech) và đăng ký tài khoản miễn phí bằng GitHub hoặc Google.
2. Bấm **Create Project**:
   - Project Name: `wordsoul-prod-free`
   - Postgres version: **17** (mặc định)
   - Region: Chọn **Singapore (`ap-southeast-1`)** để đạt tốc độ phản hồi nhanh nhất về Việt Nam.
3. Sau khi tạo xong, giao diện Dashboard hiển thị thông tin kết nối (Connection Details):
   - **Pooled connection string**: Dạng `postgresql://user:pass@ep-xyz-pooler.ap-southeast-1.aws.neon.tech/neondb?sslmode=require`
   - **Direct connection string**: Tắt toggle "Connection pooling", chuỗi sẽ có dạng `postgresql://user:pass@ep-xyz.ap-southeast-1.aws.neon.tech/neondb?sslmode=require`
4. Copy và lưu lại cả 2 chuỗi kết nối này (tuyệt đối không chia sẻ công khai).

---

### Bước 2: Nạp Dữ liệu Mẫu / Seed Data (Chạy từ máy Local)
Hệ thống cung cấp công cụ ETL `tools/WordSoul.DataMigration` hỗ trợ nạp dữ liệu bảo vệ quyền riêng tư:

- **Chế độ 1: Ẩn danh hóa người dùng (`--anonymize`)** (Khuyên dùng khi muốn nạp đầy đủ cấu hình, pet, vật phẩm, từ vựng và tài khoản demo):
  ```powershell
  dotnet run --project tools/WordSoul.DataMigration -- `
    --anonymize `
    --sql-conn "Server=(localdb)\MSSQLLocalDB;Database=WordSoulDb;Trusted_Connection=True;TrustServerCertificate=True" `
    --pg-conn "<Chuỗi-Direct-Connection-Của-Neon>"
  ```
  *Cơ chế:* Toàn bộ email được đổi thành `demo_user_{id}@wordsoul.test`, tên hiển thị đổi thành `demo_user_{id}`, token FCM, refresh token và liên kết mạng xã hội bị xóa sạch.

- **Chế độ 2: Chỉ nạp dữ liệu hệ thống (`--seed-only`)** (Chỉ nạp danh mục, từ vựng, pet, quest, không nạp bất kỳ user nào):
  ```powershell
  dotnet run --project tools/WordSoul.DataMigration -- `
    --seed-only `
    --sql-conn "Server=(localdb)\MSSQLLocalDB;Database=WordSoulDb;Trusted_Connection=True;TrustServerCertificate=True" `
    --pg-conn "<Chuỗi-Direct-Connection-Của-Neon>"
  ```

---

### Bước 3: Triển khai Web API lên Render (Làm trên trình duyệt)
1. Đăng ký tài khoản tại [render.com](https://render.com) (chọn Sign in with GitHub).
2. Tại Dashboard, bấm **New +** ➔ chọn **Web Service**.
3. Chọn Repository chứa mã nguồn WordSoul API của bạn.
4. Cấu hình dịch vụ:
   - **Name**: `wordsoul-api`
   - **Region**: Singapore (Southeast Asia)
   - **Branch**: `main` (hoặc branch bạn muốn deploy)
   - **Runtime**: `Docker`
   - **Instance Type**: `Free` (0.1 CPU, 512 MB RAM)
5. Thiết lập **Environment Variables** (Mục *Advanced* hoặc tab *Environment*):

| Tên biến (Key) | Giá trị (Value) | Mô tả |
| :--- | :--- | :--- |
| `ASPNETCORE_ENVIRONMENT` | `Production` | Chạy môi trường production |
| `Database__Provider` | `PostgreSql` | Kích hoạt provider PostgreSQL |
| `ConnectionStrings__PostgreSqlPooler` | `<Chuỗi Pooled của Neon>` | Chuỗi kết nối runtime cho API |
| `ConnectionStrings__PostgreSqlDirect` | `<Chuỗi Direct của Neon>` | Chuỗi kết nối chạy Migration |
| `AppSettings__Token` | `<Chuỗi bí mật JWT>` | Chuỗi bảo mật ngẫu nhiên ít nhất 32 ký tự |
| `AppSettings__Issuer` | `WordSoulApi` | Issuer của JWT token |
| `AppSettings__Audience` | `WordSoulApp` | Audience của JWT token |
| `Redis__ConnectionString` | *(Để trống hoặc điền Upstash)* | Nếu để trống, API tự động dùng in-memory fallback |
| `Bootstrap__SuperAdmin__Username` | `admin_root` | *(Tùy chọn cho DB trống)* Tự tạo tài khoản `SuperAdmin` đầu tiên lúc khởi động khi chưa có SuperAdmin |
| `Bootstrap__SuperAdmin__Email` | `admin@yourdomain.com` | Email của `SuperAdmin` khởi tạo ban đầu |
| `Bootstrap__SuperAdmin__Password` | `<Mật khẩu mạnh >= 8 ký tự>` | Chỉ chạy 1 lần khi DB chưa có `SuperAdmin`; nên xoay/xóa biến sau lần boot đầu |

6. Bấm **Create Web Service**. Quá trình build Docker và khởi động dịch vụ diễn ra trong khoảng 3 - 5 phút.
7. Khi deploy thành công, truy cập `https://wordsoul-api.onrender.com/health` để kiểm tra:
   - Kết quả trả về HTTP 200: `{"status":"Healthy","database":"PostgreSql","databaseConnected":true,"timestamp":"..."}`

---

### Bước 3B: Khởi tạo Dữ liệu Chơi Game khi Deploy Sạch (Không cần SQL Server / SSMS)
Khi deploy lên một PostgreSQL trắng hoàn toàn (chưa chạy ETL từ SQL Server):
1. Khi ứng dụng API khởi động và migrate lần đầu, `CleanDeployBootstrapService` tự động tạo `CombatRulesetVersion v1.0.0` ở trạng thái `Active` và (nếu có cấu hình biến `Bootstrap__SuperAdmin__*`) tạo tài khoản `SuperAdmin` ban đầu.
2. Đăng nhập vào `wordsoul-admin` (`/dashboard`) bằng tài khoản `SuperAdmin`, kiểm tra card **Clean-Deploy Setup Readiness** và bấm **Import Starter Pack** (nạp ngay Items, 21 Pets đủ 5 độ hiếm + chuỗi tiến hóa, Starter Vocabulary Set + 12 từ A1, Daily Quests, Achievements và 2 Gym kèm 3 Boss Pets).
3. Hoặc tự import từng nhóm bằng file JSON trong [`Scripts/packs/`](../Scripts/packs/) qua các nút **Bulk Import** trong `wordsoul-admin` (hỗ trợ JSON/CSV và kiểm tra trước bằng **Dry-Run Validate**).

---

## 4. Danh sách Việc Người dùng Cần Làm Bằng Tay

Vì agent không có quyền tạo tài khoản cá nhân thay cho bạn, đây là checklist những việc bạn cần thực hiện:

- [ ] **Tạo tài khoản Neon** tại [neon.tech](https://neon.tech) (miễn phí, bằng GitHub/Google).
- [ ] **Tạo Neon Project** (chọn Postgres 17, region Singapore) và copy 2 chuỗi connection string (Direct & Pooler).
- [ ] **Chạy lệnh nạp dữ liệu** từ máy local lên database Neon bằng lệnh `tools/WordSoul.DataMigration` với flag `--anonymize`.
- [ ] **Tạo tài khoản Render** tại [render.com](https://render.com) và kết nối repository GitHub.
- [ ] **Nhập các biến môi trường** trên Render Dashboard theo bảng hướng dẫn ở Bước 3.
- [ ] **Kiểm tra endpoint `/health`** trên URL công khai do Render cấp.

---

## 5. Giới hạn Kỹ thuật & Biện pháp Vận hành

1. **Hiện tượng Cold Start (Độ trễ khởi động lần đầu):**
   - **Nguyên nhân:** Gói Render Free tự động chuyển container sang chế độ sleep sau 15 phút không nhận traffic. Khi có request mới, container mất khoảng 40 - 50 giây để khởi động lại. Database Neon mất thêm ~500ms để wake up.
   - **Khắc phục:** Sử dụng dịch vụ giám sát miễn phí như [UptimeRobot](https://uptimerobot.com) hoặc [Cron-Job.org](https://cron-job.org) gửi một request `GET https://wordsoul-api.onrender.com/health` mỗi **10 phút** để giữ cho service luôn "nóng" (warm), loại bỏ hoàn toàn độ trễ khởi động.
2. **Giới hạn bộ nhớ 512 MB:**
   - Hệ thống .NET 10 Web API của WordSoul tiêu thụ trung bình ~120 - 180 MB RAM khi chạy bình thường, nằm an toàn trong ngưỡng 512 MB.
   - EF Core DbContext đã được cấu hình scoped lifecycle chuẩn mực và Npgsql connection pool được giới hạn, tránh tình trạng tràn bộ nhớ (OOM).
3. **Giới hạn 100 CU-hours của Neon:**
   - Với lưu lượng demo / cá nhân, việc auto-suspend sau 5 phút giúp Neon tiêu thụ chưa tới 10 - 15 CU-hours/tháng (chỉ chiếm ~15% hạn mức miễn phí).

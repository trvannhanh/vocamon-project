# WordSoul Database Cutover & Rollback Runbook (SQL Server → PostgreSQL)

Tài liệu hướng dẫn quy trình chuyển đổi cơ sở dữ liệu chính thức (Production Cutover) và phương án dự phòng khôi phục (Rollback Plan) cho hệ sinh thái **WordSoul (Vocamon)** từ **SQL Server** sang **PostgreSQL 17**.

---

## 1. Tổng quan & Ước tính Thời gian Downtime

- **Mục tiêu**: Chuyển đổi toàn bộ dữ liệu người dùng, tiến độ học tập, cấu hình game, đội hình thi đấu sang PostgreSQL với tính toàn vẹn 100%.
- **Công cụ ETL**: `tools/WordSoul.DataMigration` (sử dụng .NET 10, `SqlDataReader` stream sang `NpgsqlBinaryImporter` COPY Binary).
- **Thực nghiệm Downtime đo lường được**:
  - Thời gian nạp dữ liệu ETL (8,888 dòng / 76 bảng): **~3.7 giây**.
  - Thời gian đối soát toàn diện (Row counts, 85 FKs, 43 Sequences, 37 Checksums SHA-256, 7 Bảng mẫu): **~0.45 giây**.
  - Thời gian restart API service & health check: **~10 - 15 giây**.
  - **Tổng cửa sổ bảo trì ước tính (Maintenance Window)**: **~5 - 10 phút** (bao gồm buffer thời gian sao lưu và kiểm tra thủ công).

---

## 2. Tiêu chí Go / No-Go

| STT | Hạng mục kiểm tra | Tiêu chí Go (Tiếp tục) | Tiêu chí No-Go (Kích hoạt Rollback) |
|:---:|---|---|---|
| 1 | **Bản sao lưu SQL Server** | Đã tạo backup `.bak` thành công và kiểm tra file hợp lệ. | Chưa có backup hoặc backup bị lỗi. |
| 2 | **PostgreSQL Target Schema** | EF Core migration `Initial_PostgreSql` đã chạy đủ 120 bảng, trigger `TR_BattleSessions_ImmutableFormationSnapshot` và extension `citext` hoạt động. | Migration đích thất bại hoặc thiếu bảng/trigger. |
| 3 | **Trạng thái Nạp ETL** | 100% bảng nạp thành công, 0 lỗi kiểu dữ liệu. | Bất kỳ bảng nào báo lỗi COPY hoặc gián đoạn. |
| 4 | **Đối soát Số lượng Dòng** | 76/76 bảng ứng dụng khớp 100% số lượng bản ghi với SQL Server. | Lệch dù chỉ 1 dòng trên bất kỳ bảng ứng dụng nào. |
| 5 | **Ràng buộc Khoá Ngoại** | 0 bản ghi mồ côi (Total Orphans: 0) trên 85 FKs. | Phát hiện bản ghi mồ côi (`Orphans > 0`). |
| 6 | **Identity Sequences** | 43/43 sequences có `last_value >= MAX(Id)`. | Bất kỳ sequence nào có `last_value < MAX(Id)`. |
| 7 | **Mã băm SHA-256** | 37/37 bảng có dữ liệu khớp SHA-256 checksum 100%. | Sai lệch checksum mà không có giải trình kỹ thuật. |
| 8 | **Smoke Test Ứng dụng** | 4/4 smoke test tự động pass (Auth case-insensitive, tìm kiếm từ vựng, trigger ADR-004, xmin concurrency). | API không khởi động được hoặc fail smoke test. |

---

## 3. Quy trình Thực hiện Cutover (Step-by-Step)

```mermaid
flowchart TD
    A["1. Bật Maintenance Mode (Khóa ghi người dùng)"] --> B["2. Tạo Full Backup SQL Server"]
    B --> C["3. Khởi chạy PostgreSQL & Migrate Schema"]
    C --> D["4. Chạy ETL Tool (WordSoul.DataMigration)"]
    D --> E{"5. Kiểm tra Tiêu chí Go / No-Go"}
    E -- "Go (100% Pass)" --> F["6. Cập nhật cấu hình Database:Provider = PostgreSql"]
    F --> G["7. Khởi động lại API & Kiểm tra Health Check"]
    G --> H["8. Tắt Maintenance Mode - Mở dịch vụ"]
    E -- "No-Go (Có lỗi)" --> R["KÍCH HOẠT QUY TRÌNH ROLLBACK"]
```

### Bước 1: Kích hoạt Maintenance Mode (Cửa sổ Bảo trì)
- Thông báo bảo trì trên giao diện người dùng / CDN / Load Balancer.
- Đặt API sang chế độ Read-Only hoặc dừng tiếp nhận traffic người dùng:
  ```bash
  # Tạm dừng service API hoặc định tuyến traffic sang trang bảo trì
  az containerapp stop --name wordsoul-api --resource-group wordsoul-prod-rg
  ```

### Bước 2: Tạo Full Backup SQL Server Nguồn
- Thực hiện sao lưu SQL Server ngay trước thời điểm di chuyển:
  ```sql
  BACKUP DATABASE [wordsoul-db]
  TO DISK = 'C:\Backups\wordsoul-pre-cutover.bak'
  WITH FORMAT, INIT, COMPRESSION;
  ```

### Bước 3: Đảm bảo Schema đích PostgreSQL đã sẵn sàng
- Khởi chạy PostgreSQL 17 và áp dụng migration baseline:
  ```bash
  dotnet ef database update --project WordSoul.Infrastructure.PostgreSql --startup-project WordSoul.Api
  ```
- Kiểm tra trigger ADR-004 đã được tạo:
  ```bash
  psql -U wordsoul -d wordsoul_dev -c "SELECT tgname FROM pg_trigger WHERE tgname = 'TR_BattleSessions_ImmutableFormationSnapshot';"
  ```

### Bước 4: Thực thi Công cụ Di chuyển Dữ liệu và Đối soát
- Chạy công cụ di chuyển dữ liệu chính thức:
  ```bash
  dotnet run --project tools/WordSoul.DataMigration/WordSoul.DataMigration.csproj -- \
    --sql-conn "Server=tcp:sql-server.database.windows.net,1433;Database=wordsoul-db;User ID=wordsoul_ro;Password=***;ApplicationIntent=ReadOnly;" \
    --pg-conn "Host=postgres.postgres.database.azure.com;Port=5432;Database=wordsoul_prod;Username=wordsoul_admin;Password=***;SslMode=Require;"
  ```
- Công cụ sẽ tự động:
  1. Truncate sạch các bảng đích (ngoại trừ bảng lịch sử migration `__EFMigrationsHistory`).
  2. Bật `session_replication_role = replica`.
  3. COPY Binary 76 bảng theo thứ tự topo.
  4. Reset 43 sequences theo `MAX(Id)` và chạy `VACUUM ANALYZE`.
  5. Đối soát 5 tầng và xuất báo cáo `artifacts/migration-audit-report.md`.
  6. Chạy 4 bài smoke test tự động trên database PostgreSQL vừa nạp.

### Bước 5: Đánh giá Tiêu chí Go / No-Go
- Mở và đối chiếu kỹ báo cáo `artifacts/migration-audit-report.md`.
- Nếu toàn bộ 8 tiêu chí tại Mục 2 đạt: **Quyết định GO**.
- Nếu có bất kỳ lỗi nào không thể khắc phục trong 5 phút: **Quyết định NO-GO** -> Sang Mục 4.

### Bước 6: Chuyển đổi Cấu hình Hệ thống sang PostgreSQL
- Cập nhật biến môi trường / `appsettings.Production.json` của API:
  ```json
  {
    "Database": {
      "Provider": "PostgreSql"
    },
    "ConnectionStrings": {
      "PostgreSqlConnection": "Host=postgres.postgres.database.azure.com;Port=5432;Database=wordsoul_prod;Username=wordsoul_admin;Password=***;SslMode=Require;"
    }
  }
  ```

### Bước 7: Khởi động lại API và Xác nhận Trạng thái Hoạt động
- Khởi động lại API service:
  ```bash
  az containerapp start --name wordsoul-api --resource-group wordsoul-prod-rg
  ```
- Kiểm tra endpoint `/health`:
  ```bash
  curl -i https://api.wordsoul.app/health
  # Kỳ vọng HTTP 200 OK
  ```

### Bước 8: Tắt Maintenance Mode
- Mở lại lưu lượng cho người dùng bình thường.
- Theo dõi log ứng dụng (Application Insights / Grafana / Serilog) trong 60 phút đầu tiên.

---

## 4. Kịch bản Khôi phục Khẩn cấp (Rollback Plan)

Trong trường hợp xảy ra sự cố không mong muốn trong quá trình cutover hoặc trong vòng 24h đầu tiên:

> [!IMPORTANT]
> Do SQL Server nguồn trong toàn bộ quá trình di chuyển chỉ được kết nối với cờ **`ApplicationIntent=ReadOnly`**, dữ liệu trên SQL Server **hoàn toàn nguyên vẹn 100%** và không bị thay đổi.

### Các bước Rollback ngay lập tức (< 2 phút):
1. **Cập nhật lại Provider về SQL Server**:
   ```json
   {
     "Database": {
       "Provider": "SqlServer"
     }
   }
   ```
2. **Khởi động lại API Service**:
   ```bash
   az containerapp restart --name wordsoul-api --resource-group wordsoul-prod-rg
   ```
3. **Kiểm tra Health Check**:
   Xác nhận API kết nối lại SQL Server và các chức năng hoạt động bình thường.
4. **Mở lại giao diện**: Tắt thông báo bảo trì.
5. **Điều tra nguyên nhân**: Thu thập file log và báo cáo đối soát tại `artifacts/migration-audit-report.md` để phân tích root cause trước khi lên lịch chuyển đổi lại.

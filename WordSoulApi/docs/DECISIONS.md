# Architecture Decision Records (ADR)

Tập hợp các quyết định kiến trúc cốt lõi có hiệu lực lâu dài của hệ sinh thái **WordSoul (Vocamon)**.

> [!NOTE]
> Toàn bộ hơn 530 quyết định và biên bản lịch sử chi tiết từ các giai đoạn trước đã được lưu trữ an toàn tại [`docs/archive/DECISIONS_LEGACY.md`](./archive/DECISIONS_LEGACY.md).

---

## Danh mục Quyết định Kiến trúc

| Mã ADR | Tiêu đề | Trạng thái | Ngày duyệt | Phạm vi ảnh hưởng |
|---|---|---|---|---|
| **ADR-001** | Chuẩn hóa nền tảng Backend lên .NET 10 LTS (`net10.0`) | **Đã áp dụng** | 2026-11-10 | Toàn bộ Solution Backend |
| **ADR-002** | Ứng dụng Thuật toán SuperMemo-2 (SM-2) cho chu kỳ ôn tập SRS | **Đã áp dụng** | 2026-09-01 | `WordSoul.Domain`, SRS Engine |
| **ADR-003** | Khóa bất biến Đội hình thi đấu bằng Snapshot SHA-256 Digest | **Đã áp dụng** | 2026-09-07 | `BattleSessions`, Đấu trường |
| **ADR-004** | Sử dụng Database Trigger và khai báo `HasTrigger` trong EF Core | **Đã áp dụng** | 2026-11-10 | EF Core, SQL Server Persistence |
| **ADR-005** | Nguyên tắc Server-side Source of Truth cho toàn bộ chỉ số Game | **Đã áp dụng** | 2026-08-15 | Combat, Pet, Leveling, Quests |
| **ADR-006** | Chuẩn hóa Phản hồi Lỗi qua RFC 7807 Problem Details | **Đã áp dụng** | 2026-08-20 | `WordSoul.Api`, Middleware |
| **ADR-007** | Phân định ranh giới giữa SQL Server (Bền vững) và Redis (Tạm thời) | **Đã áp dụng** | 2026-09-03 | Infrastructure, Caching, Limiting |
| **ADR-008** | Chuẩn hóa kiến trúc Frontend theo mô hình Grimoire Book OS & 3 tầng không gian | **Đã phê duyệt hướng** | 2026-11-12 | `wordsoul-app` (UI/UX, Routing, i18n) |
| **ADR-009** | Hỗ trợ song song hai Database Provider (SQL Server & PostgreSQL) | **Đã áp dụng** | 2026-11-18 | Infrastructure, Persistence, Api |
| **ADR-010** | Tách riêng Migration Assembly cho PostgreSQL (`WordSoul.Infrastructure.PostgreSql`) và Chiến lược Case-Insensitive với `citext` | **Đã áp dụng** | 2026-11-18 | Infrastructure, PostgreSQL Migration |
| **ADR-011** | Di chuyển dữ liệu bằng C# ETL COPY Binary, chuẩn hóa Múi giờ và Đối soát Toàn diện SQL Server → PostgreSQL | **Đã áp dụng** | 2026-11-19 | Data Migration, Tooling, Operations |
| **ADR-013** | Clean-Deploy Idempotent Bootstrap, Tách Chế độ Thưởng Bộ Từ vựng (`AutoAvailable`/`Manual`) & Bulk API Đa Database | **Đã áp dụng** | 2026-11-27 | `WordSoul.Api`, `Application`, `Infrastructure`, `wordsoul-admin` |

---

### ADR-001: Chuẩn hóa nền tảng Backend lên .NET 10 LTS (`net10.0`)

- **Bối cảnh**: Dự án trước đó sử dụng .NET 9 (Standard-Term Support - STS) chuẩn bị hết hạn hỗ trợ. Dự án cần nền tảng dài hạn (LTS) ổn định, hiệu năng cao và bảo mật.
- **Quyết định**: Nâng cấp toàn bộ 6 dự án C# (`WordSoul.Domain`, `WordSoul.Application`, `WordSoul.Infrastructure`, `WordSoul.Api`, `WordSoul.Tests`, `WordSoul.IntegrationTests`) lên target framework `net10.0`, SDK `10.0.300`, EF Core `10.0.14`, ASP.NET Core `10.0.14`.
- **Hệ quả**: Toàn bộ 1,119 test tự động chạy và vượt qua; tận dụng C# 13/14 language features; hỗ trợ dài hạn đến cuối năm 2028.

---

### ADR-002: Ứng dụng Thuật toán SuperMemo-2 (SM-2) cho chu kỳ ôn tập SRS

- **Bối cảnh**: Việc học từ vựng đòi hỏi phương pháp lặp lại có khoảng cách (Spaced Repetition System) đã được chứng minh khoa học để chống lại đường cong quên lãng (Ebbinghaus Forgetting Curve).
- **Quyết định**: Triển khai thuật toán SuperMemo-2 kinh điển trong `SRSAlgorithm.cs`:
  - Người học tự đánh giá chất lượng phản xạ câu trả lời từ $0$ đến $5$ ($q$).
  - Nếu $q \ge 3$, từ được tính là nhớ: Khoảng cách ôn tập kế tiếp $I(n) = 1$ ngày (lần 1), $6$ ngày (lần 2), và $I(n-1) \times EF$ (các lần sau).
  - Hệ số dễ nhớ: $EF' = EF + (0.1 - (5 - q) \times (0.08 + (5 - q) \times 0.02))$, chặn dưới tại $1.3$.
  - Nếu $q < 3$, lặp lại chu kỳ từ đầu ($n = 0, I = 1$).
- **Hệ quả**: Trải nghiệm học tập cá nhân hóa, tối ưu hóa thời gian ôn tập cho từng từ vựng của mỗi người học.

---

### ADR-003: Khóa bất biến Đội hình thi đấu bằng Snapshot SHA-256 Digest

- **Bối cảnh**: Trong game đấu trường PvP/PvE, cần ngăn chặn gian lận tráo đổi Pet, thay đổi level/trang bị hoặc chỉnh sửa chỉ số HP/Attack giữa trận đấu.
- **Quyết định**: 
  - Tại thời điểm bắt đầu trận (`IN_PROGRESS`), toàn bộ 6 Pet của 2 bên được tuần tự hóa thành chuỗi JSON chính tắc và tạo mã băm SHA-256 (`FormationSnapshotDigest`).
  - Ghi nhận `FormationSnapshotJson`, `FormationSnapshotDigest`, `FormationSnapshotVersion` vào `BattleSessions`.
  - Nếu trận đấu kết thúc hoặc hết hạn trước khi bắt đầu (tại `MatchInit`), điền các giá trị ranh giới an toàn (`UNINITIALIZED`) để đảm bảo toàn vẹn dữ liệu.
- **Hệ quả**: Bất kỳ sự thay đổi nào trên thuộc tính snapshot sau khi trận bắt đầu sẽ bị từ chối; hệ thống fail-closed nếu dữ liệu không khớp mã băm.

---

### ADR-004: Sử dụng Database Trigger và khai báo `HasTrigger` trong EF Core

- **Bối cảnh**: Check constraint của SQL Server không thể kiểm tra lịch sử giá trị cũ trước khi update. Để ngăn chặn việc sửa đổi các trường snapshot của phiên đấu, hệ thống sử dụng trigger `TR_BattleSessions_ImmutableFormationSnapshot`. Tuy nhiên, EF Core 7+ mặc định tạo mệnh đề `OUTPUT` cho các lệnh UPDATE/DELETE, gây xung đột `SqlException (334)` với bảng có trigger trong SQL Server.
- **Quyết định**: 
  - Đăng ký rõ ràng `table.HasTrigger("TR_BattleSessions_ImmutableFormationSnapshot")` trong cấu hình Fluent API của `WordSoulDbContext` và `WordSoulDbContextModelSnapshot`.
- **Hệ quả**: EF Core tự động chuyển sang sử dụng câu lệnh `SET NOCOUNT ON; UPDATE ...; SELECT @@ROWCOUNT;` khi thao tác trên bảng `BattleSessions`, triệt tiêu hoàn toàn xung đột runtime.

---

### ADR-005: Nguyên tắc Server-side Source of Truth cho toàn bộ chỉ số Game

- **Bối cảnh**: Ứng dụng client (Web, Mobile) chạy trên thiết bị người dùng có nguy cơ bị can thiệp qua devtools hoặc modded clients.
- **Quyết định**:
  - Tuyệt đối không tin tưởng bất kỳ tính toán điểm số, kinh nghiệm (EXP), số lượng vật phẩm hay sát thương nào do client gửi lên.
  - Client chỉ gửi dữ liệu hành động thô (Mã câu trả lời, thời điểm click).
  - Toàn bộ việc chấm điểm, trừ HP đối thủ, tính combo phản xạ, tăng cấp độ Pet và cộng vật phẩm thưởng đều được thực thi và xác nhận tại Backend Service.
- **Hệ quả**: Đảm bảo công bằng tuyệt đối trong thi đấu xếp hạng và bảo toàn tính toàn vẹn của nền kinh tế trong game.

---

### ADR-006: Chuẩn hóa Phản hồi Lỗi qua RFC 7807 Problem Details

- **Bối cảnh**: Hệ thống phục vụ đồng thời Web, Admin và Mobile. Cần định dạng phản hồi lỗi đồng nhất, có cấu trúc, dễ bóc tách và thân thiện với lập trình viên.
- **Quyết định**: Áp dụng chuẩn **RFC 7807 Problem Details for HTTP APIs** qua middleware `ApiProblemDetailsExceptionHandler`.
  - Phản hồi chứa các trường: `type`, `title`, `status`, `detail`, `instance`, và mã lỗi nghiệp vụ `code` (ví dụ: `ACTIVE_MATCH_EXISTS`, `INVALID_CREDENTIALS`).
  - Tuyệt đối không để lộ stack trace hoặc cấu trúc bảng database ra môi trường ngoài Development.
- **Hệ quả**: Tất cả các client dễ dàng hiển thị thông báo lỗi thân thiện cho người dùng dựa trên mã lỗi `code`.

---

### ADR-007: Phân định ranh giới giữa SQL Server và Redis

- **Bối cảnh**: Redis có tốc độ truy xuất cực cao nhưng chạy trên RAM và có rủi ro mất dữ liệu khi restart; SQL Server đảm bảo tính bền vững ACID.
- **Quyết định**:
  - **SQL Server (Durable Source of Truth)**: Lưu trữ toàn bộ dữ liệu quan hệ, tài khoản, từ vựng, sở hữu pet, điểm số, lịch sử học tập.
  - **Redis (Transient Cache & Coordination)**: Chỉ sử dụng cho Cache kết quả AI (`VocabularyAiCacheService`), Distributed Rate Limiter cho các API tốn phí, và Pub/Sub.
  - Nếu Redis gặp sự cố, hệ thống chuyển sang chế độ suy giảm (degraded mode) hoặc fallback bộ nhớ trong, không được làm hỏng dữ liệu gốc.
- **Hệ quả**: Đảm bảo an toàn dữ liệu 100%, đồng thời giữ được tốc độ phản hồi cao cho các tác vụ nhạy cảm hiệu năng.

---

### ADR-008: Chuẩn hóa kiến trúc Frontend theo mô hình Grimoire Book OS & 3 tầng không gian

- **Bối cảnh**: Giao diện web hiện tại của `wordsoul-app` mang tính "chức năng thuần túy", thiếu bản sắc nghệ thuật kết nối giữa việc học từ vựng và thu phục sinh vật; thanh Header cố định gây trùng lặp điều hướng và tình trạng tab lồng tab.
- **Quyết định**:
  - Áp dụng **Grimoire Book OS** làm giao diện trung tâm với 2 chế độ **Daylight Parchment / Midnight Grimoire**, loại bỏ thanh Header truyền thống bên trong Sổ và tổ chức nội dung thành **5 Chương cặp trang đôi (Master–Detail)** kèm 1 cột 5 tai chỉ mục cố định bên mép phải.
  - Chuẩn hóa **mạch cốt truyện 5 bước** từ Landing `/` ➔ Tiếp xúc thực địa (`Prof. Lexi` & `TrialQuiz`) ➔ Thu phục bạn đầu tiên & nhận Sổ Thực Địa (`StarterPicker`) ➔ Bìa Sổ đóng kín (`Register`/`Login` có nameplate và huy hiệu starter) ➔ Mở bìa vào trong Sổ (`/home`).
  - Phân tách hệ thống thành **3 tầng không gian** (Lớp 0 Cổng vào & Bìa, Lớp 1 Bên trong Sổ `BookShellLayout`, Lớp 2 Thực địa & Đấu trường toàn màn hình) và giữ nguyên quy tắc chứa tối đa 5–6 tai bookmark ngoài khi mở rộng tính năng (`ROADMAP.md` / `TASKS.md`).
  - Đặc tả đầy đủ được lưu trữ tại [`UI_GRIMOIRE_SYSTEM.md`](./UI_GRIMOIRE_SYSTEM.md).
- **Hệ quả**: Giữ nguyên toàn bộ tầng dịch vụ, API client, SignalR (`BattleHub`), Auth và cấu trúc clean code của `wordsoul-app`, chỉ tái cấu trúc có kiểm soát ở tầng Layout/UI/Routing/i18n.

---

### ADR-009: Hỗ trợ song song hai Database Provider (SQL Server & PostgreSQL)

- **Bối cảnh**: Hệ thống WordSoul đang sử dụng SQL Server LocalDB cho phát triển và Azure SQL/SQL Server cho production. Dự án cần lộ trình chuyển đổi sang PostgreSQL (Npgsql) để tối ưu chi phí hạ tầng, thuận tiện container hóa môi trường cross-platform (Docker) và tích hợp extension `pgvector` cho tính năng AI Vocabulary Embeddings, mà không được làm gián đoạn đường chạy SQL Server hiện có.
- **Quyết định**:
  - Cấu hình provider động tại `WordSoul.Api/Program.cs` thông qua cấu hình `Database:Provider` (`SqlServer` | `PostgreSql`). Mặc định giữ nguyên SQL Server.
  - Trừu tượng hóa khóa ứng dụng phân tán qua `IDbTransactionLockProvider`: SQL Server dùng `sys.sp_getapplock`, PostgreSQL dùng `pg_advisory_xact_lock(hashtextextended(@resource, 0))`, môi trường test/SQLite no-op an toàn.
  - Quản lý tương tranh lạc quan: SQL Server dùng `RowVersion.IsRowVersion()`, PostgreSQL map `xmin` system column làm Concurrency Token tự động, SQLite test giữ `ValueGeneratedNever()`.
  - Tự động chuẩn hóa cú pháp Filtered Index & Check Constraint qua `SqlDialectHelper` (chuyển đổi `[Col]` ➔ `"Col"` và `= 1` ➔ `= TRUE` cho cột boolean).
  - Chuẩn hóa toàn bộ `DateTime` sang `DateTime.UtcNow`, kèm EF Core UTC ValueConverter khi chạy trên PostgreSQL.
- **Hệ quả**: Hệ thống có khả năng chuyển đổi mượt mà giữa SQL Server và PostgreSQL chỉ bằng 1 dòng cấu hình, toàn bộ 145 integration tests SQLite và các unit tests đều giữ nguyên 100% pass rate.

---

### ADR-010: Tách riêng Migration Assembly cho PostgreSQL (`WordSoul.Infrastructure.PostgreSql`) và Chiến lược Case-Insensitive với `citext`

- **Bối cảnh**: 
  - EF Core quản lý migrations dựa trên assembly và kiểu DbContext. Nếu lưu chung migrations của PostgreSQL cùng assembly `WordSoul.Infrastructure` với 110 migrations hiện có của SQL Server, EF Core sẽ phát hiện cả 2 bộ migration gây xung đột hoặc áp dụng nhầm phiên bản.
  - SQL Server mặc định case-insensitive (`SQL_Latin1_General_CP1_CI_AS`), trong khi PostgreSQL mặc định case-sensitive (`C` / `en_US`). Kiểm chứng thực tế trên PostgreSQL 17 cho thấy: phương án ICU nondeterministic collation thất bại với toán tử `LIKE` (`ERROR: nondeterministic collations are not supported for LIKE`), gây lỗi runtime với các truy vấn LINQ `.Contains()`.
  - Thuộc tính concurrency token `xmin` của PostgreSQL là system column tự động có sẵn trên mọi bảng, nhưng generator của EF Core lại scaffold thuộc tính này thành cột vật lý `xmin = table.Column<uint>(...)` trong `CreateTable`, dẫn đến lỗi xung đột system column name khi apply.
- **Quyết định**:
  1. **Tách riêng Migration Assembly**: Tạo project `WordSoul.Infrastructure.PostgreSql` độc lập chứa toàn bộ migrations, `WordSoulDbContextModelSnapshot`, và `IDesignTimeDbContextFactory<WordSoulDbContext>` (`PostgreSqlWordSoulDbContextFactory`). Tại composition root (`Program.cs`), cấu hình linh hoạt:
     - SQL Server: `b.MigrationsAssembly("WordSoul.Infrastructure")`
     - PostgreSQL: `b.MigrationsAssembly("WordSoul.Infrastructure.PostgreSql")`
  2. **Quản lý Concurrency Token `xmin`**:
     - Trong `WordSoulDbContext`, cấu hình shadow property: `modelBuilder.Entity<TEntity>().Property<uint>("xmin").IsRowVersion();`.
     - Trong file migration sinh ra, loại bỏ định nghĩa cột vật lý `xmin = table.Column<uint>(...)` ở 8 bảng có concurrency token, giữ lại mapping trong `ModelSnapshot`. EF Core tự động đưa `xmin` vào mệnh đề `WHERE "xmin" = @p` khi UPDATE/DELETE và kích hoạt `DbUpdateConcurrencyException` khi có xung đột dữ liệu.
  3. **Chiến lược Case-Insensitive với extension `citext`**:
     - Kích hoạt extension `citext` qua `modelBuilder.HasPostgresExtension("citext")` ở nhánh PostgreSQL.
     - Cấu hình kiểu dữ liệu `citext` cho các trường nhạy cảm chữ hoa/thường: `Users.Email`, `Users.Username`, `Vocabularies.Word`, `VocabularySets.Title`, `Pets.Name`, `UserGroups.Name`.
     - Spike thực tế chứng minh `citext` hỗ trợ trơn tru cả toán tử `=`, `LIKE` (cho LINQ `.Contains()`), và unique constraint không phân biệt hoa thường mà không cần sửa đổi Domain/Application layer.
  4. **Tích hợp Trigger ADR-004**:
     - Tích hợp hàm PL/pgSQL `tr_battlesessions_immutableformationsnapshot()` và trigger `TR_BattleSessions_ImmutableFormationSnapshot` vào `migrationBuilder.Sql(...)` trong `Up()` và DROP tương ứng trong `Down()`.
- **Hệ quả**:
  - Tách bạch hoàn toàn lịch sử và pipeline migration giữa SQL Server và PostgreSQL.
  - Đảm bảo tính toàn vẹn dữ liệu bất biến của snapshot đội hình thi đấu (`BattleSessions`) sau trạng thái `MATCH_INIT`.
  - Mọi truy vấn tra cứu người dùng, từ vựng và bộ thẻ hoạt động nhất quán, bảo toàn 100% bộ test hiện tại (998 unit tests + 145 SQLite integration tests).

---

### ADR-011: Di chuyển dữ liệu bằng C# ETL COPY Binary, chuẩn hóa Múi giờ và Đối soát Toàn diện SQL Server → PostgreSQL

- **Bối cảnh**:
  - Sau Giai đoạn 1 (hỗ trợ provider song song) và Giai đoạn 2 (baseline migration PostgreSQL 120 bảng độc lập), cơ sở dữ liệu đích PostgreSQL đã có đầy đủ schema, bảng, index, extension `citext` và trigger ADR-004. Cần di chuyển toàn bộ dữ liệu thực tế từ SQL Server sang PostgreSQL bảo đảm:
    1. SQL Server là nguồn chỉ đọc (`ApplicationIntent=ReadOnly`), tuyệt đối không sửa đổi hay gây lock kéo dài trên database nguồn.
    2. Không dùng công cụ tự sinh schema bên ngoài (như `pgloader`) do khó cài đặt trên môi trường Windows và tiềm ẩn rủi ro sai lệch kiểu dữ liệu so với EF Core ModelSnapshot.
    3. Xử lý các khác biệt engine: Topological sorting 85 khoá ngoại, bảng tự tham chiếu (`GymLeaders`, `Vocabularies`), cột `RowVersion` (`rowversion` vs system column `xmin`), chuẩn hóa múi giờ `DateTime`, đồng bộ giá trị sequence định danh (`IDENTITY` vs `SEQUENCE`).
    4. Đối soát và kiểm chứng tự động 100% trước khi cutover.
- **Quyết định**:
  1. **Xây dựng công cụ ETL chuyên biệt (`tools/WordSoul.DataMigration`)**:
     - Viết bằng C# (.NET 10), sử dụng `SqlDataReader` truyền luồng (streaming) dữ liệu từ SQL Server trực tiếp sang PostgreSQL qua `NpgsqlBinaryImporter` (`COPY ... FROM STDIN (FORMAT BINARY)`).
     - Định tuyến cột và kiểu dữ liệu hoàn toàn dựa trên metadata EF Core và thông tin hệ thống `information_schema` / `sys.columns`, đạt tốc độ truyền tải cực cao (~8,888 dòng trong 3.7 giây).
     - Hỗ trợ đầy đủ các flag dòng lệnh: `--dry-run` (quét và kiểm tra lỗi không ghi), `--verify-only` (chỉ đối soát dữ liệu), `--sql-conn`, `--pg-conn`.
  2. **Topological Sorter & Quản lý Ràng buộc Toàn vẹn**:
     - Ứng dụng thuật toán Kahn để sắp xếp thứ tự nạp 77 bảng theo đồ thị phụ thuộc khoá ngoại.
     - Bỏ qua các chu trình tự tham chiếu (`GymLeaders`, `Vocabularies`) trong quá trình sắp xếp topo, kết hợp kích hoạt chế độ `SET session_replication_role = replica;` ở cấp session PostgreSQL trong suốt quá trình bulk copy và hoàn trả `DEFAULT` ngay sau khi hoàn tất.
  3. **Chuẩn hóa Kiểu Dữ liệu và Múi giờ**:
     - `Items.CreatedDate`: Do các bản ghi cũ của bảng `Items` được ghi nhận theo giờ máy chủ nội bộ (UTC+7 / Vietnam Time), ETL chuyển đổi tường minh từ UTC+7 sang UTC (`TimeZoneInfo.ConvertTimeToUtc`).
     - Các cột `DateTime` khác: Toàn bộ được định danh `DateTimeKind.Utc` trước khi ghi vào kiểu `timestamptz`.
     - `RowVersion`: Bỏ qua hoàn toàn trong luồng copy; PostgreSQL sử dụng cột hệ thống `xmin` tự sinh.
     - Cột JSON: Giữ nguyên chuỗi định dạng văn bản nguyên bản (`text`) trong schema để không làm thay đổi mã băm SHA-256 (`FormationSnapshotDigest`).
     - Ký tự rỗng `\0`: Quét và làm sạch tự động trước khi ghi vào PostgreSQL để tránh lỗi `unsupported null character`.
  4. **Cập nhật Sequence và Tối ưu hóa**:
     - Reset toàn bộ 43 identity sequences trong PostgreSQL về giá trị lớn nhất hiện có: `SELECT setval(seq, COALESCE(MAX(id), 1), MAX(id) IS NOT NULL)`.
     - Thực thi `VACUUM ANALYZE` toàn bộ database sau khi hoàn tất nạp dữ liệu.
  5. **Quy trình Đối soát Tự động 5 Tầng (`DataReconciler`)**:
     - Tầng 1: So khớp số lượng dòng 1:1 trên toàn bộ 77 bảng.
     - Tầng 2: Kiểm tra 0 bản ghi mồ côi (orphan records) trên toàn bộ 85 ràng buộc khoá ngoại.
     - Tầng 3: Kiểm tra tính hợp lệ của 43 sequences (`last_value >= MAX(Id)`).
     - Tầng 4: So khớp mã băm SHA-256 các cột nghiệp vụ (sắp xếp deterministic, cast UUID của SQL Server sang `VARCHAR(36)` để đồng nhất thứ tự từ vựng học với PostgreSQL).
     - Tầng 5: Lấy mẫu ngẫu nhiên 200 dòng trên 7 bảng nghiệp vụ cốt lõi (`Users`, `Vocabularies`, `UserOwnedPets`, `UserItems`, `BattleSessions`, `SetRewardConfigurations`, `SystemConfigurations`) và so sánh từng trường.
- **Hệ quả**:
  - Di chuyển thành công 8,888 dòng trên 76 bảng ứng dụng trong 3.71 giây.
  - Báo cáo đối soát độc lập (`artifacts/migration-audit-report.md`) đạt 100% khớp: 76/76 bảng khớp số dòng, 0 orphan FK, 43/43 sequence hợp lệ, 37/37 bảng có dữ liệu khớp mã băm SHA-256, 7/7 bảng mẫu khớp 100%.
  - Bộ smoke test chạy thực tế trên PostgreSQL container vượt qua toàn bộ 4 hành vi quan trọng: Đăng nhập case-insensitive (`citext`), tìm kiếm từ vựng (`Contains` / `ILIKE`), trigger bất biến ADR-004 (`BattleSessions`), và concurrency token `xmin` (`SetRewardConfigurations`).

---

### ADR-012: Chiến lược Triển khai Gói Miễn phí trên Neon & Render, Ẩn danh hóa Dữ liệu và Kiểm thử Toàn diện PostgreSQL

- **Bối cảnh**:
  - Dự án WordSoul hiện chưa có môi trường production thật và không có dữ liệu người dùng thật. Nhu cầu cốt lõi là triển khai hệ thống Web API và cơ sở dữ liệu lên cloud hoàn toàn miễn phí 100% (0$), không bắt buộc nhập thẻ tín dụng, mà vẫn bảo đảm tính toàn vẹn của ứng dụng Clean Architecture (.NET 10).
  - Cần lựa chọn nhà cung cấp dịch vụ cloud phù hợp theo khảo sát thực tế (tháng 11/2026):
    - Đánh giá Compute: Render Web Service (750h/tháng miễn phí, 512 MB RAM, Dockerfile, không yêu cầu thẻ tín dụng; idle sleep sau 15 phút, cold start ~50s) vs Koyeb (yêu cầu pre-authorization hold 29 USD trên thẻ tín dụng).
    - Đánh giá Database: Neon Serverless PostgreSQL (1 GB SSD, 100 CU-hours, Postgres 17, tích hợp sẵn PgBouncer pooler cổng 5432, tự động wake up trong ~500ms khi có kết nối, không hết hạn 30 ngày) vs Supabase (500 MB, tự động pause sau 7 ngày và bắt buộc phải đăng nhập dashboard bấm nút Resume bằng tay) vs Render PostgreSQL (tự động xóa vĩnh viễn DB sau 30 ngày).
    - Đánh giá Cache / Redis: Cấu hình `AbortOnConnectFail = false` để API tự động dùng in-memory fallback nếu không cấu hình Redis hoặc khi Redis mất kết nối; hỗ trợ kết nối Upstash Redis Free khi có nhu cầu.
  - Vấn đề bảo vệ quyền riêng tư (PII): Dữ liệu môi trường phát triển (LocalDB) có chứa email và tên thử nghiệm từ các lần test trước. Cần ngăn chặn tuyệt đối việc rò rỉ PII lên cloud.
  - Vấn đề kiểm thử và tính tương thích engine: Bộ integration test (145 tests) trước đây chỉ chạy trên SQLite. Cần mở rộng `TestDbContextFactory` hỗ trợ chạy song song 100% trên PostgreSQL container với cơ chế cô lập schema (`search_path`), đồng thời kiểm chứng các hành vi chuyên biệt của PostgreSQL: `pg_advisory_xact_lock` trên pooler, `citext` case-insensitivity, UTC timestamp round-trip và concurrency token `xmin`.
- **Quyết định**:
  1. **Lựa chọn Kiến trúc Triển khai Miễn phí (Neon + Render)**:
     - Lưu trữ Database trên **Neon PostgreSQL Free Tier**: 1 GB dung lượng (database hiện tại ~16 MB, chiếm 1.6%), Postgres 17, hỗ trợ extension `citext`, không yêu cầu thẻ tín dụng, không bị xóa sau 30 ngày, tự động wake up khi có traffic.
     - Triển khai Web API trên **Render Web Service Free Tier**: 512 MB RAM, ~0.1 vCPU, 750 giờ/tháng (đủ chạy 24/7 cho 1 service), deploy bằng Dockerfile, không yêu cầu thẻ tín dụng.
     - Xử lý Cold Start: Tích hợp endpoint `/health` kiểm tra đồng thời runtime và kết nối database (`CanConnectAsync`). Cung cấp hướng dẫn ping định kỳ 10 phút để giữ service luôn hoạt động.
  2. **Tách biệt Chuỗi Kết nối Runtime (Pooler) và Migration (Direct)**:
     - Định tuyến runtime queries qua chuỗi kết nối PgBouncer của Neon (`ConnectionStrings:PostgreSqlPooler`, có hậu tố `-pooler`).
     - Tự động fallback sang chuỗi trực tiếp (`ConnectionStrings:PostgreSqlDirect` hoặc `PostgreSqlConnection`) khi chạy `Database.MigrateAsync()` lúc khởi động ứng dụng, do PgBouncer transaction mode không hỗ trợ một số lệnh DDL phức tạp hoặc prepared statements dài.
     - Cấu hình Npgsql resiliency: `EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: 5s)` để chống chịu việc database thức dậy từ chế độ sleep.
     - Kiểm chứng bằng test thực tế: `pg_advisory_xact_lock` hoạt động hoàn hảo trong phạm vi transaction scope của PgBouncer transaction pooling (tự động giải phóng lock khi transaction kết thúc).
  3. **Ẩn danh hóa Dữ liệu (PII Anonymization) & Chế độ Seed-Only trong ETL**:
     - Bổ sung flag `--anonymize` vào `tools/WordSoul.DataMigration`: Tự động thay thế `Email` thành `demo_user_{id}@wordsoul.test`, `Username` thành `demo_user_{id}`, đồng thời xóa sạch `FcmToken`, `RefreshToken`, `ExternalLoginProvider` và `ExternalLoginProviderKey`.
     - Bổ sung flag `--seed-only`: Chỉ nạp dữ liệu danh mục tĩnh (từ vựng, pet, quest, cấu hình hệ thống), bỏ qua hoàn toàn người dùng và dữ liệu học tập cá nhân.
     - Khẳng định: Toàn bộ thư mục `artifacts/` và file log đều được loại trừ trong `.gitignore`, không chứa bí mật hay thông tin nhạy cảm.
  4. **Kiểm thử Đa Provider trên Bộ Test Tự động**:
     - Cải tiến `TestDbContextFactory` hỗ trợ biến môi trường `TEST_DB_PROVIDER=Sqlite|PostgreSql` (mặc định SQLite).
     - Đối với PostgreSQL: Áp dụng cơ chế cô lập schema theo từng test case (`SET search_path TO "test_{Guid}", public`), dùng chung 1 DbContext compiled model và 1 bounded connection pool (`MaxPoolSize = 40`), xóa sạch schema sau mỗi test mà không làm cạn kiệt connection pool của PostgreSQL.
     - Sửa đổi phương thức LINQ trong `PronunciationAttemptRepository.GetUserStatsAsync` để tương thích hoàn toàn cả 3 provider (SQLite, SQL Server, PostgreSQL) mà không ảnh hưởng Domain.
     - Viết mới bộ specialized tests trên PostgreSQL: Concurrency token `xmin` (8/8 bảng), Advisory lock (`pg_advisory_xact_lock`), `citext` search & unique constraint, UTC DateTime, và End-to-End smoke test 7 kịch bản.
  5. **Loại bỏ Các Hạng mục Không Cần thiết (No Bureaucracy)**:
     - Do hệ thống chưa có production và không có người dùng thật, các tài liệu runbook cutover/rollback, diễn tập production, backup PITR được đánh dấu là chưa áp dụng. Dữ liệu hiện tại được coi là dữ liệu mẫu (seed/demo).
- **Hệ quả**:
  - Toàn bộ 1,159 bài test (998 unit tests + 161 integration tests) pass 100% trên cả SQLite và PostgreSQL container (161/161 tests pass trên PostgreSQL trong 15 giây).
  - Không có bất kỳ regression nào từ commit gốc trước Giai đoạn 1 (`7ec960f`).
  - Hệ thống sẵn sàng triển khai cloud miễn phí 100% theo tài liệu hướng dẫn chi tiết tại `docs/DEPLOY_FREE.md`.

---

### ADR-013: Clean-Deploy Idempotent Bootstrap, Tách Chế độ Thưởng Bộ Từ vựng & Bulk API Đa Database

- **Bối cảnh**:
  - Khi deploy hệ thống lên một database hoàn toàn trống (PostgreSQL hoặc SQL Server mới), migration ban đầu thiếu tài khoản `SuperAdmin` và `CombatRulesetVersion` (khiến không thể đăng nhập admin hay khởi tạo trận đấu PvE/PvP trên PostgreSQL vì PostgreSQL migration không chạy SQL seed ruleset).
  - Việc tạo `VocabularySet` trước đây ép cứng đúng 21 `SetRewardPets` chia theo tỷ lệ 10 Common / 5 Uncommon / 3 Rare / 2 Epic / 1 Legendary, khiến admin không thể tạo bộ từ vựng trước khi có đủ 21 pet ở cả 5 độ hiếm; đồng thời `AuthService` mặc định tìm `StarterPetIds = {1, 4, 7}` gây lỗi hoặc bỏ trống trên DB mới nếu ID khác.
  - `wordsoul-admin` thiếu nhiều hợp đồng API mới (`Lifecycle`, `LongTermAchievementDefinitionPolicy`, `Gym` create/delete/3 Boss Pets, `CombatRulesets`) và chưa hỗ trợ tạo/nhập hàng loạt cho bất kỳ thực thể game nào.
- **Quyết định**:
  1. **Startup Bootstrap Idempotent qua Biến môi trường (`CleanDeployBootstrapService`)**: Tự động tạo `CombatRulesetVersion v1.0.0` active khi bảng `CombatRulesetVersions` trống trên mọi DB provider, và tạo tài khoản `SuperAdmin` ban đầu nếu chưa có `SuperAdmin` nào và cấu hình `Bootstrap:SuperAdmin:*` được cung cấp đầy đủ (không hardcode mật khẩu trong repo). Cung cấp `GET /api/admin/setup-readiness` & `POST /api/admin/bootstrap`.
  2. **Tách chế độ gán thưởng Pet cho Bộ từ vựng (`VocabularySetRewardAssignmentMode`)**: Giữ `AutoStrict21` làm mặc định nội bộ C# để bảo toàn hợp đồng các test cũ, bổ sung `AutoAvailable` (mặc định tại API controller cho trải nghiệm DB trống/thiếu pet, trả về `RewardPoolStatus` / `RewardPoolSummary`) và `Manual`. Đồng thời sửa `PetRepository.GetRandomPetsByRarityAsync` từ `.OrderBy(Guid.NewGuid())` sang shuffle in-memory chuẩn hóa đa DB.
  3. **Fallback Starter Pet Động (`AuthService.ResolveStarterPetAsync`)**: Thứ tự ưu tiên: `requestedStarterPetId` active ➔ cấu hình `StarterPetIds` / `{1,4,7}` active ➔ Pet `Common` gốc active bất kỳ ➔ Pet active bất kỳ ➔ bỏ qua an toàn với log cảnh báo nếu DB hoàn toàn chưa có Pet.
  4. **Bulk API Giao dịch + `DryRun` & Sửa lỗi đồng bộ Admin (`wordsoul-admin`)**: Cung cấp endpoint hàng loạt cho Pets (2-pass giải quyết chuỗi tiến hóa qua `TempKey`/`BaseFormKey`/`NextEvolutionKey`), Vocabularies (`Skip`/`Update`/`Fail` + gắn vào Set), Items, Quests, Achievements, Gyms (CRUD đủ + gắn 3 Boss Pets + DAG + Bulk), Users (kiểm soát RBAC Admin vs SuperAdmin) và Group Members, đi kèm Starter JSON Packs độc lập engine tại `Scripts/packs/*.json`.
- **Hệ quả**:
  - Có thể khởi dựng hệ thống từ DB 0 dòng lên trạng thái chơi học + đánh Gym hoàn chỉnh chỉ qua biến môi trường + `wordsoul-admin` (kiểm chứng bởi E2E test `CleanDeployZeroToPlayableTests`).
  - Bộ test đạt `1201/1201` unit tests (`WordSoul.Tests`) và `156/156` integration tests (`WordSoul.IntegrationTests`, filter `Category!=PostgreSql`), `wordsoul-admin` (26/26 routes) và `wordsoul-app` build sạch.

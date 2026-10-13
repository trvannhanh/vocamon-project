# Kiểm chứng local Giai đoạn C

Script không khởi động API hoặc gọi provider. Mặc định nó build, kiểm EF model, sinh SQL idempotent vào `obj/`, chạy test local và không cập nhật database. Các cờ provider/release gate bị tắt trong process script rồi được khôi phục khi kết thúc. `-ApplyMigrations` chỉ cho phép database test có tên bắt đầu bằng `WordSoul_PhaseC_`; không dùng database ứng dụng đang chứa dữ liệu.

## 1. Chuẩn bị dưới tài khoản của bạn

Mở PowerShell bằng tài khoản Windows `Nhanh\tranv` mà bạn đang dùng trong IDE. LocalDB của tài khoản sandbox là instance khác; không chạy lệnh cập nhật LocalDB từ tài khoản đó.

```powershell
Set-Location 'D:\NhanhWorkspace\vocamon-project\WordSoulApi'
dotnet --version
dotnet ef --version
sqllocaldb info
```

Cần .NET SDK 9, EF CLI đã có trên máy và SQL Server Express LocalDB. Nếu `sqllocaldb` chưa có hoặc danh sách không có `MSSQLLocalDB`, gửi lại thông báo lỗi/tên instance bạn có; không thay đổi database ứng dụng để thử nghiệm. Dependencies phải được restore trước khi chạy script (`dotnet restore WordSoulApi.sln` nếu máy chưa có).

## 2. Kiểm local và xem script migration

```powershell
.\Scripts\verify-phase-c-local.ps1
```

Nếu PowerShell báo `running scripts is disabled`, sau khi đọc script hãy chạy lệnh dưới đây. `RemoteSigned` chỉ áp dụng cho tiến trình PowerShell mới; không sửa chính sách toàn máy:

```powershell
powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\Scripts\verify-phase-c-local.ps1
```

EF CLI dùng factory riêng để kiểm model/sinh SQL mà không khởi tạo API hoặc phụ thuộc Redis/provider. Mọi thao tác apply phải có `--connection` tới database test; script ở bước 3 tự truyền kết nối Windows Authentication đúng tên đã chọn.

Khi build, model và tests đều đạt, xem `obj\phase-c-idempotent.sql` trong IDE. File nằm trong thư mục build, không đưa vào Git. SQL sinh được chỉ chứng minh migration có thể render, chưa chứng minh đã áp thành công.

Script chạy toàn bộ unit tests rồi integration tests theo thứ tự để tránh tranh CPU trong test đo thời gian. Ba test ActivityLog khởi tạo/warm-up EF trước khi bấm giờ, chạy trong collection riêng và vẫn giữ ngưỡng 100/2000/3000 ms. Chúng dùng EF InMemory, chỉ là kiểm tra hiệu năng synthetic local, không chứng minh SLA SQL Server. Test còn kiểm đủ số bản ghi đã lưu để tránh coi việc không ghi dữ liệu là thành công.

Nếu thấy `100 sequential writes too slow` và thông báo `Local tests failed`, script đã dừng trước bước apply. Các dòng `warning CS...` không phải lỗi làm dừng trong trường hợp này. Sau khi có bản sửa test/script, chạy lại lệnh bình thường ở bước 3; không dùng `-SkipTests` để vượt lỗi chưa được kiểm chứng. Nếu lỗi đo thời gian vẫn còn, gửi dòng lỗi và kết quả lệnh riêng sau:

```powershell
dotnet test WordSoul.Tests/WordSoul.Tests.csproj --no-build --no-restore --filter FullyQualifiedName~ActivityLogServicePerformanceTests --verbosity normal
```

## 3. Áp migration vào database test riêng

Chỉ chạy bước này sau khi xem SQL và xác nhận tên database test sau đây chưa dùng cho dữ liệu ứng dụng:

```powershell
.\Scripts\verify-phase-c-local.ps1 -ApplyMigrations -DatabaseName 'WordSoul_PhaseC_Acceptance'
```

Nếu cần `RemoteSigned`, dùng cùng cách gọi ở bước 2 và thêm `-ApplyMigrations -DatabaseName 'WordSoul_PhaseC_Acceptance'` vào cuối lệnh.

EF tạo database test nếu chưa có rồi áp các migration còn thiếu. Nếu instance khác `MSSQLLocalDB`, thêm `-LocalDbInstance 'TenInstance'`. Không thay connection string trong `appsettings` và không gửi file cấu hình/credential. Khi bị lỗi, dừng tại bước lỗi; không reset, xóa database hoặc sửa migration lịch sử để vượt lỗi.

Gửi lại kết quả build/test/model, thông báo migration apply thành công hoặc lỗi đã che thông tin nhạy cảm, và tên instance/database test. Đây là bằng chứng apply LocalDB; không thay kiểm concurrency bằng SQL Server nhiều process.

## 4. Kiểm SQL Server bằng hai tiến trình

Kết quả `sqlcmd` owner cung cấp ngày 2026-10-08 xác nhận database `WordSoul_PhaseC_Acceptance` có đủ ba migration `FixSessionSnapshotAndFinalization`, `AddSessionCompletionDeliveryRetry`, `AddSetMutationRuntime`. LocalDB có thể tự khởi động khi kết nối; trạng thái `Stopped` ở lệnh trước truy vấn không phủ định kết quả SQL đã thành công.

Trong PowerShell của `Nhanh\tranv`, chạy:

```powershell
Set-Location 'D:\NhanhWorkspace\vocamon-project\WordSoulApi'
powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\Scripts\verify-phase-c-sql.ps1 -DatabaseName 'WordSoul_PhaseC_Acceptance' -LocalDbInstance 'MSSQLLocalDB'
```

Script build harness rồi kiểm kết nối/migration trước khi thêm fixture synthetic với GUID riêng cho từng lần chạy. Nó không áp migration, không reset/xóa database, không đọc `appsettings`, không khởi động API hoặc gọi provider. Các bản ghi test được giữ lại trong database test. Hai worker chạy ở cửa sổ ẩn, có barrier và timeout; khi lỗi script dừng và chỉ kết thúc các worker nó vừa tạo. Mặc định dùng cache memory; Redis chỉ được bật khi truyền `-RedisHost` rõ ràng ở bước 5.

Phạm vi kiểm:

- Rollback mutation phải bỏ cả pin snapshot, phiên bản set và outbox; hai mutation commit phải tạo đúng version 1/2 và giữ snapshot nội dung override cũ, thứ tự item, membership và SRS.
- Hai process đọc cùng concurrency token của một session item trước khi cùng ghi; kết quả phải có một `saved` và một `conflict`, progress chỉ tăng một lần.
- Hai process giao event version 2 trước version 1 rồi replay version 2 qua service thật; cuối cùng phải có đúng bốn inbox claim, hai cursor giữ version 2 và đủ ack M03/M04. Retry chỉ giới hạn cho lỗi CAS/deadlock/unique conflict đã nhận diện.

Kết quả mong đợi:

```text
SQL_SEED_ROLLBACK_AND_SNAPSHOT_PASS
SQL_MULTIPROCESS_PASS: CAS saved=1 conflict=1; inbox=4; cursor=2; snapshot/order/SRS preserved.
Receipt: ...\obj\phase-c-sql\<run-id>\summary.json
```

Gửi lại hai dòng `PASS` và nội dung `summary.json`. Nếu lỗi, gửi dòng lỗi và `*.stderr.log` trong thư mục run được in ra; không reset database để chạy lại. Mỗi lần chạy dùng fixture khác, nên có thể chạy lại sau khi sửa nguyên nhân lỗi.

Nếu bản script cũ báo `cas worker failed` nhưng hai file `cas-1.json`/`cas-2.json` có một `saved`, một `conflict` và stderr trống, đó là lỗi đọc exit code trong wrapper Windows PowerShell 5.1. Bản sửa giữ native process handle trước polling để đọc đúng exit code; lỗi exit khác 0 vẫn làm dừng script. Chạy lại lệnh ở bước 4 sau khi có bản sửa để thực hiện tiếp cả delivery và kiểm kết quả cuối. Lần chạy trước mới chứng minh seed/rollback/snapshot và CAS, chưa chứng minh toàn bộ harness.

Regression của wrapper chạy hai process thật trả exit 0/0 và 7/0, kiểm cả stdout/stderr, không kết nối SQL/Redis:

```powershell
powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\Scripts\test-phase-c-process.ps1
```

Lệnh mặc định ở bước 4 dùng **cache trong bộ nhớ riêng của mỗi process**. Kết quả này không chứng minh Redis, UI/SignalR, SLA/tải hoặc completion XP/reward/gym đa tiến trình. Các phép kiểm này còn riêng. Các test SQLite của harness chỉ kiểm fixture/guard/assertion, không được ghi nhận thành bằng chứng SQL Server.

## 5. Kiểm cache trên Redis test riêng

Trước khi chạy cần xác định host, port, Redis database (0–15), TLS/xác thực và cho phép namespace `phase-c:<run-id>:` trên endpoint test. Không lấy connection string Redis của ứng dụng thật. Chủ máy đã báo có Redis test riêng; endpoint/DB/TLS/xác thực vẫn cần xác định. Không suy kết quả TCP cũ ở `127.0.0.1:6379` thành tình trạng của endpoint khác.

Sau khi endpoint test được xác định, nhập host/port/database tại máy bạn rồi chạy:

```powershell
Set-Location 'D:\NhanhWorkspace\vocamon-project\WordSoulApi'
$phasecRedisHost = Read-Host 'Host Redis test (khong kem port/password)'
$phasecRedisPort = [int](Read-Host 'Port Redis test')
$phasecRedisDb = [int](Read-Host 'Redis database test (0-15)')
powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\Scripts\verify-phase-c-sql.ps1 -RedisHost $phasecRedisHost -RedisPort $phasecRedisPort -RedisDatabase $phasecRedisDb
```

Nếu dùng TLS, thêm `-RedisTls`. Nếu dùng Redis ACL, thêm `-RedisUser 'ten-user-test'`. Nếu cần mật khẩu, không nhập vào command line, file JSON, `appsettings` hoặc gửi trong chat. Trong cùng PowerShell, dùng secure prompt rồi truyền mật khẩu riêng qua môi trường process; thay lệnh gọi trong `try` bằng các tham số endpoint/TLS/user đã xác định:

```powershell
$phasecSecret = Read-Host 'Mat khau Redis test (khong gui vao chat)' -AsSecureString
$phasecSecretPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($phasecSecret)
$phasecPreviousSecret = [Environment]::GetEnvironmentVariable('WORDSOUL_PHASEC_REDIS_PASSWORD', 'Process')
try {
    [Environment]::SetEnvironmentVariable('WORDSOUL_PHASEC_REDIS_PASSWORD', [Runtime.InteropServices.Marshal]::PtrToStringBSTR($phasecSecretPointer), 'Process')
    powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\Scripts\verify-phase-c-sql.ps1 -RedisHost $phasecRedisHost -RedisPort $phasecRedisPort -RedisDatabase $phasecRedisDb -RedisRequirePassword
}
finally {
    [Environment]::SetEnvironmentVariable('WORDSOUL_PHASEC_REDIS_PASSWORD', $phasecPreviousSecret, 'Process')
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($phasecSecretPointer)
    $phasecSecret.Dispose()
    $phasecPreviousSecret = $null
}
```

Redis preflight ghi/đọc key đối chứng synthetic trước khi tạo fixture SQL. Sau seed, harness nạp cache bài học test; cả hai worker phải đọc được cùng nội dung trước barrier, rồi giao outbox qua `SetMutationDeliveryService` thật. Process kiểm cuối xác nhận cache bài học bị invalidation, key đối chứng giữ nguyên và các assertion SQL vẫn đạt. `InstanceName` bị cố định vào namespace GUID riêng; các key test có TTL 10 phút. Không dùng scan/flush/admin command, không đọc/xóa key ngoài namespace và không sửa cache ứng dụng.

Kết quả cần có cả `SQL_MULTIPROCESS_PASS`, `REDIS_MULTIPROCESS_PASS` và `summary.json` với `CacheNamespace` bắt đầu `phase-c:`. Gửi các dòng PASS và summary; không gửi credential hoặc `redis-test.json` chứa endpoint nội bộ nếu không cần. Nếu lỗi, gửi mã lỗi đã được rút gọn và stderr trong thư mục run; không reset SQL hoặc flush Redis. Script giữ fixture SQL; Redis key synthetic còn lại tự hết hạn.

Kết quả này chỉ chứng minh chia sẻ cache/invalidation hai process với endpoint test. Nó chưa chứng minh Redis outage/recovery thật, lease/rate-limit/SignalR, UI polling, SLA/tải hoặc completion XP/reward/gym. Test memory của helper chỉ kiểm guard và assertion, không thay bằng chứng Redis.

## 6. Các đầu vào kiểm chứng riêng

- SQL Server nhiều process: dùng database test riêng ở bước 3 hoặc một instance test cách ly; cung cấp server/database, không gửi mật khẩu. Harness chỉ được chạy sau khi endpoint test đã xác định và migration đã áp.
- Redis: phép thử TCP owner cung cấp ngày 2026-10-08 trả `False` cho `127.0.0.1:6379`; endpoint này chưa nhận kết nối. Có thể tiếp tục bước SQL ở trên mà chưa cần Redis. Kiểm Redis cần endpoint test riêng và phạm vi key test; không dùng cache đang phục vụ ứng dụng thật, không chạy `FLUSHALL`, `FLUSHDB` hoặc xóa key ngoài namespace test.
- Microphone/browser: kiểm permission grant/deny/revoke, ghi âm 0.5–6 giây, nghe lại, gửi và retry cùng lượt; browser tự chuyển recording sang WAV PCM. Decode/permission lỗi phải cho ghi lại và không tạo điểm. Không cần gửi hoặc lưu bản ghi cá nhân để báo kết quả.
- Staging/provider thật: tiếp tục giữ `C0-T002` bị chặn. Chỉ chạy sau khi release gate và môi trường được cho phép riêng; test với fake không chứng minh chất lượng giọng, fairness, chi phí hoặc provider thật.

Tình trạng task và bằng chứng đã chạy chỉ ghi ở [TASKS.md](../docs/TASKS.md).

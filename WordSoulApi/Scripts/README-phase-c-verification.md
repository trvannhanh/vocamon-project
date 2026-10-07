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

## 4. Các đầu vào kiểm chứng riêng

- SQL Server nhiều process: dùng database test riêng ở bước 3 hoặc một instance test cách ly; cung cấp server/database, không gửi mật khẩu. Harness chỉ được chạy sau khi endpoint test đã xác định và migration đã áp.
- Redis: cung cấp endpoint test riêng và phạm vi key test. Không dùng cache đang phục vụ ứng dụng thật. Không chạy `FLUSHALL`, `FLUSHDB` hoặc xóa key ngoài namespace test.
- Microphone/browser: kiểm permission grant/deny/revoke, ghi âm 0.5–6 giây, nghe lại, gửi và retry cùng lượt; browser tự chuyển recording sang WAV PCM. Decode/permission lỗi phải cho ghi lại và không tạo điểm. Không cần gửi hoặc lưu bản ghi cá nhân để báo kết quả.
- Staging/provider thật: tiếp tục giữ `C0-T002` bị chặn. Chỉ chạy sau khi release gate và môi trường được cho phép riêng; test với fake không chứng minh chất lượng giọng, fairness, chi phí hoặc provider thật.

Tình trạng task và bằng chứng đã chạy chỉ ghi ở [TASKS.md](../docs/TASKS.md).

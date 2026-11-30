# Hướng dẫn Triển khai Hệ thống WordSoul trên Azure Miễn phí 100% (`$0/tháng`)

Tài liệu hướng dẫn triển khai toàn bộ hệ thống **WordSoul** (`WordSoulApi` + `wordsoul-app` + `wordsoul-admin` + Database) hoàn toàn trên **Microsoft Azure** với chi phí **$0/tháng** bằng các gói **Always Free** và bộ workflow GitHub Actions sẵn có của repository.

---

## 1. Kiến trúc Triển khai Azure Always Free (`$0/tháng`)

Kiến trúc này tận dụng đúng cấu hình mặc định trong [Program.cs](../WordSoul.Api/Program.cs) (`Database:Provider = "SqlServer"`, in-memory cache fallback, SignalR hubs, `CleanDeployBootstrapService`) và 3 workflow CI/CD có sẵn trong [`.github/workflows/`](../../.github/workflows/):

```text
+---------------------------------------------------------------------------------------------+
|                                     INTERNET / LEARNERS                                     |
+---------------------------------------------------------------------------------------------+
            │                                      │                                  │
            ▼ HTTPS                                ▼ HTTPS                            ▼ HTTPS + WSS
+--------------------------+          +---------------------------+        +-----------------------------+
| Azure Static Web Apps    |          | Azure Static Web Apps     |        | Azure App Service (Free F1) |
| (Free Plan)              |          | (Free Plan - Hybrid SSR)  |        | (.NET 10 Runtime)           |
| App: wordsoul-app        |   API    | App: wordsoul-admin       |  API   | App: WordSoul.Api           |
| React 19 + Vite SPA      | ───────► | Next.js 16 App Router     | ─────► | - 1 GB RAM, 1 GB storage    |
| - 100 GB bandwidth/mo    |          | - Max 250 MB app bundle   |        | - 60 CPU-minutes / day      |
| - 2 custom domains + SSL |          | - 2 custom domains + SSL  |        | - Ngủ khi idle (No AlwaysOn)|
+--------------------------+          +---------------------------+        +-----------------------------+
                                                                                      │           │
                                                                 ADO.NET + EF Core    │           │ Cache fallback
                                                                 (Connect Timeout=60) ▼           ▼
                                                    +-----------------------------------+   +-------------------+
                                                    | Azure SQL Database (Free Offer)   |   | In-Memory Cache   |
                                                    | - Always Free trọn đời sub        |   | (Để trống Redis   |
                                                    | - 100,000 vCore-sec / tháng       |   |  để giữ chi phí   |
                                                    | - 32 GB data + 32 GB backup       |   |  $0/tháng)        |
                                                    | - Auto-pause cố định sau 15 phút  |   +-------------------+
                                                    +-----------------------------------+
```

### Bảng Định mức & Giới hạn Miễn phí Chính thức

| Thành phần | Dịch vụ Azure & Gói | Thời hạn miễn phí | Giới hạn miễn phí chính | Điểm cần lưu ý |
| :--- | :--- | :--- | :--- | :--- |
| **Backend API** (`WordSoulApi`) | **Azure App Service — Free (F1)** | **Always Free** | **1 GB RAM**, **1 GB storage**, **60 CPU-min/ngày** (reset `00:00 UTC`), tối đa 10 app | Không có *Always On* (ngủ khi idle); không gắn Custom Domain (`*.azurewebsites.net` sẵn HTTPS); tối đa **5 kết nối WebSocket** đồng thời trên Linux F1. |
| **Database** (`SqlServer`) | **Azure SQL Database — Free Offer** (Serverless) | **Always Free** *(trọn đời subscription)* | **100,000 vCore-seconds/tháng**, **32 GB data** + **32 GB backup**, tối đa 10 DB | Chỉ áp dụng cho **DB tạo mới**; **Auto-pause cố định 15 phút**; bắt buộc chọn **Auto-pause until next month** khi hết hạn mức để tránh trừ tiền. |
| **Web Learner** (`wordsoul-app`) | **Azure Static Web Apps — Free** | **Always Free** | **100 GB bandwidth/tháng/subscription**, **0.5 GB storage/app**, tối đa **2 custom domains + SSL** | Hết 100 GB tự dừng phục vụ thay vì tính phí vượt mức. |
| **Admin Portal** (`wordsoul-admin`) | **Azure Static Web Apps — Free** *(Next.js Hybrid)* | **Always Free** | Dùng chung 100 GB bandwidth/tháng; giới hạn bundle app **250 MB** | Đã cấu hình sẵn `output_location: ""` và [next.config.ts](../../wordsoul-admin/next.config.ts) cho Next.js App Router dynamic (`/[id]`). |
| **Phát âm & TTS** *(tùy chọn)* | **Azure AI Speech — Free (F0)** | **Always Free** | **5 giờ audio/tháng** (STT + Pronunciation Assessment) + **500,000 ký tự Neural TTS/tháng** | Chỉ tạo được **1 resource F0/subscription**; giữ `UseLiveProvider=false` nếu chưa cần chấm nói thật. |
| **Cache / Rate Limit** | **In-Memory Fallback** *(không tạo Azure Redis)* | **$0** | Nằm trong RAM tiến trình API | Không tạo *Azure Cache for Redis* vì dịch vụ này **không có gói Always Free**. Để trống `Redis__ConnectionString`. |

> [!TIP]
> **Phương án thay thế miễn phí nếu Backend cần Custom Domain hoặc vượt 60 CPU-min/ngày:**
> Bạn có thể chuyển `WordSoulApi` sang **Azure Container Apps (Consumption Plan — Always Free)**: miễn phí **180,000 vCPU-seconds**, **360,000 GiB-seconds** và **2 triệu HTTP requests/tháng**, hỗ trợ Scale-to-Zero, Custom Domain + SSL miễn phí và pull Docker image trực tiếp từ **GitHub Container Registry (`ghcr.io`)** thay cho Azure Container Registry. Tuy nhiên, repository hiện tại triển khai bằng `dotnet publish` trực tiếp lên App Service F1 và chưa có sẵn `Dockerfile` cho `WordSoul.Api` — bạn chỉ nên chuyển sang Container Apps khi cần gắn domain riêng cho API.

---

## 2. Điều kiện Tài khoản Azure (Đảm bảo Không Phát Sinh Phí)

Bạn có 2 lựa chọn hợp lệ cho **Azure SQL Database Free Offer** + **App Service F1** + **Static Web Apps Free**:

1. **Azure for Students** *(Khuyên dùng nếu có email `.edu` / xác minh sinh viên)*:
   - **Không cần thẻ tín dụng**, được cấp **$100 credit/12 tháng** + toàn bộ dịch vụ **Always Free**.
   - Lưu ý: dùng gói **Azure for Students** chuẩn (tránh *Azure for Students Starter* vì gói Starter không hỗ trợ tạo Azure SQL Database Free Offer).
2. **Azure Free Account** *(Hoặc Pay-As-You-Go gắn thẻ Visa/Mastercard)*:
   - Cần thẻ thanh toán quốc tế để xác minh danh tính khi đăng ký (`$200` credit trong 30 ngày đầu + Always Free trọn đời).
   - **Bắt buộc thiết lập ngay sau khi tạo tài khoản:**
     1. Vào **Cost Management + Billing ➔ Budgets ➔ Add**: tạo cảnh báo chi phí mức **$1/tháng** gửi về email cá nhân.
     2. Khi tạo **Azure SQL Database (Free Offer)**, chọn chế độ **Auto-pause database until next month** khi chạm mốc `100,000 vCore-seconds`.

---

## 3. Các bước Triển khai Chi tiết trên Azure Portal

> **Khuyến nghị Region:** Đặt đồng nhất **Resource Group**, **Azure SQL Server** và **Azure App Service** tại **`Southeast Asia` (Singapore)** để giảm độ trễ về Việt Nam và tránh chi phí truyền dữ liệu liên vùng (inter-region egress). *(Azure Static Web Apps chọn region gần nhất được hỗ trợ như `East Asia`.)*

### Bước 1: Tạo Resource Group
1. Đăng nhập [portal.azure.com](https://portal.azure.com) ➔ tìm **Resource groups** ➔ **Create**.
2. Resource group: `rg-wordsoul-free`
3. Region: `Southeast Asia` ➔ **Review + create**.

---

### Bước 2: Tạo Azure SQL Server & Azure SQL Database (Always Free)
1. Tìm **SQL databases** ➔ bấm **Create**.
2. **Project details**:
   - Resource group: `rg-wordsoul-free`
   - Database name: `wordsoul-db-free`
   - Server: Bấm **Create new**:
     - Server name: ví dụ `wordsoul-sql-free-<so-ngau-nhien>` (duy nhất toàn cầu)
     - Location: `Southeast Asia`
     - Authentication method: chọn **Use both SQL and Microsoft Entra authentication** hoặc **Use SQL authentication**, đặt Server admin login (ví dụ `wordsoul_admin`) và mật khẩu mạnh.
3. **Want to use SQL elastic pool?**: `No`.
4. **Workload environment**: `Development`.
5. **Compute + storage**:
   - Nhấn vào nút/banner **Apply free offer** (hoặc trong cấu hình **Configure database**, chọn gói **General Purpose - Serverless** có nhãn **Free Database Offer** — `100,000 vCore seconds/month`, `32 GB storage`).
   - Tại mục **Behavior when free limit reached**: **bắt buộc chọn `Auto-pause the database until next month`** để đảm bảo chi phí luôn là **`$0`**.
6. Tab **Networking**:
   - Connectivity method: **Public endpoint**
   - **Allow Azure services and resources to access this server**: **`Yes`** *(bắt buộc để App Service F1 kết nối được vào SQL)*.
   - **Add current client IP address**: **`Yes`** *(nếu bạn cần chạy `dotnet ef database update` hoặc mở SSMS/Azure Data Studio từ máy local)*.
7. Bấm **Review + create** ➔ **Create**.
8. Sau khi tạo xong DB, vào **Connection strings ➔ ADO.NET**, copy chuỗi kết nối và điền mật khẩu thật, đồng thời **tăng `Connection Timeout=60`** (mặc định là `30`) để chịu được pha DB tự wake-up sau khi auto-pause 15 phút:
   ```text
   Server=tcp:<ten-server>.database.windows.net,1433;Initial Catalog=wordsoul-db-free;Persist Security Info=False;User ID=<admin-user>;Password=<mat-khau>;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;
   ```

---

### Bước 3: Tạo Azure App Service F1 cho `WordSoulApi` (.NET 10)
1. Tìm **App Services** ➔ **Create ➔ Web App**.
2. Tab **Basics**:
   - Resource Group: `rg-wordsoul-free`
   - Name: ví dụ `wordsoul-api-free-<ten-cua-ban>` (URL sẽ là `https://<ten-app>.azurewebsites.net`)
   - Publish: **Code**
   - Runtime stack: **.NET 10 (LTS)**
   - Operating System: **Linux** *(hoặc Windows; khớp sẵn workflow [deploy-backend.yml](../../.github/workflows/deploy-backend.yml))*
   - Region: `Southeast Asia`
   - Pricing Plan: Bấm **Explore pricing plans** ➔ chọn **Free F1** (`0 USD/month`).
3. Bấm **Review + create** ➔ **Create**.
4. Sau khi App Service chạy, vào **Settings ➔ Configuration ➔ General settings**:
   - **Session affinity**: Bật **`On`** *(bắt buộc cho kết nối SignalR `/hubs/notifications`, `/hubs/battle`, `/hubs/ai-content`)*.
   - *(Nếu dùng Windows App Service)*: bật **Web sockets = `On`**. *(Linux App Service bật sẵn mặc định.)*
   - **HTTPS Only**: `On`.
5. Vào **Settings ➔ Environment variables ➔ App settings**, thêm các biến sau *(dùng `__` thay cho `:` trên Linux App Service)*:

| Biến môi trường (`Name`) | Giá trị (`Value`) | Ghi chú từ mã nguồn |
| :--- | :--- | :--- |
| `ASPNETCORE_ENVIRONMENT` | `Production` | Kích hoạt chế độ Production trong `Program.cs` |
| `Database__Provider` | `SqlServer` | Kích hoạt EF Core SQL Server (`WordSoul.Infrastructure`) |
| `ConnectionStrings__DefaultConnection` | `<Chuỗi ADO.NET ở Bước 2 (có Connection Timeout=60)>` | Lưu ý nhập đúng ở mục **Connection strings** (type `SQLServer`) hoặc **App settings** với tên `ConnectionStrings__DefaultConnection` |
| `AllowedOrigins` | `https://<app-swa>.azurestaticapps.net,https://<admin-swa>.azurestaticapps.net` | Phân tách bởi dấu `,`, **không có `/` ở cuối** — bắt buộc cho CORS + SignalR `.AllowCredentials()` |
| `AppSettings__Token` | `<Chuỗi ngẫu nhiên >= 64 ký tự>` | Khóa ký JWT token |
| `AppSettings__Issuer` | `WordSoulApi` | Issuer JWT |
| `AppSettings__Audience` | `WordSoulApiAudience` | Audience JWT |
| `AppSettings__WebAppUrl` | `https://<app-swa>.azurestaticapps.net` | URL chính của `wordsoul-app` (dùng cho email/notification link) |
| `Redis__ConnectionString` | *(Không tạo hoặc để trống)* | `WordSoulApi` tự fallback sang In-Memory Cache (`$0`) |
| `Bootstrap__SuperAdmin__Enabled` | `true` | Cho phép `CleanDeployBootstrapService` tự tạo `SuperAdmin` khi DB trắng |
| `Bootstrap__SuperAdmin__Username` | `admin_root` | Chỉ tạo 1 lần khi chưa có `SuperAdmin`; nên tắt/xóa biến sau lần boot đầu |
| `Bootstrap__SuperAdmin__Email` | `admin@yourdomain.com` | Email đăng nhập `wordsoul-admin` |
| `Bootstrap__SuperAdmin__Password` | `<Mật khẩu mạnh >= 8 ký tự>` | Độ dài tối thiểu `8` ký tự theo `CleanDeployBootstrapService.cs` |
| `Pronunciation__UseLiveProvider` | `false` | Đặt `true` nếu muốn dùng Azure Speech F0 chấm phát âm thật |
| `Features__ExternalProviders__TtsLiveEnabled` | `false` | Đặt `true` nếu dùng Azure Speech F0 sinh audio TTS |
| `Features__ExternalProviders__AiVocabularyLiveEnabled` | `false` | Đặt `true` nếu gắn Gemini API key |
| `Features__ExternalProviders__ImageSearchLiveEnabled` | `false` | Đặt `true` nếu gắn Unsplash API key |
| `Features__ReleaseGates__C0T002Satisfied` | `false` | Chỉ đặt `true` khi bật live Speech/AI/Image provider |
| `AzureSpeech__SubscriptionKey` | *(Tùy chọn — Key gói F0)* | Chỉ cần nếu bật `UseLiveProvider` hoặc `TtsLiveEnabled` |
| `AzureSpeech__Region` | `southeastasia` | Trùng region Speech resource F0 của bạn |

6. Tải **Publish Profile**: ở trang **Overview** của App Service, bấm **Download publish profile** để lấy nội dung XML phục vụ GitHub Actions.

---

### Bước 4: Tạo 2 Azure Static Web Apps (Free Plan) cho Web & Admin
Tạo lần lượt 2 resource **Static Web App** trong `rg-wordsoul-free` với **Plan type = Free**:

1. **Static Web App 1 (`wordsoul-app` — User Web App)**:
   - Deployment details: chọn **GitHub**, Authorize và trỏ về repo/branch của bạn (hoặc chọn **Other** nếu muốn giữ nguyên token cho workflow sẵn có).
   - Lấy **Manage deployment token** dán vào GitHub Repository Secret `AZURE_STATIC_WEB_APPS_API_TOKEN_WONDERFUL_ROCK_05CE45A00` (hoặc tạo secret tên mới và cập nhật workflow [azure-static-web-apps-wonderful-rock-05ce45a00.yml](../../.github/workflows/azure-static-web-apps-wonderful-rock-05ce45a00.yml)).
   - **Bắt buộc cập nhật** `VITE_API_URL` trong file workflow đó thành URL thật của App Service ở Bước 3:
     ```yaml
     VITE_API_URL: https://<ten-app-service-cua-ban>.azurewebsites.net/api
     ```
2. **Static Web App 2 (`wordsoul-admin` — Admin Portal Next.js Hybrid)**:
   - Tương tự chọn **Plan type = Free**.
   - Lấy **Manage deployment token** dán vào GitHub Repository Secret `AZURE_STATIC_WEB_APPS_API_TOKEN_LIVELY_MUSHROOM_090B44800` (khớp [azure-static-web-apps-lively-mushroom-090b44800.yml](../../.github/workflows/azure-static-web-apps-lively-mushroom-090b44800.yml)).
   - **Bắt buộc cập nhật** `NEXT_PUBLIC_API_URL` trong workflow đó thành URL API thật:
     ```yaml
     NEXT_PUBLIC_API_URL: https://<ten-app-service-cua-ban>.azurewebsites.net/api
     ```

3. **Cập nhật Secrets & App Name cho Backend CI/CD** ([deploy-backend.yml](../../.github/workflows/deploy-backend.yml)):
   - Trong GitHub Repo ➔ **Settings ➔ Secrets and variables ➔ Actions**, thêm:
     - `DB_CONNECTION_STRING`: chuỗi kết nối Azure SQL ở Bước 2.
     - `AZURE_WEBAPP_PUBLISH_PROFILE`: toàn bộ nội dung file `.PublishSettings` tải ở Bước 3.
   - Đảm bảo `app-name` trong [deploy-backend.yml](../../.github/workflows/deploy-backend.yml#L48) khớp tên App Service vừa tạo (mẫu hiện tại là `'wordsoul-api-dev'`), và nhớ **quay lại App Service ➔ `AllowedOrigins`** điền đúng 2 domain `https://*.azurestaticapps.net` của Web App & Admin sau khi 2 SWA được tạo xong.

---

### Bước 5: Deploy, Kiểm chứng Health & Khởi tạo Dữ liệu Chơi Game

1. Push hoặc merge nhánh phát triển vào `main` (hoặc kích hoạt workflow tương ứng) để 3 workflow chạy tự động.
2. **Kiểm tra API & Kết nối Azure SQL**:
   Truy cập `https://<ten-app-service-cua-ban>.azurewebsites.net/health`:
   - Nếu lần đầu SQL Server vừa khởi động lại từ trạng thái Auto-Pause hoặc migration đang chạy, chờ ~15–30 giây rồi tải lại.
   - Kết quả hợp lệ trả về HTTP `200`:
     ```json
     {
       "status": "healthy",
       "database": "connected",
       "provider": "Microsoft.EntityFrameworkCore.SqlServer"
     }
     ```
   - *(Endpoint `/healthz` chỉ kiểm tra tiến trình API sống mà không chạm DB — hữu ích để phân biệt API down hay DB đang wake-up.)*
3. **Khởi tạo Dữ liệu Sạch 1-Click (Không cần import SQL thủ công)**:
   - Ngay khi khởi động lần đầu lên DB trắng, `CleanDeployBootstrapService` tự động tạo `CombatRulesetVersion v1.0.0` (`Active`) và tài khoản `SuperAdmin` từ biến môi trường `Bootstrap__SuperAdmin__*`.
   - Mở `wordsoul-admin` (`https://<admin-swa>.azurestaticapps.net`), đăng nhập bằng tài khoản `SuperAdmin`.
   - Trên `/dashboard`, kiểm tra thẻ **Clean-Deploy Setup Readiness** và bấm **Import Starter Pack** để nạp ngay `Items`, `21 Pets` (5 độ hiếm + chuỗi tiến hóa), bộ từ vựng khởi đầu (`12` từ A1 kèm ngữ cảnh), `Daily Quests`, `Achievements`, và `2 Gyms` kèm `3 Boss Pets`.
   - *(Khuyến nghị bảo mật sau bước này)*: đổi mật khẩu `SuperAdmin` và gỡ hoặc đặt `Bootstrap__SuperAdmin__Enabled=false` trong App Service Settings.

---

## 4. Quy tắc Vận hành Sống còn để Chạy Azure `0đ` Ổn định

Đây là các điểm kỹ thuật **đặc thù của mã nguồn WordSoul** khi chạy trên **App Service F1 + Azure SQL Free Offer**:

1. **TUYỆT ĐỐI KHÔNG dùng UptimeRobot / Cron-Job ping `/health` 24/7:**
   - Trong [Program.cs](../WordSoul.Api/Program.cs#L337-L416), `WordSoul.Api` chạy **10 `BackgroundService`** nội bộ (bao gồm `SetMutationWorker` chạy mỗi `1 giây`, `MatchmakingWorker` mỗi `5 giây`, `LearningSessionCompletionWorker` mỗi `30 giây`, `MatchExpirationWorker` mỗi `1 phút`...).
   - **Nếu bạn đặt ping `/health` mỗi 10 phút để giữ App Service F1 không ngủ:**
     1. App Service F1 không bao giờ ngủ ➔ các worker tiếp tục truy vấn SQL Server liên tục 24/7 ➔ **Azure SQL Free Offer không bao giờ chạm ngưỡng Auto-Pause (15 phút)**. Với tối thiểu `0.5 vCore`, DB tiêu thụ `1,800 vCore-seconds/giờ` = `43,200 vCore-seconds/ngày`, **đốt sạch hạn mức 100,000 vCore-seconds chỉ sau ~2.3 ngày** và bị tạm dừng đến hết tháng!
     2. Chạy worker liên tục cũng có nguy cơ chạm trần **60 CPU-minutes/ngày** của App Service F1.
   - **Cách vận hành đúng**: để App Service F1 tự ngủ tự nhiên khi không có người học (~20 phút idle), kéo theo toàn bộ worker dừng và Azure SQL tự động Auto-Pause sau 15 phút. Với nhu cầu cá nhân / demo / lớp học (học vài tiếng mỗi ngày), `100,000 vCore-seconds` (~`55.5 giờ` DB hoạt động thực tế/tháng) hoàn toàn dư dùng cả tháng với chi phí **$0**.

2. **Xử lý Cold Start ở Request đầu tiên:**
   - Khi mở app sau thời gian nghỉ, App Service F1 (~15–25s) và Azure SQL Serverless Auto-Pause (~5–15s) cùng thức dậy nên request đầu tiên có thể chậm hoặc timeout nhẹ.
   - Luôn giữ `Connection Timeout=60` trong chuỗi kết nối Azure SQL để ADO.NET chờ đủ lâu cho SQL Serverless thức dậy mà không ném lỗi `Login failed / Timeout expired`.

3. **Giới hạn SignalR trên Linux F1:**
   - Gói App Service F1 trên Linux giới hạn **5 kết nối WebSocket đồng thời** (và luôn phải bật `Session affinity = On`). Phù hợp cho cá nhân, mentor review hoặc nhóm test 2–5 người đấu PvP realtime cùng lúc.

---

## 5. Checklist Triển khai cho Bạn

- [ ] Tạo **Azure Resource Group** (`rg-wordsoul-free`, region `Southeast Asia`) và thiết lập **Budget Alert `$1`** *(nếu dùng Free Account/PayG)*.
- [ ] Tạo **Azure SQL Server + Azure SQL Database (Apply Free Offer)** với `Behavior when limit reached = Auto-pause`, bật Firewall `Allow Azure services = Yes`, lấy chuỗi ADO.NET kèm `Connection Timeout=60`.
- [ ] Tạo **Azure App Service (Plan F1, `.NET 10`, `Southeast Asia`)**, bật `Session Affinity = On`, điền đủ App Settings và tải Publish Profile.
- [ ] Tạo **2 Azure Static Web Apps (Plan Free)** cho `wordsoul-app` & `wordsoul-admin`; cập nhật `VITE_API_URL`, `NEXT_PUBLIC_API_URL`, `app-name` và 4 GitHub Secrets tương ứng.
- [ ] Cập nhật `AllowedOrigins` + `AppSettings__WebAppUrl` trên App Service bằng đúng URL `https://*.azurestaticapps.net` sau khi deploy SWA.
- [ ] Gọi `GET /health` xác nhận `"status": "healthy"`, đăng nhập `wordsoul-admin` chạy **Import Starter Pack**, rồi tắt `Bootstrap__SuperAdmin__Enabled`.

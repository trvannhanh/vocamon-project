# Chiến lược & Hướng dẫn Triển khai WordSoul trên Microsoft Azure (`Local ➔ Dev $0 ➔ Prod`)

Tài liệu quy định lộ trình triển khai hệ thống **WordSoul** (`WordSoulApi` + `wordsoul-app` + `wordsoul-admin` + Database) xoay quanh **Microsoft Azure** theo luồng **`Local ➔ Dev ➔ Prod`**:

- **Hiện tại (Giai đoạn phát triển):** Chỉ triển khai môi trường **`dev`** trên Azure với chi phí **100% miễn phí (`$0/tháng` trọn đời — Always Free)**, kết hợp thực hành thực tế các kỹ năng quản trị Azure chuẩn **AZ-104** (Bicep IaC, OIDC, Managed Identity, RBAC, Azure Policy, Resource Lock, Budget Kill-Switch).
- **Tương lai (Khi sản phẩm hoàn thiện):** Mở rộng thêm môi trường **`prod`** tách biệt hoàn toàn Resource Group, chấp nhận chi phí nhỏ tối ưu theo nhu cầu người dùng thật (chưa khởi tạo ở giai đoạn này).

---

## 1. Tổng quan Luồng Môi trường (`Local ➔ Dev ➔ Prod`)

```text
+-----------------------+       PR / Merge        +----------------------------------+      Release PR (Manual Approve)      +------------------------------------+
|        LOCAL          | ──────────────────────► |         AZURE DEV ($0)           | ────────────────────────────────────► |      AZURE PROD (Triển khai sau)   |
|  Máy lập trình viên   |     nhánh `develop`     |    RG: rg-wordsoul-dev           |             nhánh `main`              |        RG: rg-wordsoul-prod        |
+-----------------------+                         +----------------------------------+                                       +------------------------------------+
| - LocalDB / Docker PG |                         | - Azure SQL Free Offer ($0)      |                                       | - Azure SQL Basic / Serverless     |
| - Redis Docker        |                         | - App Service F1 / ACA Free ($0) |                                       | - ACA Consumption / App Service B1 |
| - Vite :5173          |                         | - 2x Static Web Apps Free ($0)   |                                       | - 2x Static Web Apps Free/Standard |
| - Next.js :3000       |                         | - Policy Deny + Lock + KillSwitch|                                       | - Key Vault + Custom Domain + Alert|
| - ENV: Development    |                         | - ENV: Staging                   |                                       | - ENV: Production                  |
+-----------------------+                         +----------------------------------+                                       +------------------------------------+
```

### Bảng So sánh 3 Môi trường

| Tiêu chí | `local` (Đang dùng) | `dev` (Triển khai ngay — `$0`) | `prod` (Dự phòng cho tương lai) |
| :--- | :--- | :--- | :--- |
| **Trạng thái** | Đang phát triển | **Đích triển khai hiện tại** | **Chưa triển khai** |
| **Nhánh Git kích hoạt** | `feat/*`, `fix/*` | `develop` (auto-deploy) | `main` (yêu cầu duyệt tay trên GitHub Environment `prod`) |
| **Resource Group** | — | `rg-wordsoul-dev` | `rg-wordsoul-prod` |
| **Chi phí mục tiêu** | `$0` | **`$0/tháng` (Always Free tuyệt đối)** | Chi phí nhỏ (~`$5 – $25/tháng` tùy chọn ở Mục 7) |
| **`ASPNETCORE_ENVIRONMENT`** | `Development` | **`Staging`** *(bật HTTPS Redirect, ẩn stack trace)* | `Production` |
| **Database** | SQL Server LocalDB / Docker PostgreSQL | **Azure SQL Database — Free Offer** (`AutoPause`) | Azure SQL Basic (`$5`) / Serverless / PostgreSQL Flexible |
| **Backend API** | `dotnet run` | **Azure App Service F1** *(hoặc Container Apps Free)* | Azure Container Apps (Consumption) hoặc App Service B1 |
| **Web & Admin** | `npm run dev` | **2x Azure Static Web Apps (Free)** | 2x Azure Static Web Apps (Free) + Custom Domain |
| **Cache / Rate Limit** | Docker Redis | In-Memory fallback *(để trống Redis)* | In-Memory hoặc Redis nhỏ khi scale > 1 instance |
| **Media / TTS** | Local / Cloudinary Dev | Cloudinary Free (+ Azure Speech F0 tùy chọn) | Cloudinary / Azure Blob LRS + Azure Speech F0/S0 |
| **Secrets & Auth CI/CD** | User Secrets / `.env` | App Settings + GitHub Secrets + **OIDC** + **Managed Identity** | Azure Key Vault (RBAC) + **OIDC** + **Managed Identity** |
| **Monitoring** | Console / `logs/` | **Log Stream + Platform Metrics + Activity Log Alerts (`$0`)** | Log Analytics (Daily Cap `< 5 GB/tháng`) + Alerts |

> [!IMPORTANT]
> **Tại sao `dev` đặt `ASPNETCORE_ENVIRONMENT=Staging` thay vì `Development`?**
> Trong [Program.cs](../WordSoul.Api/Program.cs#L226-L229) và [Program.cs](../WordSoul.Api/Program.cs#L609-L612), chế độ `Development` tắt `UseHttpsRedirection()` và bật `EnableDetailedErrors = true` cho SignalR. Khi đã đưa `dev` lên Internet (`*.azurewebsites.net`), đặt `Staging` giúp tách biệt rõ với `local` (`Development`) và `prod` (`Production`), đồng thời vẫn giữ nguyên bảo mật HTTPS.

---

## 2. Quy ước Đặt tên & Gắn Tag Chuẩn Azure (Tách biệt `dev` / `prod`)

Đặt tên đồng nhất ngay từ môi trường `dev` giúp về sau nhân bản sang `prod` bằng Bicep không bị xung đột tài nguyên toàn cầu.

| Tài nguyên Azure | Quy ước đặt tên `dev` (dùng ngay) | Quy ước đặt tên `prod` (tương lai) | Region khuyến nghị |
| :--- | :--- | :--- | :--- |
| **Resource Group** | `rg-wordsoul-dev` | `rg-wordsoul-prod` | `Southeast Asia` |
| **Azure SQL Server** | `wordsoul-sql-dev-<suffix>` | `wordsoul-sql-prod-<suffix>` | `Southeast Asia` |
| **Azure SQL Database** | `wordsoul-db-dev` | `wordsoul-db-prod` | `Southeast Asia` |
| **App Service Plan** | `asp-wordsoul-dev` | `asp-wordsoul-prod` | `Southeast Asia` |
| **Backend Web App** | `wordsoul-api-dev-<suffix>` | `wordsoul-api-prod-<suffix>` | `Southeast Asia` |
| **Static Web App (Learner)** | `wordsoul-app-dev` | `wordsoul-app-prod` | `East Asia` |
| **Static Web App (Admin)** | `wordsoul-admin-dev` | `wordsoul-admin-prod` | `East Asia` |
| **Automation Account** | `aa-wordsoul-dev-killswitch` | *(không cần kill-switch tắt cứng)* | `Southeast Asia` |
| **Azure AI Speech *(tùy chọn)*** | `cog-wordsoul-speech-f0` | Dùng chung F0 *(1/subscription)* hoặc S0 | `Southeast Asia` |

**Bộ Tags bắt buộc trên `rg-wordsoul-dev` (và mọi resource bên trong):**
- `project`: `wordsoul`
- `env`: `dev` *(sau này `prod`)*
- `cost-tier`: `always-free` *(sau này `low-cost`)*
- `managed-by`: `bicep` *(hoặc `cli`)*

---

## 3. Kiến trúc Môi trường `dev` — 100% Miễn phí (`$0/tháng` Trọn đời)

Kiến trúc `dev` tận dụng cấu hình mặc định trong [Program.cs](../WordSoul.Api/Program.cs) (`Database:Provider = "SqlServer"`, in-memory cache fallback, SignalR hubs, `CleanDeployBootstrapService`) và chỉ sử dụng các dịch vụ **Always Free trọn đời** (không dùng dịch vụ chỉ miễn phí 12 tháng đầu hay tính phí theo lượt gọi).

```text
+---------------------------------------------------------------------------------------------+
|                                     INTERNET / DEVELOPER                                    |
+---------------------------------------------------------------------------------------------+
            │                                      │                                  │
            ▼ HTTPS                                ▼ HTTPS                            ▼ HTTPS + WSS
+--------------------------+          +---------------------------+        +-----------------------------+
| Azure Static Web Apps    |          | Azure Static Web Apps     |        | Azure App Service (Free F1) |
| (Free Plan — Always Free)|          | (Free Plan — Hybrid SSR)  |        | (.NET 10 Linux Runtime)     |
| wordsoul-app-dev         |   API    | wordsoul-admin-dev        |  API   | wordsoul-api-dev-<suffix>   |
| React 19 + Vite SPA      | ───────► | Next.js 16 App Router     | ─────► | - 1 GB RAM, 1 GB storage    |
| - 100 GB bandwidth/mo    |          | - Max 250 MB app bundle   |        | - 60 CPU-minutes / day      |
| - 2 custom domains + SSL |          | - 2 custom domains + SSL  |        | - System Managed Identity   |
+--------------------------+          +---------------------------+        +-----------------------------+
                                                                                      │           │
                                                           Entra Auth / ADO.NET       │           │ Cache fallback
                                                           (Connect Timeout=60)       ▼           ▼
                                                    +-----------------------------------+   +-------------------+
                                                    | Azure SQL Database (Free Offer)   |   | In-Memory Cache   |
                                                    | wordsoul-db-dev (Always Free)     |   | (Để trống Redis   |
                                                    | - 100,000 vCore-sec / tháng       |   |  để giữ chi phí   |
                                                    | - 32 GB data + 32 GB backup (LRS) |   |  $0/tháng)        |
                                                    | - Auto-pause sau 15 phút idle     |   +-------------------+
                                                    +-----------------------------------+
```

### Bảng Định mức Miễn phí cho Môi trường `dev`

| Thành phần | Dịch vụ Azure & Gói | Thời hạn miễn phí | Giới hạn chính | Lưu ý khi vận hành `dev` |
| :--- | :--- | :--- | :--- | :--- |
| **Backend API** (`WordSoulApi`) | **Azure App Service — Free (F1)** | **Always Free** | **1 GB RAM**, **1 GB storage**, **60 CPU-min/ngày** (reset `00:00 UTC`) | Không có *Always On* (ngủ khi idle); dùng URL `*.azurewebsites.net` sẵn HTTPS; tối đa **5 kết nối WebSocket** đồng thời trên Linux F1. |
| **Database** (`SqlServer`) | **Azure SQL Database — Free Offer** (Serverless) | **Always Free** *(trọn đời sub)* | **100,000 vCore-seconds/tháng**, **32 GB data** + **32 GB backup** | Chỉ áp dụng cho **DB tạo mới**; **Auto-pause cố định 15 phút**; **bắt buộc chọn `AutoPause`** khi hết hạn mức. |
| **Learner Web** (`wordsoul-app`) | **Azure Static Web Apps — Free** | **Always Free** | **100 GB bandwidth/tháng**, **0.5 GB storage/app**, **2 custom domains + SSL** | Hết 100 GB tự dừng phục vụ thay vì tính phí vượt mức. |
| **Admin Portal** (`wordsoul-admin`) | **Azure Static Web Apps — Free** *(Next.js Hybrid)* | **Always Free** | Dùng chung 100 GB bandwidth/tháng; giới hạn bundle **250 MB** | Đã cấu hình sẵn `output_location: ""` và `next.config.ts` cho Next.js App Router dynamic (`/[id]`). |
| **Phát âm & TTS** *(tùy chọn)* | **Azure AI Speech — Free (F0)** | **Always Free** | **5 giờ audio/tháng** + **500,000 ký tự Neural TTS/tháng** | Chỉ tạo được **1 resource F0/subscription**; giữ `UseLiveProvider=false` nếu chưa test chấm nói thật. |
| **Identity & Governance** | **Entra ID Free, RBAC, Managed Identity, Azure Policy, Locks, Budgets, Activity Log Alerts** | **Always Free** | Không giới hạn cho nhu cầu self-project | Dùng **OIDC** cho GitHub Actions và **Managed Identity** cho App Service ➔ SQL. |
| **Kill-Switch** | **Azure Automation Account** | **Always Free** | **500 phút job runtime/tháng** | Chỉ chạy khi Budget cảnh báo vượt `$0.01`. |

### Những dịch vụ KHÔNG dùng trên `dev` (để đảm bảo `$0` tuyệt đối)

- **Không tạo Azure Key Vault** (tính phí theo số request — dùng App Service Environment Variables + GitHub Secrets).
- **Không tạo Azure Blob Storage / ACR** (Blob chỉ miễn phí 12 tháng đầu, ACR không có gói Free — giữ Cloudinary Free cho ảnh/media và dùng `ghcr.io` nếu chạy Docker).
- **Không bật Application Insights / Log Analytics / Metric Alerts** (tránh phí vượt quota hoặc phí mỗi metric rule — dùng **Log Stream**, **Platform Metrics** và **Activity Log Alerts** miễn phí).
- **Không tạo Azure Cache for Redis, VNet NAT Gateway, Private Endpoint, Public IP rời, hay App Service Plan trả phí (B1/S1)**.

> [!TIP]
> **Phương án thay thế vẫn `$0` trọn đời cho Backend `dev` nếu vượt giới hạn F1:**
> Nếu trong quá trình test PvP SignalR (cần > 5 WebSocket đồng thời) hoặc chạy nhiều vượt **60 CPU-min/ngày**, bạn có thể chuyển `WordSoulApi` sang **Azure Container Apps (Consumption Plan — Always Free)**: miễn phí **180,000 vCPU-seconds**, **360,000 GiB-seconds** và **2 triệu HTTP requests/tháng**, hỗ trợ Scale-to-Zero, Custom Domain + SSL miễn phí và pull image từ **GitHub Container Registry (`ghcr.io`)**. Phương án này yêu cầu bổ sung `Dockerfile` cho `WordSoul.Api`.

---

## 4. Điều kiện Tài khoản & Quy trình Dựng Môi trường `dev`

### 4.1. Chọn Tài khoản Azure

1. **Azure for Students** *(Ưu tiên nếu đủ điều kiện xác minh sinh viên)*: không cần thẻ tín dụng, có `$100` credit + toàn bộ gói **Always Free**. *(Dùng gói chuẩn, tránh Azure for Students Starter vì không hỗ trợ Azure SQL Free Offer.)*
2. **Azure Free Account / Pay-As-You-Go**: bắt buộc thực hiện **Mục 5 (Thắt chặt Policy `$0` + Kill-Switch)** ngay sau khi tạo Resource Group `rg-wordsoul-dev`, trước khi tạo bất kỳ tài nguyên nào khác.

### 4.2. Các bước Khởi tạo `rg-wordsoul-dev` (Ưu tiên Azure CLI / Bicep để khóa cứng `$0`)

#### Bước 1: Tạo Resource Group `rg-wordsoul-dev` & gắn Policy chặn phí trước

```bash
az group create \
  --name rg-wordsoul-dev \
  --location southeastasia \
  --tags project=wordsoul env=dev cost-tier=always-free
```

Ngay sau bước này, áp dụng **Policy A & Policy B** ở [Mục 5.2](#lớp-2-azure-policy-guardrails--resource-lock-chặn-sai-sót-từ-đầu) lên `rg-wordsoul-dev` để mọi thao tác tạo tài nguyên bên dưới đều được kiểm duyệt SKU tự động.

#### Bước 2: Tạo Azure SQL Server & Azure SQL Database Free Offer (`wordsoul-db-dev`)

Khuyến nghị tạo bằng **Azure CLI** (hoặc Bicep) thay vì click Portal để **khóa cứng** `useFreeLimit=true` và `freeLimitExhaustionBehavior=AutoPause`:

```bash
# 1. Tạo SQL Server (hỗ trợ cả Entra ID Admin và SQL Auth)
az sql server create \
  --resource-group rg-wordsoul-dev \
  --name wordsoul-sql-dev-<suffix> \
  --location southeastasia \
  --admin-user wordsoul_admin \
  --admin-password "<MatKhauManh>"

# 2. Mở kết nối cho dịch vụ Azure (bắt buộc cho App Service F1)
az sql server firewall-rule create \
  --resource-group rg-wordsoul-dev \
  --server wordsoul-sql-dev-<suffix> \
  --name AllowAzureServices \
  --start-ip-address 0.0.0.0 \
  --end-ip-address 0.0.0.0

# 3. Tạo DB Free Offer với AutoPause cứng ($0 tuyệt đối)
az sql db create \
  --resource-group rg-wordsoul-dev \
  --server wordsoul-sql-dev-<suffix> \
  --name wordsoul-db-dev \
  --edition GeneralPurpose \
  --family Gen5 \
  --capacity 2 \
  --compute-model Serverless \
  --auto-pause-delay 15 \
  --min-capacity 0.5 \
  --use-free-limit true \
  --free-limit-exhaustion-behavior AutoPause

# 4. Xác minh lại cấu hình Free Limit (bắt buộc thấy useFreeLimit=true và AutoPause)
az sql db show \
  --resource-group rg-wordsoul-dev \
  --server wordsoul-sql-dev-<suffix> \
  --name wordsoul-db-dev \
  --query "{sku:currentSku.name, tier:currentSku.tier, useFreeLimit:useFreeLimit, exhaustion:freeLimitExhaustionBehavior, backupRedundancy:currentBackupStorageRedundancy}"
```

*(Tùy chọn bảo vệ chống xóa nhầm — AZ-104)*: gắn khóa `CanNotDelete` lên SQL Server/DB:

```bash
az lock create \
  --name lock-sql-dev-nodelete \
  --lock-type CanNotDelete \
  --resource-group rg-wordsoul-dev \
  --resource-name wordsoul-sql-dev-<suffix> \
  --resource-type Microsoft.Sql/servers
```

Chuỗi kết nối ADO.NET (tăng **`Connection Timeout=60`** để chịu pha wake-up sau Auto-Pause 15 phút):

```text
# Cách A — SQL Auth (đơn giản, chạy ngay)
Server=tcp:wordsoul-sql-dev-<suffix>.database.windows.net,1433;Initial Catalog=wordsoul-db-dev;Persist Security Info=False;User ID=wordsoul_admin;Password=<mat-khau>;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;

# Cách B — Managed Identity / Entra ID (khuyến nghị cho AZ-104, không cần mật khẩu tĩnh)
Server=tcp:wordsoul-sql-dev-<suffix>.database.windows.net,1433;Initial Catalog=wordsoul-db-dev;Authentication=Active Directory Default;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;
```

> **Ghi chú dùng Cách B (Managed Identity):** Đặt tài khoản Entra ID cá nhân làm *Microsoft Entra admin* của SQL Server, bật **System-Assigned Managed Identity** cho App Service `wordsoul-api-dev-<suffix>`, rồi chạy 1 lần trong `wordsoul-db-dev`:
> ```sql
> CREATE USER [wordsoul-api-dev-<suffix>] FROM EXTERNAL PROVIDER;
> ALTER ROLE db_datareader ADD MEMBER [wordsoul-api-dev-<suffix>];
> ALTER ROLE db_datawriter ADD MEMBER [wordsoul-api-dev-<suffix>];
> ALTER ROLE db_ddladmin ADD MEMBER [wordsoul-api-dev-<suffix>];
> ```

#### Bước 3: Tạo Azure App Service F1 cho `WordSoulApi` (`.NET 10`)

```bash
az appservice plan create \
  --resource-group rg-wordsoul-dev \
  --name asp-wordsoul-dev \
  --location southeastasia \
  --sku F1 \
  --is-linux

az webapp create \
  --resource-group rg-wordsoul-dev \
  --plan asp-wordsoul-dev \
  --name wordsoul-api-dev-<suffix> \
  --runtime "DOTNETCORE:10.0"

# Bật HTTPS Only, TLS 1.2+, Session Affinity (bắt buộc cho SignalR) và Managed Identity
az webapp update \
  --resource-group rg-wordsoul-dev \
  --name wordsoul-api-dev-<suffix> \
  --https-only true \
  --set clientAffinityEnabled=true siteConfig.minTlsVersion=1.2

az webapp identity assign \
  --resource-group rg-wordsoul-dev \
  --name wordsoul-api-dev-<suffix>
```

> **Lưu ý trên Portal:** Nếu tạo qua Portal, ở tab **Monitoring** bắt buộc chọn **Enable Application Insights = `No`**.

**Biến môi trường App Settings cho `wordsoul-api-dev-<suffix>`** *(dùng `__` thay cho `:` trên Linux App Service)*:

| Biến môi trường (`Name`) | Giá trị (`Value`) | Ghi chú từ mã nguồn |
| :--- | :--- | :--- |
| `ASPNETCORE_ENVIRONMENT` | `Staging` | Phân biệt với `Development` (local) và `Production` (prod sau này); giữ `UseHttpsRedirection()` bật |
| `Database__Provider` | `SqlServer` | Kích hoạt EF Core SQL Server (`WordSoul.Infrastructure`) |
| `ConnectionStrings__DefaultConnection` | `<Chuỗi kết nối Bước 2 có Connection Timeout=60>` | Dùng Cách B (Managed Identity) hoặc Cách A (SQL Auth) |
| `AllowedOrigins` | `https://<app-dev-swa>.azurestaticapps.net,https://<admin-dev-swa>.azurestaticapps.net` | Phân tách bằng `,`, **không có `/` ở cuối** — bắt buộc cho CORS + SignalR `.AllowCredentials()` |
| `AppSettings__Token` | `<Chuỗi ngẫu nhiên >= 64 ký tự>` | Khóa ký JWT token *(khác khóa dùng ở local/prod)* |
| `AppSettings__Issuer` | `WordSoulApi` | Issuer JWT |
| `AppSettings__Audience` | `WordSoulApiAudience` | Audience JWT |
| `AppSettings__WebAppUrl` | `https://<app-dev-swa>.azurestaticapps.net` | URL chính của `wordsoul-app-dev` |
| `Redis__ConnectionString` | *(Không tạo hoặc để trống)* | Tự fallback sang In-Memory Cache (`$0`) |
| `Bootstrap__SuperAdmin__Enabled` | `true` | Cho phép `CleanDeployBootstrapService` tạo `SuperAdmin` lần đầu; **tắt về `false`** sau khi boot xong |
| `Bootstrap__SuperAdmin__Username` | `admin_dev` | Tên đăng nhập `SuperAdmin` môi trường `dev` |
| `Bootstrap__SuperAdmin__Email` | `admin-dev@yourdomain.com` | Email đăng nhập `wordsoul-admin-dev` |
| `Bootstrap__SuperAdmin__Password` | `<Mật khẩu mạnh >= 8 ký tự>` | Tối thiểu 8 ký tự theo `CleanDeployBootstrapService.cs` |
| `Pronunciation__UseLiveProvider` | `false` | Chỉ bật `true` khi test Azure Speech F0 |
| `Features__ExternalProviders__TtsLiveEnabled` | `false` | Chỉ bật `true` khi test TTS F0 |
| `Features__ExternalProviders__AiVocabularyLiveEnabled` | `false` | Chỉ bật `true` nếu gắn Gemini API key |
| `Features__ExternalProviders__ImageSearchLiveEnabled` | `false` | Chỉ bật `true` nếu gắn Unsplash API key |
| `Features__ReleaseGates__C0T002Satisfied` | `false` | Chỉ bật `true` khi bật live Speech/AI/Image provider |

#### Bước 4: Tạo 2 Azure Static Web Apps (Free) cho `wordsoul-app-dev` & `wordsoul-admin-dev`

Tạo 2 Static Web Apps (Plan `Free`, region `East Asia`) trong `rg-wordsoul-dev`:
1. **`wordsoul-app-dev`** (React 19 + Vite SPA): chọn Deployment source `Other` để chủ động dùng token qua GitHub Environment `dev`, lưu deployment token vào secret `AZURE_SWA_TOKEN_APP_DEV`.
2. **`wordsoul-admin-dev`** (Next.js 16 Hybrid): chọn `Other`, lưu deployment token vào secret `AZURE_SWA_TOKEN_ADMIN_DEV`.

Sau khi có 2 domain `https://*.azurestaticapps.net`, quay lại App Service `wordsoul-api-dev-<suffix>` cập nhật `AllowedOrigins` và `AppSettings__WebAppUrl`.

#### Bước 5: Chuẩn hóa Luồng Git & GitHub Actions (`Local ➔ Dev ➔ Prod`)

**3 workflow CI/CD chuẩn hóa trong `.github/workflows/`:**
- [deploy-backend.yml](../../.github/workflows/deploy-backend.yml): Build `.NET 10` và deploy lên Azure App Service bằng **OIDC (`azure/login@v2`)** (không dùng Publish Profile tĩnh).
- [deploy-web-app.yml](../../.github/workflows/deploy-web-app.yml): Build `wordsoul-app` (Vite) và upload lên Azure Static Web Apps.
- [deploy-admin.yml](../../.github/workflows/deploy-admin.yml): Build & deploy `wordsoul-admin` (Next.js Hybrid) lên Azure Static Web Apps.

**Cấu trúc Git & GitHub Environments chuẩn mục tiêu:**

| Thành phần | Môi trường `dev` (Bật ngay) | Môi trường `prod` (Tạo sẵn, bật sau) |
| :--- | :--- | :--- |
| **Nhánh trigger** | `push` vào `develop` | `push` vào `main` (hoặc `workflow_dispatch`) |
| **GitHub Environment** | `dev` (tự động deploy) | `prod` (**Required reviewers = bạn**, chặn deploy nhầm) |
| **Xác thực Azure Backend** | **OIDC (`azure/login@v2`)** + Federated Credential cho `environment:dev`, gán RBAC **`Website Contributor`** trên `wordsoul-api-dev-<suffix>` | **OIDC (`azure/login@v2`)** + Federated Credential cho `environment:prod`, gán RBAC **`Website Contributor`** trên `wordsoul-api-prod-<suffix>` |
| **Variables theo Environment** | `AZURE_WEBAPP_NAME`, `API_BASE_URL` (trỏ API dev) | `AZURE_WEBAPP_NAME`, `API_BASE_URL` (trỏ API prod) |
| **Secrets theo Environment** | `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_SWA_TOKEN_APP`, `AZURE_SWA_TOKEN_ADMIN` | Bộ secret tách biệt hoàn toàn cho `prod` |

> [!NOTE]
> **Về Migration trong CI/CD:** Vì [Program.cs](../WordSoul.Api/Program.cs#L663-L704) đã chạy `db.Database.Migrate()` tự động khi API khởi động, ở giai đoạn `dev` bạn không bắt buộc phải mở firewall GitHub Runner để chạy `dotnet ef database update` trong workflow (tránh phải mở rộng SQL Firewall hay lưu `DB_CONNECTION_STRING` chứa mật khẩu trên GitHub). Khi triển khai `prod` về sau mới tách bước migration có kiểm soát riêng.

#### Bước 6: Kiểm chứng `dev` & Khởi tạo Dữ liệu Chơi Game

1. Merge nhánh tính năng từ `local` vào `develop` ➔ GitHub Actions tự build & deploy lên `rg-wordsoul-dev`.
2. Gọi `GET https://wordsoul-api-dev-<suffix>.azurewebsites.net/health` (chờ ~15–30s ở lần đầu khi SQL Auto-Pause thức dậy) và xác nhận HTTP `200`:
   ```json
   {
     "status": "healthy",
     "database": "connected",
     "provider": "Microsoft.EntityFrameworkCore.SqlServer"
   }
   ```
   *(Dùng `/healthz` để kiểm tra riêng tiến trình API mà không đánh thức SQL Server.)*
3. Đăng nhập `wordsoul-admin-dev` bằng tài khoản `SuperAdmin` vừa bootstrap ➔ vào `/dashboard` kiểm tra **Clean-Deploy Setup Readiness** ➔ bấm **Import Starter Pack** để nạp dữ liệu chơi thử.
4. Đổi mật khẩu `SuperAdmin` và đặt `Bootstrap__SuperAdmin__Enabled=false` trên App Service `dev`.

---

## 5. Thắt chặt Policy `$0` & Cơ chế Dừng Ngay cho `rg-wordsoul-dev`

> [!CAUTION]
> **Nguyên lý tính tiền của Azure:**
> 1. Trên gói **Pay-As-You-Go**, **Cost Management Budget chỉ gửi cảnh báo, KHÔNG tự tắt tài nguyên**.
> 2. Mọi Policy & Kill-Switch bên dưới chỉ gán trên phạm vi **`rg-wordsoul-dev`** để sau này **`rg-wordsoul-prod`** không bị khóa cứng bởi rule của `dev`.

### Lớp 1: Hard-Stop Tức Thời trong Azure SQL Engine (`AutoPause`)

- Khi `wordsoul-db-dev` chạm bất kỳ ngưỡng nào trong 3 ngưỡng: **`100,000 vCore-seconds/tháng`**, **`32 GB data`**, hoặc **`32 GB backup storage`**, Azure tự động **tạm dừng và khóa kết nối tới đầu tháng sau** — tuyệt đối `$0`.
- **Tránh bẫy bất khả đảo ngược (`BillOverUsage`)**: luôn tạo bằng lệnh CLI ở Bước 2 (hoặc Bicep) với `--use-free-limit true --free-limit-exhaustion-behavior AutoPause`. Không bật Long-Term Retention (LTR) hay RA-GRS.

### Lớp 2: Azure Policy Guardrails & Resource Lock (Chặn sai sót từ đầu)

Gán 2 Custom Policy (`effect: deny`) trực tiếp lên **`rg-wordsoul-dev`**:

1. **Policy A — Chỉ cho phép SKU Free trên `rg-wordsoul-dev`:**
   ```json
   {
     "if": {
       "anyOf": [
         {
           "allOf": [
             { "field": "type", "equals": "Microsoft.Web/serverfarms" },
             { "field": "Microsoft.Web/serverfarms/sku.name", "notEquals": "F1" }
           ]
         },
         {
           "allOf": [
             { "field": "type", "equals": "Microsoft.Web/staticSites" },
             { "field": "Microsoft.Web/staticSites/sku.name", "notEquals": "Free" }
           ]
         },
         {
           "allOf": [
             { "field": "type", "equals": "Microsoft.CognitiveServices/accounts" },
             { "field": "Microsoft.CognitiveServices/accounts/sku.name", "notEquals": "F0" }
           ]
         }
       ]
     },
     "then": { "effect": "deny" }
   }
   ```

2. **Policy B — Cấm tạo dịch vụ phát sinh phí ẩn & khóa SKU SQL tối đa 2 vCore Serverless:**
   ```json
   {
     "if": {
       "anyOf": [
         {
           "field": "type",
           "in": [
             "Microsoft.Cache/Redis",
             "Microsoft.Insights/components",
             "Microsoft.OperationalInsights/workspaces",
             "Microsoft.KeyVault/vaults",
             "Microsoft.ContainerRegistry/registries",
             "Microsoft.Sql/servers/elasticPools",
             "Microsoft.Network/publicIPAddresses",
             "Microsoft.Network/natGateways",
             "Microsoft.Network/privateEndpoints"
           ]
         },
         {
           "allOf": [
             { "field": "type", "equals": "Microsoft.Sql/servers/databases" },
             { "field": "name", "notEquals": "master" },
             {
               "field": "Microsoft.Sql/servers/databases/sku.name",
               "notIn": ["GP_S_Gen5_1", "GP_S_Gen5_2"]
             }
           ]
         }
       ]
     },
     "then": { "effect": "deny" }
   }
   ```

3. **Áp dụng Policy lên `rg-wordsoul-dev` bằng Azure CLI:**
   ```bash
   az policy definition create --name wordsoul-dev-free-skus-only --rules policy-free-skus.json --mode All
   az policy definition create --name wordsoul-dev-block-paid-services --rules policy-block-paid.json --mode All

   RG_ID=$(az group show --name rg-wordsoul-dev --query id -o tsv)
   az policy assignment create --name enforce-dev-free-skus --policy wordsoul-dev-free-skus-only --scope "$RG_ID"
   az policy assignment create --name enforce-dev-block-paid --policy wordsoul-dev-block-paid-services --scope "$RG_ID"
   ```

### Lớp 3: Kill-Switch Tự Động — Ngắt `dev` Khi Phát Sinh Phí

Kết hợp **Cost Budget (`$1.00`)** + **Action Group** + **Azure Automation Account (`aa-wordsoul-dev-killswitch`, miễn phí 500 phút/tháng)**:

1. Bật **System-Assigned Managed Identity** cho `aa-wordsoul-dev-killswitch`, gán quyền **`Contributor`** trên phạm vi **`rg-wordsoul-dev`** (chỉ giới hạn trong `dev`).
2. Tạo PowerShell Runbook (`7.2`):
   ```powershell
   param(
       [string]$ResourceGroupName = "rg-wordsoul-dev",
       [string]$AppServiceName = "wordsoul-api-dev-<suffix>",
       [string]$SqlServerName = "wordsoul-sql-dev-<suffix>"
   )

   Connect-AzAccount -Identity | Out-Null

   # 1. Dừng App Service để ngắt toàn bộ HTTP & 10 BackgroundServices
   Stop-AzWebApp -ResourceGroupName $ResourceGroupName -Name $AppServiceName -Force
   Write-Output "Stopped App Service: $AppServiceName"

   # 2. Cô lập ngay Azure SQL Server khỏi mọi mạng (ngưng tiêu thụ vCore)
   Set-AzSqlServer -ResourceGroupName $ResourceGroupName -ServerName $SqlServerName -PublicNetworkAccess "Disabled"
   Write-Output "Disabled PublicNetworkAccess on SQL Server: $SqlServerName"
   ```
3. Gắn Runbook vào **Action Group** `ag-wordsoul-dev-emergency-stop` và nối vào **Budget `$1.00`** trên `rg-wordsoul-dev` với điều kiện `Actual >= 1%` (`$0.01`) và `Forecasted >= 100%` (`$1.00`).
4. *(Hiểu đúng độ trễ)*: Billing telemetry của Azure chậm vài giờ (~8–24h). Do đó **Lớp 1 (`AutoPause`) + Lớp 2 (`Azure Policy`)** là lớp khóa tức thời 0ms, còn Lớp 3 là công tắc tổng dự phòng.

### Lớp 4: Giám sát & An toàn `$0`

- **Không bật Application Insights / Log Analytics** trên `rg-wordsoul-dev`.
- Theo dõi lỗi thực tế bằng **App Service Log Stream** (`az webapp log tail`) + **Platform Metrics** (CPU, Memory, HTTP 5xx) — hoàn toàn miễn phí.
- Tạo **Activity Log Alert (`$0`)** trên `rg-wordsoul-dev` gửi email mỗi khi có thao tác xóa tài nguyên, sửa cấu hình SQL Firewall hoặc sự cố Service Health.
- Giữ log file cục bộ `logs/log-.txt` không vượt quota `1 GB` ổ cứng App Service F1.

---

## 6. Quy tắc Vận hành Sống còn cho `dev` (`$0`)

1. **TUYỆT ĐỐI KHÔNG dùng UptimeRobot / Cron-Job ping `/health` 24/7:**
   - Trong [Program.cs](../WordSoul.Api/Program.cs#L344-L424), `WordSoul.Api` chạy **10 `BackgroundService`** nội bộ (như `SetMutationWorker` mỗi `1 giây`, `MatchmakingWorker` mỗi `5 giây`, `LearningSessionCompletionWorker` mỗi `30 giây`, `MatchExpirationWorker` mỗi `1 phút`).
   - Nếu ping `/health` liên tục khiến App Service F1 không ngủ, các worker sẽ giữ SQL Server thức 24/7 ➔ không bao giờ chạm ngưỡng Auto-Pause 15 phút ➔ đốt sạch `100,000 vCore-seconds` chỉ sau **~2.3 ngày** và dễ chạm trần **60 CPU-minutes/ngày** của F1.
   - **Cách đúng:** để App Service F1 tự ngủ khi không test (~20 phút idle), kéo theo toàn bộ worker dừng và Azure SQL tự Auto-Pause sau 15 phút. Với nhu cầu dev/test vài giờ mỗi ngày, `100,000 vCore-seconds` (~`55.5 giờ` hoạt động thực/tháng) đủ dùng cả tháng ở mức `$0`.
2. **Xử lý Cold Start ở Request đầu tiên:**
   - Khi mở `dev` sau thời gian nghỉ, App Service F1 (~15–25s) và Azure SQL Auto-Pause (~5–15s) cùng thức dậy. Luôn giữ `Connection Timeout=60` trong chuỗi kết nối.
3. **Giới hạn SignalR trên Linux F1:**
   - Linux F1 giới hạn **5 kết nối WebSocket đồng thời** (và luôn bật `Session affinity = On`), đủ cho dev test cá nhân hoặc 2 người test PvP.

---

## 7. Kế hoạch Môi trường `prod` (Tương lai — Chưa triển khai ngay)

Mục này chỉ đóng vai trò **bản thiết kế đích** khi WordSoul hoàn thiện các Milestone cốt lõi và sẵn sàng đón người dùng thật. **Không tạo bất kỳ resource nào bên dưới ở giai đoạn hiện tại.**

### Kiến trúc `prod` chi phí nhỏ dự kiến (`rg-wordsoul-prod`)

| Thành phần | Lựa chọn tối ưu chi phí nhỏ cho `prod` | Ước tính chi phí/tháng | Lý do nâng cấp so với `dev` (`$0`) |
| :--- | :--- | :--- | :--- |
| **Backend API** | **Azure Container Apps (Consumption)** *(ưu tiên)* hoặc **App Service Basic B1** | `~$0 – $5` (ACA theo tải) hoặc `~$13` (B1) | Bỏ trần 60 CPU-min/ngày, bỏ giới hạn 5 WebSocket SignalR, hỗ trợ Custom Domain + SSL miễn phí (B1 có thêm Always On). |
| **Database** | **Azure SQL Database Basic (5 DTU, 2 GB)** hoặc nâng Serverless trả phí theo tải | `~$5/tháng` (Basic) | Không bị khóa DB tới hết tháng khi vượt 100k vCore-s, không bị trễ wake-up 15s khi người dùng vào app. |
| **Web & Admin** | **2x Azure Static Web Apps (Free)** | **`$0/tháng`** | 100 GB bandwidth + 2 custom domains + SSL đã dư dùng cho giai đoạn đầu. |
| **Secrets** | **Azure Key Vault (RBAC)** + Managed Identity | `< $0.5/tháng` | Tập trung quản lý JWT secret, OAuth, Cloudinary, Speech key và xoay khóa an toàn. |
| **Monitoring** | **Log Analytics Workspace (Daily Cap `0.1 GB/ngày`)** + Metric Alerts chọn lọc | `~$0 – $1/tháng` | Nằm dưới ngưỡng 5 GB miễn phí/tháng, có KQL truy vết lỗi production. |
| **Domain & DNS** | Custom Domain (Cloudflare DNS `$0` hoặc Azure DNS `~$0.5/tháng`) | `$0 – $0.5/tháng` | Dùng domain chính thức cho `app`, `admin`, `api`. |

**Quy trình thăng cấp `dev ➔ prod` khi sẵn sàng:**
1. Nhân bản cấu hình hạ tầng từ Bicep `dev.bicepparam` sang `prod.bicepparam` triển khai vào `rg-wordsoul-prod` độc lập.
2. Kích hoạt GitHub Environment `prod` (bắt buộc **Required Reviewers** duyệt tay trước khi workflow nhánh `main` chạy).
3. Đặt `ASPNETCORE_ENVIRONMENT=Production`, khóa `Bootstrap__SuperAdmin__Enabled=false` ngay sau lần khởi tạo đầu tiên, tách riêng JWT secret và DB connection string với `dev`.
4. Chạy tách bước **EF Core Migration** (và kiểm chứng rollback/backup PITR) trước khi mở traffic thật.

---

## 8. Bản đồ Thực hành AZ-104 Gắn với Giai đoạn `dev` (`$0`)

Khi triển khai môi trường `dev` theo tài liệu này, bạn đồng thời thực hành trọn vẹn các kỹ năng lõi của chứng chỉ **AZ-104** mà không tốn chi phí:

| Domain AZ-104 | Hạng mục thực hành trực tiếp trên `rg-wordsoul-dev` (`$0`) |
| :--- | :--- |
| **Identities & Governance (20–25%)** | Tạo Entra App Registration + **OIDC Federated Credentials** cho GitHub Actions; bật **Managed Identity** cho App Service kết nối SQL; gán RBAC tối thiểu (`Website Contributor`); triển khai **Custom Azure Policy (`Deny`)**, **Tags**, **Resource Lock (`CanNotDelete`)**, **Cost Budget + Action Group**. |
| **Compute & IaC (20–25%)** | Đóng gói hạ tầng `rg-wordsoul-dev` bằng **Bicep** (`infra/`), chạy `az deployment group what-if`; quản lý App Service Plan/Web App Settings; *(tùy chọn)* đóng gói `Dockerfile` chạy trên **Azure Container Apps Free**. |
| **Networking (15–20%)** | Cấu hình **HTTPS Only / TLS 1.2+**, **Azure SQL Firewall rules**, **App Service Access Restrictions** (IP rule & priority). *(Các phần tốn phí như VNet Peering, Private Endpoint, App Gateway ôn trên Microsoft Learn Sandbox riêng.)* |
| **Monitor & Backup (10–15%)** | Cấu hình **Activity Log Alerts (`$0`)**, theo dõi **Platform Metrics** & **Log Stream**; diễn tập 1 lần **Point-in-Time Restore (PITR)** trên quota backup 32 GB miễn phí của Azure SQL rồi xóa DB phục hồi thử. |

---

## 9. Checklist Triển khai Theo Giai đoạn

### Giai đoạn 1 — Dựng `dev` trên Azure (`$0` — Thực hiện ngay)

- [ ] Tạo Resource Group `rg-wordsoul-dev` (`Southeast Asia`) kèm bộ Tags chuẩn (`project`, `env`, `cost-tier`).
- [ ] Áp dụng **Policy A + Policy B (`Deny`)** lên `rg-wordsoul-dev` trước khi tạo resource.
- [ ] Tạo **Azure SQL Server + `wordsoul-db-dev` Free Offer** bằng CLI/Bicep (`useFreeLimit=true`, `AutoPause`), kiểm chứng bằng `az sql db show`, gắn **Lock `CanNotDelete`**.
- [ ] Tạo **App Service Plan F1 + `wordsoul-api-dev-<suffix>` (`.NET 10`)**, tắt Application Insights, bật `HTTPS Only`, `TLS 1.2+`, `Session Affinity`, **Managed Identity**, cấu hình App Settings (`ASPNETCORE_ENVIRONMENT=Staging`, `Connection Timeout=60`).
- [ ] Tạo **Automation Account Kill-Switch** (`aa-wordsoul-dev-killswitch`) + **Action Group** + **Budget `$1.00`** (`Actual >= 1%`) + **Activity Log Alert (`$0`)**.
- [ ] Tạo **2 Azure Static Web Apps (Free)** cho `wordsoul-app-dev` & `wordsoul-admin-dev`; cập nhật `AllowedOrigins` và `AppSettings__WebAppUrl` trên App Service.
- [ ] Chuẩn hóa GitHub Actions sang nhánh `develop` + GitHub Environment `dev` + **OIDC** (bỏ Publish Profile tĩnh).
- [ ] Gọi `GET /health` xác nhận `"status": "healthy"`, đăng nhập `wordsoul-admin-dev` chạy **Import Starter Pack**, đổi mật khẩu `SuperAdmin` rồi tắt `Bootstrap__SuperAdmin__Enabled=false`.

### Giai đoạn 2 — Mở rộng `prod` (Tương lai — Chỉ làm khi sẵn sàng phát hành)

- [ ] Tạo `rg-wordsoul-prod` tách biệt (từ `prod.bicepparam`), chọn gói Compute/DB nhỏ ở Mục 7.
- [ ] Cấu hình GitHub Environment `prod` có Required Reviewers cho nhánh `main` + OIDC riêng.
- [ ] Gắn Custom Domain, Key Vault (RBAC), Log Analytics (Daily Cap `< 5 GB/tháng`) và diễn tập khôi phục PITR.

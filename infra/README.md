# WordSoul Azure Infrastructure (Bicep IaC)

Thư mục này đóng gói toàn bộ hạ tầng **Microsoft Azure** của WordSoul theo mô hình `dev ($0 Always Free)` ➔ `prod (tương lai)`.

## Cấu trúc

- `main.bicep`: Khai báo toàn bộ tài nguyên (Azure SQL Server + SQL Database Free Offer `AutoPause`, Lock `CanNotDelete`, App Service Plan Linux F1 + Web App `.NET 10` kèm Managed Identity, 2 Static Web Apps Free, User-Assigned Managed Identity + OIDC Federated Credential, RBAC `Website Contributor`).
- `dev.bicepparam`: Bộ tham số không chứa bí mật cho môi trường `dev` (`eastasia`, suffix `giida`, `$0`).
- `policies/`: 2 Custom Azure Policy (`Deny`) chặn SKU trả phí và dịch vụ phát sinh phí ẩn trên `rg-wordsoul-dev`.

## Quy tắc bảo mật

- **Không bao giờ** ghi mật khẩu SQL, JWT secret hay mật khẩu `SuperAdmin` vào `dev.bicepparam` hoặc Git. File `dev.bicepparam` đọc 3 biến môi trường tạm thời lúc chạy triển khai (`WS_SQL_ADMIN_PASSWORD`, `WS_JWT_SIGNING_KEY`, `WS_SUPERADMIN_PASSWORD`).

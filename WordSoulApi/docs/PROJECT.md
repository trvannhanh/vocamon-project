# WordSoul Project

## Mục tiêu

WordSoul là hệ sinh thái học từ vựng tiếng Anh có ôn tập lặp lại, tiến độ, gamification, cộng đồng, quản trị và nhiều client. Repository gồm:

- `WordSoulApi/`: .NET 10 (LTS) API, domain, application, infrastructure, workers và tests.
- `wordsoul-app/`: learner web bằng React/Vite.
- `wordsoul-admin/`: admin web bằng Next.js.
- `wordsoul-mobile/`: mobile bằng Expo/React Native.

## Ranh giới kỹ thuật

- Luồng API: Domain → Application → Infrastructure → API composition.
- SQL Server giữ dữ liệu quan hệ bền vững; Redis dùng cho cache/coordination; tài sản lớn dùng media/blob storage.
- API là nguồn sự thật cho danh tính, quyền, ownership, tiến độ, phần thưởng và trạng thái nghiệp vụ.
- Mọi mutation nhạy cảm phải xét authentication, authorization, account state, ownership, idempotency/concurrency và audit phù hợp.
- Không để secret, token, PII thật, payload nhà cung cấp hoặc generated output vào Git hay tài liệu.

## Cách làm việc

Quy trình: **sửa theo dependency → kiểm tra phù hợp → cập nhật task → commit**.

- Làm tiếp công việc đã được yêu cầu, tự chọn giải pháp triển khai thông thường và bảo toàn thay đổi có sẵn của người dùng.
- Chỉ đọc mã nguồn/tài liệu liên quan đến thay đổi. Tài liệu đánh số là tham khảo; các quy định thủ tục cũ không tạo điều kiện chặn công việc.
- Không yêu cầu reviewer, agent review, chữ ký, Evidence ID, biên bản, checklist REL/CT hoặc bước bàn giao để bắt đầu hay hoàn thành một thay đổi.
- [TASKS.md](./TASKS.md) giữ trạng thái và kết quả ngắn gọn; Git lưu lịch sử công việc. [DECISIONS.md](./DECISIONS.md) chỉ ghi quyết định lâu dài cần cho triển khai sau này.
- Chỉ hỏi người dùng khi có thông tin còn thiếu ảnh hưởng đến kết quả, thay đổi phạm vi đáng kể hoặc thao tác cần họ thực hiện. Không xin phép lại cho công việc đã được yêu cầu.
- Chạy test/build/lint phù hợp với phần sửa; không chạy lại toàn bộ chỉ để đáp ứng thủ tục. Nêu rõ phần chưa kiểm được và bước tiếp theo.

## Git và môi trường

- Chỉ stage các file thuộc thay đổi; commit local khi kiểm tra đã đảm bảo. Push/deploy thực hiện khi người dùng yêu cầu.
- Giữ secret và dữ liệu cá nhân ngoài Git/log. Không cần quy trình phân loại `PUBLIC`/`INTERNAL`/`RESTRICTED` hay hồ sơ xét duyệt để commit công việc thông thường.
- Thay đổi dữ liệu thật phải thuộc phạm vi đã yêu cầu. Giới hạn quyền của công cụ hoặc tài khoản Windows được xử lý trực tiếp và giải thích cụ thể.

## Definition of Done chung

Một task được hoàn thành khi:

1. Thay đổi đáp ứng yêu cầu, dependency kỹ thuật và phạm vi đang thực hiện.
2. Kiểm tra phù hợp đã đạt; phần chưa kiểm được được ghi rõ, không coi là đã đạt.
3. Kết quả được ghi ngắn gọn trong `TASKS.md` và các file liên quan được commit.

## Lệnh kiểm tra thường dùng

- API: `dotnet test WordSoulApi/WordSoulApi.sln` hoặc `dotnet build WordSoulApi/WordSoulApi.sln`.
- LocalDB là instance theo tài khoản Windows: sandbox `Nhanh\CodexSandboxOffline` chỉ kiểm tra model/sinh script; việc `database update` cho instance của `Nhanh\tranv` phải chạy trong PowerShell của chính tài khoản đó. Lỗi `Cannot create an automatic instance` từ sandbox không chứng minh database hoặc migration bị hỏng.
- Learner web: chạy lint, test và build liên quan trong `wordsoul-app`.
- Admin: chạy lint và build trong `wordsoul-admin`.
- Mobile: chạy `npx tsc --noEmit` và kiểm tra hành trình Expo bị tác động.
- Task tài liệu: kiểm tra liên kết Markdown, bảng, trạng thái và phạm vi diff; không cần build mã nguồn.

## Tài liệu chi tiết khi cần

- [Tổng quan cũ](./01-tong-quan/TONG-QUAN-HE-THONG.md)
- [Danh mục module](./02-modules/README.md)
- [Kế hoạch Giai đoạn A](./03-ke-hoach-giai-doan-a/KE-HOACH-TRIEN-KHAI-GIAI-DOAN-A-B.md)
- [REL/CT Lát 0](./04-thuc-thi/lat-0/README.md)
- [Bộ kiểm tra Cổng A](./05-bang-chung/cong-a/README.md)

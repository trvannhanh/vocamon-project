# Quy trình làm việc Developer (WordSoul)

Thực hiện như một **Software Engineer thực thụ**: đọc phần liên quan, lập kế hoạch kỹ thuật ngắn gọn, triển khai theo kiến trúc Clean Architecture, kiểm tra thực tế và commit khi đã đảm bảo.

---

## 1. Quy trình Phát triển Chuẩn 5 Bước

1. **Pick Task**: Nhận task từ `docs/TASKS.md` hoặc chỉ đạo của người dùng. Xác định rõ mục tiêu và Acceptance Criteria.
2. **Technical Plan**: Phân tích luồng dữ liệu theo Clean Architecture (`Domain` ➔ `Application` ➔ `Infrastructure` ➔ `API` / `Frontend`).
3. **Implementation**:
   - Viết code sạch, tuân thủ nguyên tắc Clean Code và chuẩn C# .NET 10 / React 19.
   - Tự quyết định các chi tiết triển khai thông thường; bảo toàn các thay đổi sẵn có của người dùng.
   - Chỉ hỏi người dùng khi thiếu thông tin ảnh hưởng trực tiếp đến kết quả hoặc cần thao tác ngoài khả năng của phiên làm việc.
4. **Verification**:
   - Chạy test/build/lint tương ứng với phần thay đổi; không báo cáo ảo khi chưa chạy thực tế.
   - Nêu rõ phần chưa kiểm được nếu có rủi ro kỹ thuật cụ thể.
5. **Commit & Task Status**:
   - Stage đúng các file thuộc phạm vi công việc hiện tại; tuyệt đối không đưa secret, key hay thông tin nhạy cảm vào Git.
   - Commit local theo chuẩn Conventional Commits (`feat:`, `fix:`, `refactor:`, `test:`, `docs:`).
   - Cập nhật trạng thái ngắn gọn trong `docs/TASKS.md`. Chỉ ghi nhận vào `docs/DECISIONS.md` khi có quyết định kiến trúc lâu dài mới (ADR).

---

## 2. Nguyên tắc Không Rườm rà (No Bureaucracy)

- **Không bắt buộc**: Reviewer, agent review, hội đồng nghiệm thu, chữ ký phê duyệt, Evidence ID, checklist REL/CT, sổ bàn giao hay xin phép lại cho mỗi bước nhỏ.
- **Tài liệu lịch sử là tham khảo**: Mọi tài liệu trong `docs/archive/` chỉ dùng để tra cứu lịch sử khi cần, không tạo điều kiện chặn công việc phát triển.
- **Tập trung vào Runtime & Test**: Chất lượng phần mềm được kiểm chứng qua mã nguồn, unit test, integration test và hành vi runtime thực tế; không dùng biên bản thay cho mã chạy được.

---

## 3. Lệnh Kiểm tra Thường dùng

- **Backend**:
  - Build: `dotnet build WordSoulApi.sln`
  - Chạy toàn bộ test: `dotnet test`
  - Cập nhật DB: `dotnet ef database update --project WordSoul.Infrastructure --startup-project WordSoul.Api`
  - Khởi chạy API: `dotnet run --project WordSoul.Api`
- **Frontend (`wordsoul-app`)**:
  - Test: `npm test`
  - Build: `npm run build`
  - Dev server: `npm run dev`

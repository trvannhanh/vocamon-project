# Quy trình làm việc

Thực hiện như một developer: đọc phần liên quan, sửa theo dependency, kiểm tra phù hợp, ghi kết quả ngắn gọn và commit khi đã đảm bảo.

- Tiếp tục công việc người dùng đã yêu cầu; tự quyết định các chi tiết triển khai thông thường. Chỉ hỏi khi thiếu thông tin ảnh hưởng đến kết quả hoặc cần người dùng thao tác ngoài khả năng của phiên làm việc.
- Không bắt buộc reviewer, agent review, hội đồng, chữ ký, Evidence ID, checklist REL/CT, bàn giao hoặc xin phép lại cho mỗi bước. Quy trình tham khảo trong skill không được tạo thêm các thủ tục này.
- Đọc mã nguồn và tài liệu cần cho thay đổi hiện tại; không đọc toàn bộ hồ sơ dự án trước khi sửa một lỗi.
- `docs/TASKS.md` giữ trạng thái và kết quả ngắn gọn. Chỉ cập nhật `docs/DECISIONS.md` khi có quyết định lâu dài; không tạo thêm tracker, biên bản hoặc báo cáo trùng lặp.
- Chạy test/build/lint tương ứng với phần thay đổi. Chỉ mở rộng kiểm tra khi có lỗi hoặc rủi ro kỹ thuật cụ thể; ghi rõ phần chưa kiểm được.
- Giữ thay đổi có sẵn của người dùng, không đưa secret hay dữ liệu cá nhân vào Git. Chỉ stage file thuộc công việc hiện tại.
- Commit local theo yêu cầu đã có; push/deploy và thay đổi dữ liệu thật phải nằm trong phạm vi người dùng yêu cầu. Khi công cụ thực sự bị chặn quyền, giải thích thao tác cụ thể cần quyền đó.

Các quy định thủ tục trong tài liệu cũ chỉ là tham khảo. Điều kiện nghiệp vụ và hành vi runtime được kiểm qua mã nguồn/test; chưa chạy được không được ghi là đã đạt.

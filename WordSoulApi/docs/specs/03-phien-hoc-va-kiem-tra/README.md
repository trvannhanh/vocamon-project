# M03 — Phiên học và kiểm tra

## Tài liệu phân tích và lập kế hoạch

- [Tổng hợp luồng câu hỏi Phiên học & Ôn tập (v1–v4)](../../LEARNING_QUESTION_FLOW.md)
- [Prompt phân tích chuyên sâu](../../90-luu-tru/PROMPT-PHAN-TICH-MODULE-MAU.md)
- [Kết quả phân tích chuyên sâu](PHAN-TICH-CHUYEN-SAU.md)
- [Backlog task](TASK-BACKLOG.md)
- [Quyết định mở](QUYET-DINH-MO.md)

## Mô tả module

| Trường | Nội dung |
|---|---|
| Tên module | Phiên học và kiểm tra |
| Mục đích | Chuyển học liệu thành trải nghiệm học có trình tự, ghi nhận câu trả lời đáng tin cậy và tạo kết quả phiên để các module tiến độ và gamification sử dụng. |
| Phạm vi trách nhiệm | **Chịu trách nhiệm:** tạo phiên học mới hoặc phiên ôn; chọn danh sách từ cho phiên theo đầu vào; xây trình tự hoạt động; cung cấp câu hỏi; tiếp nhận và đánh giá câu trả lời; ghi số lần thử, độ chính xác và trạng thái hoàn thành; tổng kết phiên. **Không chịu trách nhiệm:** sở hữu nội dung từ, tính lịch ôn dài hạn, quản lý số dư phần thưởng, xác định nhiệm vụ hoặc gửi nhắc học. |
| Đầu vào (Input) | Danh tính người học; bộ từ đã chọn từ module nội dung; danh sách từ đến hạn từ module ôn tập; câu trả lời và thời gian tương tác từ người học; chính sách luồng học và phần thưởng từ quản trị; hiệu ứng hỗ trợ hợp lệ từ module tài sản. |
| Đầu ra (Output) | Câu hỏi và phản hồi học tập cho người dùng; bản ghi câu trả lời; trạng thái từng từ và kết quả hoàn thành phiên cho module ôn tập; sự kiện tiến độ cho nhiệm vụ/thành tựu; điều kiện nhận kinh nghiệm hoặc phần thưởng cho module kinh tế; số liệu phiên cho quản trị. |
| Phụ thuộc (Dependencies) | Danh tính và hồ sơ; nội dung từ vựng; ôn tập ngắt quãng và tiến độ; thú cưng, vật phẩm và kinh tế phần thưởng; nhiệm vụ và thành tựu; quản trị, cấu hình và quan sát. |
| Người dùng/vai trò liên quan | Người học tương tác trực tiếp; quản trị viên theo dõi gián tiếp; các module tiến độ và gamification tiêu thụ kết quả. |
| Độ ưu tiên | Cao |
| Độ phức tạp ước tính | Cao |
| Rủi ro/Điểm cần lưu ý | Mất hoặc ghi trùng câu trả lời; người dùng gửi sai bước; lộ đáp án trước thời điểm phù hợp; tiêu chí đúng/sai quá cứng với ngôn ngữ; hoàn thành phiên nhiều lần để nhận thưởng; thay đổi luồng học làm lịch sử cũ không còn giải thích được; phiên bị gián đoạn giữa chừng. |

## Năng lực nghiệp vụ chính

- Khởi tạo phiên học bộ từ và phiên ôn theo danh sách đến hạn.
- Điều phối nhiều hình thức như thẻ ghi nhớ, điền từ, chọn đáp án và nghe.
- Giữ đúng thứ tự các giai đoạn học, gợi nhớ và phản hồi.
- Ghi nhận từng lần trả lời và ngăn kết quả lặp ngoài ý muốn.
- Hoàn thành phiên theo đúng loại phiên và tạo một kết quả thống nhất.
- Phát sinh sự kiện học tập để cập nhật tiến độ, mục tiêu và phần thưởng.

## Điểm cần làm rõ

- Một phiên có giới hạn số từ, thời lượng hoặc số lần tạm dừng không?
- Người dùng có được bỏ qua từ, quay lại câu trước hoặc tiếp tục phiên trên thiết bị khác không?
- Câu trả lời gần đúng, biến thể chính tả và nhiều nghĩa hợp lệ được chấm như thế nào?
- Khi chính sách luồng câu hỏi thay đổi, phiên đang diễn ra và lịch sử cũ được xử lý ra sao?

# M08 — Đấu trường và phòng thử thách

## Tài liệu phân tích

- [Phân tích chuyên sâu](PHAN-TICH-CHUYEN-SAU.md)
- [Task backlog](TASK-BACKLOG.md)
- [Quyết định mở](QUYET-DINH-MO.md)
- [Chốt cân bằng hiệu ứng trận đấu](CHOT-CAN-BANG-HIEU-UNG.md)
- [Chốt hợp đồng bộ câu hỏi trận đấu](CHOT-HOP-DONG-BO-CAU-HOI.md)
- [Thiết kế phạm vi câu hỏi PvE](THIET-KE-PHAM-VI-CAU-HOI-PVE.md)

## Mô tả module

| Trường | Nội dung |
|---|---|
| Tên module | Đấu trường và phòng thử thách |
| Mục đích | Tạo thử thách kiến thức có tính đối kháng để tăng động lực, cho phép người học sử dụng bộ sưu tập thú cưng và thể hiện năng lực trong môi trường công bằng. |
| Phạm vi trách nhiệm | **Chịu trách nhiệm:** điều kiện mở khóa phòng thử thách; tiến độ vượt phòng; chuẩn bị đội hình; tạo và điều hành trận đấu với hệ thống hoặc người khác; ghép trận và phòng mời; vòng đấu, câu trả lời, sát thương, thắng/thua/bỏ trận; lịch sử trận; điểm thi đấu và điều kiện thưởng. **Không chịu trách nhiệm:** sở hữu học liệu từ vựng, quản lý quyền sở hữu thú cưng, trực tiếp duy trì số dư thưởng hoặc quản lý bảng xếp hạng tổng hợp. |
| Đầu vào (Input) | Danh tính và trạng thái người chơi; từ vựng làm câu hỏi; đội hình và hiệu ứng hợp lệ từ module tài sản; yêu cầu sẵn sàng, câu trả lời và thời gian phản hồi của người chơi; cấu hình phòng thử thách và cân bằng trận từ quản trị; dữ liệu xếp hạng phục vụ ghép đối thủ. |
| Đầu ra (Output) | Trạng thái trận theo thời gian thực; kết quả từng vòng; kết quả thắng/thua, bỏ trận và lịch sử; cập nhật tiến độ phòng thử thách; điểm thi đấu cho module xếp hạng; yêu cầu cấp thưởng cho module kinh tế; thông tin trận cho thông báo và quản trị. |
| Phụ thuộc (Dependencies) | Danh tính và hồ sơ; nội dung từ vựng; thú cưng, vật phẩm và kinh tế phần thưởng; nhóm cộng đồng và xếp hạng; thông báo; quản trị, cấu hình và quan sát; tích hợp nền tảng cho truyền dữ liệu thời gian thực. |
| Người dùng/vai trò liên quan | Người học tham gia thi đấu; quản trị viên cấu hình, quan sát và xử lý trận bất thường. |
| Độ ưu tiên | Trung bình |
| Độ phức tạp ước tính | Cao |
| Rủi ro/Điểm cần lưu ý | Gian lận đáp án hoặc thời gian; mất kết nối; trạng thái hai bên không đồng nhất; trận bị treo; ghép chênh lệch trình độ; câu hỏi nằm ngoài vốn từ đã học; hiệu ứng thú cưng làm mất công bằng; trao thưởng sai; tranh chấp khi hệ thống xử lý chậm. |

## Năng lực nghiệp vụ chính

- Mở khóa và theo dõi tiến trình các phòng thử thách theo thứ tự.
- Tạo trận với đối thủ hệ thống bằng đội hình đã chọn.
- Tạo phòng, tham gia phòng hoặc ghép người chơi có mức phù hợp.
- Đồng bộ trạng thái sẵn sàng, câu hỏi, câu trả lời và kết quả vòng theo thời gian thực.
- Xử lý thắng, thua, đầu hàng, mất kết nối và trận bị bỏ dở.
- Lưu lịch sử đủ chi tiết để người dùng xem lại và quản trị kiểm tra.

## Điểm cần làm rõ

- Ghép trận ưu tiên điểm thi đấu, trình độ từ vựng hay thời gian chờ như thế nào?
- Người chơi có nhận cùng câu hỏi và cùng giới hạn thời gian không?
- Quy tắc mất kết nối, quay lại trận và xử thua cần cụ thể đến mức nào?
- Thành tích đấu với hệ thống và đấu người chơi có dùng chung điểm và phần thưởng không?

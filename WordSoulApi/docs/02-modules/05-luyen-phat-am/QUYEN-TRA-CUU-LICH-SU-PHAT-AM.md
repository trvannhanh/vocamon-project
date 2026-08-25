# Quyền tra cứu lịch sử phát âm

Contract `M05-PRONUNCIATION-HISTORY-ACCESS-1.0` áp dụng cho `M05-T033`.

## Nguyên tắc

- Lịch sử tự phục vụ luôn lấy chủ tài khoản từ phiên đăng nhập. Người học không thể truyền `UserId` để đọc lịch sử của người khác.
- Vai trò không đồng nghĩa với quyền. `Admin`, `SuperAdmin` hoặc `User` không tự cấp quyền tra cứu hỗ trợ.
- Tra cứu hỗ trợ chỉ mở khi đồng thời có permission claim chính xác, grant do chính người học tạo còn hiệu lực, đúng người học, đúng từ vựng và đúng mã case.
- API hỗ trợ chỉ trả hồ sơ chuẩn hóa `NORMALIZED_HISTORY_V1`. Không trả âm thanh, payload thô từ provider, fingerprint, reference snapshot, quality JSON hoặc phoneme JSON.
- Mọi lượt tra cứu hỗ trợ thành công phải ghi audit chuyên biệt và commit audit trước khi trả dữ liệu. `ActivityLog` không được dùng thay thế security audit.

## Ma trận quyền

| Chủ thể | Điều kiện | Dữ liệu được đọc | Kết quả mặc định |
|---|---|---|---|
| Người học | Phiên đăng nhập hợp lệ | Lịch sử chuẩn hóa của chính mình | Cho phép |
| Người học khác | Bất kỳ role nào | Không có | Từ chối |
| Nhân sự hỗ trợ | Claim `permission=pronunciation.history.read.support`; grant và case chính xác còn hiệu lực | Lịch sử chuẩn hóa đúng một người học và một từ vựng | Cho phép và ghi audit |
| Admin/SuperAdmin chỉ có role | Không có permission claim chuyên biệt | Không có | Từ chối |
| Tác vụ hệ thống/ops | Không có luồng tương tác được phê duyệt | Không có | Từ chối |

Token hiện tại chưa phát hành permission claim này. Vì vậy endpoint hỗ trợ vẫn đóng với mọi tài khoản hiện hữu cho tới khi quy trình cấp quyền riêng được phê duyệt và triển khai.

## Grant do người học kiểm soát

- Endpoint tạo và thu hồi grant chỉ chấp nhận role `User`; `SubjectUserId` luôn lấy từ claim của phiên đăng nhập.
- Grant chỉ áp dụng cho một `VocabularyId`, một mã case mờ và một mục đích xác định.
- Mục đích hợp lệ: `Troubleshooting`, `QualityInvestigation`, `PrivacyRequest`.
- Mã case được chuẩn hóa chữ hoa, dài 6–50 ký tự và chỉ gồm `A-Z`, `0-9`, dấu gạch ngang. Không đặt tên, email, nội dung hội thoại hoặc lý do dạng văn bản tự do vào mã case.
- Thời hạn grant từ 5 phút đến tối đa 24 giờ. Grant hết hạn hoặc đã thu hồi không thể dùng lại.
- Việc kiểm tra grant, đọc lịch sử và ghi audit chạy trong cùng transaction `Serializable` để thu hồi đồng thời không vượt qua ranh giới quyền.

## Audit truy cập

Audit là append-only theo luồng nghiệp vụ và chứa tối thiểu: event ID, thời điểm UTC, actor, subject, vocabulary, grant, action, permission, case, purpose, data profile, bộ lọc phân trang, số bản ghi trả về và outcome.

Mỗi bản ghi nối với hash của bản ghi trước và có `EventHash` SHA-256 duy nhất. Cạnh nối cũng duy nhất, vì vậy ghi đồng thời hoặc sửa chuỗi sẽ fail closed thay vì âm thầm tạo nhánh. Audit không chứa IP, thông tin thiết bị, âm thanh, provider payload hoặc nội dung phản hồi thô.

## API

- `POST /api/pronunciation-attempts/support-access-grants`: người học tạo grant.
- `DELETE /api/pronunciation-attempts/support-access-grants/{grantId}`: người học thu hồi grant của mình.
- `GET /api/support/pronunciation-history/users/{subjectUserId}/vocabularies/{vocabularyId}`: tra cứu hỗ trợ với `grantId`, `caseReference`, `kind`, `page`, `pageSize`.

Grant sai scope, hết hạn hoặc đã thu hồi trả lỗi quyền trước khi đọc lịch sử và không tạo audit thành công giả. Permission thiếu bị middleware chặn trước controller.

## Ngoài phạm vi

Contract này không cấp giao diện quản trị, không phát hành permission cho tài khoản nào, không cho phép nghe lại âm thanh và không thay đổi XP, SRS, quest hoặc achievement. Quy trình cấp/thu hồi permission ở môi trường vận hành phải được quyết định riêng trước khi bật endpoint cho nhân sự hỗ trợ.

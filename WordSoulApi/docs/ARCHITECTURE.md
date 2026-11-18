# WordSoul Architecture

Tài liệu đặc tả kiến trúc kỹ thuật toàn diện của hệ sinh thái **WordSoul (Vocamon)**.

---

## 1. Kiến trúc Tổng thể (Clean Architecture)

Backend `WordSoulApi` tuân thủ nguyên lý **Clean Architecture (Onion Architecture)**, bảo đảm tính độc lập giữa nghiệp vụ cốt lõi, hợp đồng ứng dụng và hạ tầng bên ngoài.

```mermaid
flowchart TD
    subgraph Presentation["Presentation Layer (WordSoul.Api)"]
        Controllers["REST API Controllers"]
        Hubs["SignalR Hubs (BattleHub, NotificationHub)"]
        Middlewares["Global Exception / Problem Details / Rate Limiting"]
    end

    subgraph Application["Application Layer (WordSoul.Application)"]
        Services["Application Services & Use Cases"]
        Interfaces["Repository & External Provider Interfaces"]
        DTOs["Request / Response DTOs"]
        Policies["Domain / Application Policies"]
    end

    subgraph Domain["Domain Layer (WordSoul.Domain)"]
        Entities["Domain Entities (31 Tables)"]
        Enums["Business Enums (BattleStatus, PetType...)"]
        DomainServices["Pure Algorithms (SM-2 SRS, Snapshot Digest)"]
    end

    subgraph Infrastructure["Infrastructure Layer (WordSoul.Infrastructure)"]
        Persistence["EF Core 10 DbContext & Repositories"]
        Redis["Redis Cache & Distributed Limiter"]
        External["Azure Speech, Cloudinary, Firebase, SendGrid"]
        Workers["Hosted Background Services"]
    end

    Presentation --> Application
    Infrastructure --> Application
    Application --> Domain
    Infrastructure --> Domain
```

### Các lớp dự án (Projects):
1. **`WordSoul.Domain`**:
   - Chứa thực thể nghiệp vụ (`Vocabulary`, `LearningSession`, `BattleSession`, `Pet`, `User`...).
   - Tuyệt đối không phụ thuộc vào bất kỳ thư viện persistence (EF Core) hay UI/Web framework nào.
   - Chứa các thuật toán thuần túy: Thuật toán SuperMemo-2 (`SRSAlgorithm.cs`), xác thực Formation Snapshot SHA-256 (`BattleFormationSnapshot.cs`), State Machine vòng đời trận đấu (`MatchLifecycleStateMachine.cs`).

2. **`WordSoul.Application`**:
   - Định nghĩa use cases của hệ thống (`VocabularyService`, `LearningSessionService`, `ArenaBattleService`...).
   - Định nghĩa các interface trừu tượng: Repositories (`IVocabularyRepository`), DTOs, Policies, External Service Contracts (`ISpeechService`, `IAiContentService`).
   - Xử lý xác thực nghiệp vụ, ánh xạ dữ liệu, chuẩn hóa Problem Details Exceptions.

3. **`WordSoul.Infrastructure`**:
   - Triển khai cụ thể các interface của Application.
   - `WordSoulDbContext`: Cấu hình EF Core 10 Fluent API, Check Constraints, Database Triggers, Model Snapshots, Migrations.
   - Tích hợp bên ngoài: `AzureSpeechService` (TTS), `CloudinaryMediaService` (hình ảnh), `FirebaseNotificationService` (FCM Push), `SendGridEmailService`.
   - Redis: `RedisRateLimiter`, distributed caching, pub/sub.
   - Background Workers: `MatchExpirationWorker` (dọn dẹp phiên đấu hết hạn), `LogCleanupBackgroundWorker`, `MatchmakingWorker`.

4. **`WordSoul.Api`**:
   - Composition Root cấu hình DI, cấu hình Middleware pipeline, Authentication (JWT / Google OAuth), CORS, Scalar OpenAPI v1.
   - Controllers cung cấp RESTful endpoints.
   - SignalR Hubs quản lý kết nối thời gian thực WebSocket.

---

## 2. Mô hình Lưu trữ & Dữ liệu (Storage Model)

### 2.1 Cơ sở dữ liệu Quan hệ (SQL Server & PostgreSQL Song song)
Hệ thống hỗ trợ kiến trúc Dual-Provider (ADR-009), cho phép chạy trên cả **SQL Server** (mặc định) và **PostgreSQL** (`Npgsql`) thông qua cấu hình `Database:Provider`. Cơ sở dữ liệu gồm **31 bảng quan hệ** quản lý trọn vẹn vòng đời học tập và gamification:

| Phân hệ | Thực thể chính | Mục đích |
|---|---|---|
| **Người dùng & Xác thực** | `User`, `RefreshToken`, `UserGroup`, `UserGroupMember`, `ActivityLog` | Danh tính, đăng nhập bên ngoài, hội nhóm học tập, nhật ký kiểm toán. |
| **Học liệu & Từ vựng** | `Vocabulary`, `VocabularySet`, `SetVocabulary`, `UserVocabularySet` | Mục từ (định nghĩa, audio, hình ảnh, cấp độ CEFR), bộ từ vựng hệ thống & tùy chỉnh. |
| **Phiên học & SRS** | `LearningSession`, `SessionVocabulary`, `AnswerRecord`, `UserVocabularyProgress`, `VocabularyReviewHistory` | Tiến trình phiên học, lịch sử câu trả lời, chỉ số SuperMemo-2 (Ease Factor, Interval, Repetitions). |
| **Thú cưng & Vật phẩm** | `Pet`, `UserOwnedPet`, `SetRewardPet`, `Item`, `UserItem` | Danh mục Pet, Pet người dùng sở hữu (Level, Exp, Star Level, Stats), túi đồ vật phẩm. |
| **Đấu trường & Chiến đấu** | `BattleSession`, `BattlePetState`, `BattleRound`, `GymLeader`, `GymLeaderPet`, `UserGymProgress` | Đấu PvE Gym Leaders và PvP người chơi, snapshot đội hình bất biến, chỉ số chiến đấu HP/Attack. |
| **Nhiệm vụ & Thành tựu** | `DailyQuest`, `UserDailyQuest`, `Achievement`, `UserAchievement` | Nhiệm vụ hàng ngày, chuỗi Streak, danh hiệu thành tựu nhiều cấp bậc. |
| **Hạ tầng & Cấu hình** | `Notification`, `SystemConfiguration`, `SystemLog` | Thông báo in-app/push, tham số cấu hình động, nhật ký hệ thống. |

### 2.2 Bộ nhớ đệm & Điều phối (Redis)
- **Distributed Cache**: Lưu trữ tạm thời kết quả tra cứu từ AI (`VocabularyAiCacheService`) nhằm tối ưu chi phí API.
- **Distributed Rate Limiting**: Hạn chế tần suất gọi API nhạy cảm chi phí (TTS, AI generation) bằng sliding window / leaky bucket.
- **Tính nhất quán**: Redis chỉ đóng vai trò cache và ephemeral coordination. Nguồn sự thật bền vững duy nhất luôn là SQL Server.

### 2.3 Tài sản Đa phương tiện (Media Storage)
- **Cloudinary / Azure Blob**: Lưu trữ ảnh Pet, avatar người dùng và file âm thanh phát âm (.mp3). Cơ sở dữ liệu SQL chỉ lưu trữ đường dẫn URL, metadata và hash kiểm tra toàn vẹn.

---

## 3. Giao tiếp Thời gian thực (Real-time Communications)

Hệ thống sử dụng **ASP.NET Core SignalR**:
- **`BattleHub`**:
  - Quản lý phòng chờ PvP (Tạo phòng, vào phòng bằng mã `RoomCode`).
  - Đồng bộ hóa trạng thái sẵn sàng của 2 người chơi (`P1Ready`, `P2Ready`).
  - Giao tiếp lượt đấu real-time, gửi câu hỏi đồng thời, tính điểm phản xạ theo milli-giây, thông báo kết quả ván đấu.
- **`NotificationHub`**:
  - Gửi thông báo thời gian thực đến từng người dùng (nhận quà, mời đấu, nhắc nhở nhiệm vụ).

---

## 4. Bảo mật & Xác thực (Security & Identity)

1. **Authentication**:
   - Access Token: JWT Bearer (ký bằng HMAC-SHA256, thời hạn ngắn).
   - Refresh Token: Lưu trữ bền vững trong cơ sở dữ liệu với cơ chế thu hồi (revocation) khi đăng xuất hoặc đổi mật khẩu.
   - Google OAuth 2.0: Tích hợp đăng nhập nhanh, liên kết tài khoản an toàn qua email đã xác minh.
2. **Authorization**:
   - Phân quyền theo Role (`User`, `Admin`, `SuperAdmin`).
   - Kiểm tra quyền sở hữu tài nguyên (Resource-based Authorization): Người dùng chỉ có quyền sửa/xóa bộ từ vựng, pet hoặc tiến độ do chính mình tạo ra.
3. **Anti-Cheat & Digest Verification**:
   - Đội hình thi đấu được băm SHA-256 (`FormationSnapshotDigest`) ngay khi bắt đầu trận và khóa bất biến bằng Database Trigger (`TR_BattleSessions_ImmutableFormationSnapshot`). Client không thể tráo đổi Pet hoặc gian lận chỉ số HP/Attack giữa trận.

---

## 5. Các Bất biến Kỹ thuật Cốt lõi (Core Invariants)

1. **Dependencies hướng vào trong**: `Domain` không phụ thuộc bất kỳ ai; `Application` chỉ phụ thuộc `Domain`; `Infrastructure` và `Api` phụ thuộc vào `Application`.
2. **Server-side Source of Truth**: Mọi phép tính kinh nghiệm, tăng cấp Pet, sát thương chiến đấu, độ giãn cách SRS đều được tính toán và xác thực tại Backend. Client chỉ hiển thị dữ liệu nhận được.
3. **Idempotency**: Mọi thao tác cộng điểm thưởng, trừ thể lực, hoàn thành nhiệm vụ phải an toàn trước việc gửi lặp request (Retry/Network lag).
4. **Không đưa bí mật vào Git**: Tuyệt đối không commit Connection String production, JWT Secret Key, Firebase Service Account hoặc Cloudinary API Secret vào kho mã nguồn.

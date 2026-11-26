# Project Tasks & Backlog

Nguồn theo dõi trạng thái công việc và backlog tính năng chính thức của dự án **WordSoul**.

---

## 📌 Cách quản lý công việc

Quy trình phát triển: **Chọn task ➔ Lập kế hoạch kỹ thuật ➔ Viết code sạch ➔ Kiểm tra tự động ➔ Commit & Cập nhật task**.
Trạng thái hợp lệ: `Chưa bắt đầu`, `Đang thực hiện`, `Bị chặn`, `Hoàn thành`.

---

## 🚀 Hạng mục Nền tảng & Ổn định hóa (Foundation & Cleanup)

| Mã Task | Phân hệ | Nhiệm vụ | Trạng thái | Ghi chú & Kết quả |
|---|---|---|---|---|
| **FND-001** | Backend | Nâng cấp toàn bộ Solution lên .NET 10 LTS (`net10.0`) | **Hoàn thành** | Đã nâng cấp .NET 10.0.300, EF Core 10.0.14, ASP.NET Core 10.0.14. Toàn bộ 1,119 tests pass (commit `1f844c3`). |
| **FND-002** | Database | Xử lý lỗi Check Constraint & Trigger trên bảng `BattleSessions` | **Hoàn thành** | Backfill dữ liệu legacy trong migration, cấu hình `table.HasTrigger(...)` trong DbContext, xử lý an toàn khi hết hạn từ `MatchInit` (commit `596ae60`). |
| **FND-003** | Quy trình | Làm sạch tài liệu, quy trình làm việc và kế hoạch dự án | **Hoàn thành** | Lưu trữ 500+ file thủ tục vào `docs/archive/`, xây dựng bộ Core Docs (`ARCHITECTURE`, `DEVELOPMENT_GUIDE`, `ROADMAP`, `TASKS`, `DECISIONS`), chuẩn hóa Developer Workflow. |
| **FND-004** | Web (`wordsoul-app`) | Triển khai kiến trúc giao diện **Grimoire Book OS** (ADR-008) | **Hoàn thành** | Chuyển toàn bộ Layer 0 (Thực địa ➔ Bìa sách Login), Layer 1 (`BookShellLayout` Chương I–V + Phụ lục), Layer 2 (Phiên học/Phát âm/Đấu trường) sang dual-theme Daylight Parchment / Midnight Grimoire, loại bỏ Header/Footer cũ; `vitest` (39/39), `eslint` (0 lỗi), `tsc -b && vite build` đạt chuẩn. |
| **FND-005** | Web (`wordsoul-app`) | Chuẩn hóa đa ngôn ngữ VI/EN đồng bộ và tinh gọn điều hướng sách | **Hoàn thành** | Bổ sung namespace `learning`, chuẩn hóa 10/10 file locale `vi`/`en` (khớp 100% khóa), i18n hóa toàn bộ các phân hệ học tập, phát âm, PvP, Gym, cộng đồng, từ vựng, thú cưng và quản trị cùng phần tinh gọn bookmark/bố cục `book-shell`; `eslint` (0 lỗi), `tsc -b && vite build`, `vitest` (39/39) đạt chuẩn. |
| **FND-006** | Database | Hỗ trợ song song hai Database Provider SQL Server & PostgreSQL (Giai đoạn 1) | **Hoàn thành** | Tích hợp Npgsql 10, cấu hình động provider, trừu tượng hóa khóa phân tán (`IDbTransactionLockProvider`), chuẩn hóa Concurrency Token xmin, provider dialect helper cho filtered index & check constraints, chuẩn hóa UTC DateTime (ADR-009). 100% test pass. |
| **FND-007** | Database | Sinh baseline migration PostgreSQL, tích hợp trigger ADR-004 & xử lý case-insensitive (Giai đoạn 2) | **Hoàn thành** | Tách riêng assembly `WordSoul.Infrastructure.PostgreSql`, sinh baseline migration PostgreSQL 17, loại bỏ physical `xmin` column giữ shadow token, tích hợp PL/pgSQL trigger `TR_BattleSessions_ImmutableFormationSnapshot`, cấu hình extension `citext` cho 6 cột text nhạy cảm, xuất script idempotent `docs/postgres/initial_postgresql_idempotent.sql`, kiểm thử runtime đạt 100% (ADR-010). |
| **FND-008** | Database | Di chuyển dữ liệu SQL Server sang PostgreSQL và đối soát toàn diện (Giai đoạn 3) | **Hoàn thành** | Xây dựng công cụ C# ETL `tools/WordSoul.DataMigration` (.NET 10, binary COPY importer, Kahn topological sort 85 FKs, session replica role), chuẩn hóa múi giờ và kiểu dữ liệu, reset 43 sequences, đối soát 5 tầng đạt 100% (76/76 bảng khớp số dòng, 0 orphan FK, 37/37 checksum SHA-256 khớp, 7/7 bảng mẫu khớp), 4/4 smoke test pass, cutover runbook `docs/postgres/CUTOVER_RUNBOOK.md` (ADR-011). |
| **FND-009** | Database / Cloud | Hardening PostgreSQL, Ẩn danh hóa PII, Dual-Connection Pooler & Triển khai Gói Miễn phí (Giai đoạn 4 - Rút gọn) | **Hoàn thành** | Tích hợp chạy song song 161 integration tests trên cả SQLite và PostgreSQL (100% pass), xác minh 0 Flaky tests, kiểm chứng Concurrency Token `xmin` (8 bảng), Advisory lock (`pg_advisory_xact_lock`), `citext`, UTC `DateTime`, smoke test E2E 7 kịch bản; bổ sung `--anonymize` và `--seed-only` cho ETL; tách connection string runtime (PgBouncer pooler) và direct (migrations); khảo sát gói miễn phí (Neon + Render); soạn hướng dẫn triển khai `docs/DEPLOY_FREE.md` và ADR-012. |
| **FND-010** | Web (`wordsoul-app`) | Tích hợp bộ 3 kỹ năng (`pixel-art-css`, `pixel-art-studio`, `avoid-ai-design`), khử AI tells, loại bỏ emoji và chuẩn hóa pixel borders | **Hoàn thành** | Bổ sung `PixelGymBadgeIcon`, `PixelElementIcon`, `PixelAntennaIcon`, `PixelPawIcon`; loại bỏ 100% emoji hệ thống ở `GymMap`, `GymDetail`, `PronunciationPetSelect`; khử góc tròn `rounded` ở `BattleArena` & `PvpBattleArena`; thiết lập `--px: 2px` và `image-rendering: pixelated` toàn cục; giảm vi phạm `avoid-ai-design`; `vitest` (39/39 pass), `tsc -b && vite build` (pass 0 lỗi, commit `d9a4211`). |
| **FND-011** | Web (`wordsoul-app`) | Nâng cấp Grimoire Book Shell & Background bàn học giả kim (Mặt bàn gỗ sồi, góc sách đồng 16-bit, viền da dập nổi, trang vellum) | **Hoàn thành** | Khử lưới toạ độ AI hero pattern (`.desk-bg`) sang vân gỗ sồi ghép bản 56px với quầng sáng đèn dầu; thay clasp phẳng bằng `PixelBookClasp` chạm rỗng 16-bit; bổ sung 4 gờ gáy sách da (`spine-raised-band`), dải lụa đỏ rủ 160px; thước kẻ đồng `desk-ruler`; họa tiết góc trang vellum `PixelPageCorner`; 100% tests pass (39/39), build sạch (commit `cf364ca`). |
| **FND-012** | Web (`wordsoul-app`) | Kiến trúc Mobile Pocket Grimoire, Cử chỉ vuốt lật trang & Khóa cuộn tổng Native App (Zero outer scroll) | **Hoàn thành** | Khóa viewport `100dvh`, `fixed inset-0`, `overscroll-none`, hỗ trợ Safe-area insets; bộ chọn trang Folio Ribbon; cử chỉ vuốt ngang Touch Swipe lật Folio A ⇄ B; góc gập trang `curl-corner` tương tác; 5 thẻ kẹp chương sách `mobile-chapter-tab` nổi cạnh đáy; bóng gáy sách động; 100% tests pass (39/39), build sạch (commit `9ea0b0c`). |

---

## 🎯 Milestone 1: Học tập Cốt lõi & Ôn tập SRS (Core Learning & SM-2)

| Mã Task | Phân hệ | Nhiệm vụ | Trạng thái | Chi tiết kỹ thuật |
|---|---|---|---|---|
| **LRN-101** | Fullstack | Kiểm nghiệm luồng học từ vựng trọn vẹn trên Web (`wordsoul-app`) | **Chưa bắt đầu** | Kiểm tra tương tác Flashcard ➔ Trắc nghiệm nhận diện ➔ Nghe ➔ Điền từ. |
| **LRN-102** | Backend | Xác thực thuật toán SuperMemo-2 (`SRSAlgorithm.cs`) và lịch ôn tập | **Chưa bắt đầu** | Đảm bảo tính toán Ease Factor, Interval chính xác khi người dùng submit điểm phản xạ $q \in [0, 5]$. |
| **LRN-103** | Web | Giao diện "Ôn tập hàng ngày" (Daily SRS Review Queue) | **Chưa bắt đầu** | Hiển thị danh sách từ vựng đến hạn ôn tập (`DueForReview`), thống kê số từ đã thuộc. |
| **LRN-104** | API / Media | Tích hợp Azure Speech TTS cho phát âm từ vựng & câu ví dụ | **Chưa bắt đầu** | Đảm bảo phát âm chuẩn US-UK, lưu cache audio file (.mp3) tránh gọi lặp lại. |
| **LRN-105** | Fullstack | Hệ thống Phản hồi theo loại lỗi & Sửa sai tại chỗ (Error-Aware Remediation) | **Hoàn thành** | Nhận diện lỗi gần đúng (Levenshtein NearMiss), nhầm từ trong phiên (WrongWord) và quên từ (Forgotten). Cho phép gõ lại ngay tại chỗ khi NearMiss mà không lùi stage, không phạt tỷ lệ bắt Pet. Bộ test 26/26 pass. |
| **LRN-106** | Fullstack | Hệ thống Luồng Câu hỏi Thích ứng (Adaptive Question Flow Policy v3) | **Hoàn thành** | Triển khai `AdaptiveLearningFlowPolicy` với 5 stages, cơ chế Pre-test đầu vào (đúng nhanh $\le 5s$ hoàn thành từ ngay, đúng chậm qua ProductiveRecall, sai vào Flashcard), Skip logic (điền từ đúng nhanh $\le 8s$ nhảy cóc bỏ qua MCQ đi thẳng tới Listening). Hỗ trợ badge "Thử thách đầu vào" trên giao diện Web. 29/29 tests pass. |
| **LRN-107** | Fullstack | Đa dạng hóa Biến thể Câu hỏi (QuestionVariant & Inverted MCQ) | **Hoàn thành** | Mở rộng `QuestionVariant` (WordFromMeaning, MeaningFromWord, FillInContext, FillWithFirstLetter, ListenAndType, StandardFlashcard). Triển khai biến thể đảo chiều Recognition MCQ (xem từ tiếng Anh chọn nghĩa tiếng Việt), điền từ có chữ cái đầu gợi ý (FillWithFirstLetter). Lưu variant vào AnswerRecord đảm bảo Idempotency. Bộ test 11/11 pass. |
| **LRN-108** | Fullstack | Xáo trộn nhịp phiên học & Giãn cách câu sai (Interleaving & Expanding Retry) | **Hoàn thành** | Triển khai thuật toán `QuestionInterleaver`: tự động nhận diện các từ vừa trả lời sai trong session để hoãn lùi lại sau 2 câu hỏi của từ khác (Expanding Retry Spacing = 2), tránh thiên kiến nhớ ngắn hạn; đan xen luân phiên các dạng câu hỏi nhận thức (`ApplyStageInterleaving`). Bộ test 7/7 pass, toàn bộ 102/102 question flow tests pass. |
| **LRN-109** | Fullstack | Thử thách Pet Thưởng & Gamification UX (Pet Bonus Round) | **Hoàn thành** | Triển khai cơ chế câu hỏi Pet Bonus Round (`QuestionPhase.BonusChallenge = 8`): trả lời đúng tăng 5% Tỷ lệ bắt Pet (`CatchRate += 0.05`); trả lời sai không bị phạt tỷ lệ bắt, không lùi stage, không ảnh hưởng metrics nhớ của từ vựng (bảo toàn Academic Truth). Tích hợp giao diện huy hiệu Pet viền vàng và thông báo thưởng. Bộ test 3/3 pass, toàn bộ 105/105 flow tests pass. |
| **LRN-110** | Fullstack | Xem trước từ vựng phiên học & Bỏ qua / Đổi từ 1-1 | **Hoàn thành** | Bổ sung API `GET /api/learning-sessions/preview/{vocaSetId}`, `POST /api/learning-sessions/preview/{vocaSetId}/swap` và `POST /api/learning-sessions/{vocaSetId}/custom` (giữ nguyên endpoint cũ cho client không body); truy vấn đơn bằng `take + 1`, giữ nguyên per-set overrides và Snapshot Immutability; đóng gói state vào `LearningSessionPreviewModal` kèm helper phát âm dùng chung trên Web (`wordsoul-app`). `WordSoul.Tests` 1088/1088 pass, `vitest` 43/43 pass, `eslint` & `vite build` sạch. |
| **LRN-111** | Fullstack | Tùy chọn "Không thể nghe lúc này" theo cooldown trên User | **Hoàn thành** | Bổ sung `User.ListeningMutedUntilUtc`, cấu hình `ListeningMuteCooldownMinutes` (mặc định 30 phút), `QuestionVariant.RecallFromMeaning = 21` và endpoint `PATCH /api/learning-sessions/{sessionId}/listening-mode`; ánh xạ động `Listening` ➔ `FillInBlank` (`RecallFromMeaning`) giữ nguyên `Phase`, `CatchRate`, `CurrentStageIndex` và grace window 5 phút khi hết cooldown; cập nhật FE `AnswerScreen`, `GameScreen`, `useQuizSession` (in-place batch merge, hỗ trợ cả Learning & Review + cảnh báo lỗi audio) cùng migrations SQL Server & PostgreSQL. |
| **LRN-112** | Fullstack | Đồng bộ Progress phiên học theo Server-Authoritative Stage Progress | **Hoàn thành** | Bổ sung `GET /api/learning-sessions/{sessionId}` và tính tiến độ chuẩn theo `SessionVocabulary` (`CompletedVocabularies`, `TotalVocabularies`, `CompletedStageSteps`, `TotalStageSteps`, `ProgressPercent`) trên `LearningSessionDto` & `SubmitAnswerResponseDto`; sửa lỗi không persist `CatchRate` trong `SubmitAnswerAsync`/`LearningSessionRepository`; bỏ hardcode `MAX_QUESTIONS = 20` và phép tính `+1/-1` giả lập trên FE (`useQuizSession`, `PetProgressBar`, `LearningSession`) để hỗ trợ F5/resume và nhảy cóc Adaptive/Review chuẩn xác. |
| **LRN-113** | Fullstack | Câu hỏi phát âm (`Speaking`) trong phiên học & Tùy chọn "Không thể phát âm lúc này" | **Hoàn thành** | Bổ sung `QuestionType.Speaking = 4`, `QuestionVariant.SpeakWord = 40`, `QuestionVariant.TypeInsteadOfSpeaking = 22`, `QuestionFlowVersions.AdaptiveWithSpeaking = 4` (`AdaptiveSpeakingLearningFlowPolicy`, 6 stages), endpoint `POST /api/learning-sessions/{sessionId}/speaking-answers` (tái sử dụng `IPronunciationAssessmentProvider`, cho phép thử nói lại ngay 1 lần khi `NeedsPractice`, replay idempotency theo `SubmissionId`) và `PATCH /api/learning-sessions/{sessionId}/speaking-mode` với `User.SpeakingMutedUntilUtc` (migrations SQL Server & PostgreSQL); cập nhật FE ghi âm 1 nhịp trong `AnswerScreen`, `GameScreen`, `useQuizSession`, `learningCooldown`; `WordSoul.Tests` 1112/1112 pass, `vitest` 59/59 pass, `eslint` & `vite build` sạch. |
| **LRN-114** | Fullstack | Nâng cấp luồng câu hỏi lên `FlowVersion = 5` (`AdaptiveV5`), Dynamic Expanding Retry & Contrastive `BonusChallenge` | **Hoàn thành** | Bổ sung `QuestionFlowVersions.AdaptiveV5 = 5` (`AdaptiveLearningV5FlowPolicy`, mặc định mới cho `SessionType.Learning`): siết Stage 0 `PreTest` (`<= 5.0s` không hint ➔ Stage 4 `Listening`, chậm/hint ➔ Stage 3 `FillInContext`), đảo *Scaffolding* Stage 2 (`MeaningFromWord`) trước Stage 3 (`FillInContext`), ẩn `Meaning = null` trong `QuizQuestionDto` khi `MeaningFromWord`, nâng cấp `QuestionInterleaver` sang `Dynamic Expanding Retry` (`1/2/4` theo streak `AnswerRecord`), tự động sinh `BonusChallenge` tương phản cho `WrongWord` kèm chống farm ở `SubmitAnswerAsync`, và cập nhật `useQuizSession` / `answerFeedbackState` trên FE. `WordSoul.Tests` 1139/1139 pass, `WordSoul.IntegrationTests` (non-PostgreSQL) 149/149 pass, FE `vitest`, `eslint`, `tsc -b`, `vite build` sạch. Xem [LEARNING_QUESTION_FLOW.md](./LEARNING_QUESTION_FLOW.md). |
| **LRN-115** | Fullstack | Dynamic `Review` Modality (`FlowVersion >= 6`) theo SRS `Interval`/`Repetition` | **Chưa bắt đầu** | Đa dạng hóa Stage 0 (`InitialRecall`) luồng ôn theo `FillInContext`/`ListenAndType`/`SpeakWord`, kèm pin `InitialVariant` trên `SessionVocabulary`, mở rộng `InitialRecallRecorder` và hiệu chỉnh ngưỡng `InitialRecallGradingPolicy` cho `Speaking`. |
| **LRN-116** | Backend | Tối ưu SM-2 Giai đoạn 1 (Chặn `"New"`, *Soft Lapse*, `NearMiss` Review, `EstimatedRetrievability` & Policy Wiring) | **Hoàn thành** | Lọc bỏ từ `MemoryState == "New"` / `FirstLearnedAt == null` khỏi toàn bộ hàng đợi `Review` và thông báo; bổ sung *Soft Lapse* (`1..7` ngày) trong `SRSAlgorithm`; phân hóa `NearMiss` Stage 0 `Review` (`Grade = 2`, `NearMissInitialRecall`); tính `EstimatedRetrievability` theo đường cong $R(t)$ ưu tiên hàng đợi & hiển thị `AverageEstimatedRetrievability`; tích hợp `ReviewQueueHandoffPolicy`, `SrsPolicyRecoveryPolicy` và `ReviewScheduleSignalPolicy`. `WordSoul.Tests` 1154/1154 pass, `WordSoul.IntegrationTests` (non-PostgreSQL) 150/150 pass (`-c Release`). Xem [SRS_MEMORY_LIFECYCLE.md](./SRS_MEMORY_LIFECYCLE.md). |
| **LRN-117** | Fullstack | Triển khai Gamification Giai đoạn 1 (`UTC+7` Streak, `SessionHintShield`, Cân bằng XP & Vòng lặp Thưởng cuối phiên) | **Hoàn thành** | Sửa `UserRepository.GetLearningSessionDatesAsync` lọc `IsCompleted` và trả timestamp UTC cho `UserService.ComputeStreakStatus` (`UTC+7`, đếm lùi từ `yesterday` + `IsStreakAtRiskToday`, hiển thị nhắc nhở trên `ProfilePage.tsx`, giữ `DailyQuestService` UTC theo hợp đồng M03/M07); thêm `LearningSession.PetHintShieldConsumed` + `POST /api/learning-sessions/{sessionId}/hints/consume` và mở khóa nút Gợi ý trên `AnswerScreen`/`BuffBadge` khi `hintBalance == 0`; nới `PetEffectValidUntilUtc` `+24h` và thực thi hết hạn tại `ResolvePinnedLearningEffectsAsync`, `CompleteSessionCoreAsync`, `PersistAnswerOutcomeAsync`; nâng `XpRewardNewSession` `20 -> 70` kèm công thức Pet EXP động (`CalculateSessionPetExperience` `[25, 150]`); nối UI `PetDuplicateClaim` trong `PetScreen.tsx` + `IUserAchievementService` (`MasterWords`, `CatchedPets`, `CompletedSet`, hỗ trợ `_uow.HasActiveTransaction`) + migration SQL Server & PostgreSQL (`AddGamificationStage1Fields`). `WordSoul.Tests` 1159/1159 pass, `WordSoul.IntegrationTests` (non-PostgreSQL) 153/153 pass (`-c Release`), FE `vitest` 63/63, `eslint`, `tsc -b && vite build` sạch. Xem [LEARNING_GAMIFICATION.md](./LEARNING_GAMIFICATION.md). |

---

## 🐾 Milestone 2: Thú cưng & Kinh tế (Pets & Progression)

| Mã Task | Phân hệ | Nhiệm vụ | Trạng thái | Chi tiết kỹ thuật |
|---|---|---|---|---|
| **PET-201** | Backend | Cơ chế nhận Pet khởi đầu (Starter Pet) khi đăng ký tài khoản | **Chưa bắt đầu** | Người dùng mới được chọn 1 trong 3 Pet hệ Lửa / Nước / Cỏ; khởi tạo bản ghi `UserOwnedPet`. |
| **PET-202** | Fullstack | Nhận thưởng Pet khi hoàn thành bộ từ vựng (`SetRewardPet`) | **Chưa bắt đầu** | Khi hoàn thành 100% từ vựng trong bộ từ, người dùng nhận được Pet đặc trưng của bộ đó. |
| **PET-203** | Backend | Tích lũy điểm kinh nghiệm (EXP) và Tăng cấp độ Pet sau phiên học | **Chưa bắt đầu** | Tính toán EXP nhận được dựa trên số câu đúng; tự động tăng cấp độ (Level 1–100) và cộng chỉ số HP/Attack. |
| **PET-204** | Fullstack | Cơ chế Tiến hóa Thú cưng (Pet Evolution Stage 1 ➔ 2 ➔ 3) | **Chưa bắt đầu** | Kiểm tra điều kiện cấp độ; cập nhật hình ảnh đại diện (Sprite) mới và bùng nổ chỉ số chiến đấu. |
| **PET-205** | Web / Mobile | Giao diện Quản lý Đội hình Pet (Team Management) | **Chưa bắt đầu** | Chọn 3 Pet xuất trận chính; xem chi tiết chỉ số, hệ nguyên tố và kỹ năng hỗ trợ. |

---

## ⚔️ Milestone 3: Đấu trường PvE & Realtime PvP (Arena Combat)

| Mã Task | Phân hệ | Nhiệm vụ | Trạng thái | Chi tiết kỹ thuật |
|---|---|---|---|---|
| **BAT-301** | Fullstack | Hệ thống Đấu PvE với Thủ lĩnh Phòng Gym (Gym Leader Battles) | **Chưa bắt đầu** | Vượt qua 8 phòng Gym từ dễ đến khó; câu hỏi từ vựng xuất hiện tương ứng với phòng đấu. |
| **BAT-302** | Realtime | Hoàn thiện SignalR `BattleHub` cho PvP 1v1 | **Chưa bắt đầu** | Tạo phòng bằng mã `RoomCode`, ghép cặp ngẫu nhiên, đồng bộ hóa trạng thái sẵn sàng của 2 đấu thủ. |
| **BAT-303** | Realtime | Đồng bộ lượt đấu câu hỏi thời gian thực & tính điểm combo | **Chưa bắt đầu** | Phát câu hỏi đồng thời đến cả 2 client; tính toán sát thương dựa trên tốc độ bấm máy và độ chính xác. |
| **BAT-304** | Backend | Bảo vệ tính toàn vẹn đội hình (`BattleFormationSnapshot`) | **Chưa bắt đầu** | Đảm bảo digest SHA-256 khóa chặt đội hình tại ranh giới `IN_PROGRESS`, chống can thiệp client. |

---

## 🏆 Milestone 4: Gamification & Cộng đồng (Quests & Social)

| Mã Task | Phân hệ | Nhiệm vụ | Trạng thái | Chi tiết kỹ thuật |
|---|---|---|---|---|
| **QST-401** | Fullstack | Hệ thống Nhiệm vụ Hàng ngày (Daily Quests) | **Chưa bắt đầu** | Sinh 3 nhiệm vụ mỗi ngày; tự động cập nhật tiến độ và nhận thưởng thể lực/vàng. |
| **QST-402** | Fullstack | Hệ thống Thành tựu tích lũy (Lifetime Achievements) | **Chưa bắt đầu** | Mở khóa danh hiệu và phần thưởng khi chạm các mốc học tập lớn (100 từ, 30 ngày streak...). |
| **SOC-403** | Fullstack | Bảng xếp hạng Đấu trường & Điểm học tập tuần | **Chưa bắt đầu** | Xếp hạng người chơi theo điểm ELO PvP và tổng số từ vựng ôn tập trong tuần. |
| **SOC-404** | Fullstack | Nhóm học tập (User Groups) | **Chưa bắt đầu** | Tạo nhóm, mời bạn bè, cùng tích lũy điểm thi đua nhóm. |

---

## 🤖 Milestone 5: Tích hợp AI & Hoàn thiện Đa nền tảng

| Mã Task | Phân hệ | Nhiệm vụ | Trạng thái | Chi tiết kỹ thuật |
|---|---|---|---|---|
| **AI-501** | Backend | Tích hợp Gemini Flash API tự động sinh học liệu | **Chưa bắt đầu** | Tự động tạo câu ví dụ, giải thích ngữ cảnh của từ vựng; áp dụng Redis caching tránh gọi lặp lại. |
| **ADM-502** | Admin | Cổng quản trị nội dung từ vựng (`wordsoul-admin`) | **Chưa bắt đầu** | Quản lý danh mục từ, duyệt bộ từ vựng do người dùng chia sẻ, theo dõi báo cáo lỗi học liệu. |
| **MOB-503** | Mobile | Hoàn thiện ứng dụng di động (`wordsoul-mobile` Expo) | **Chưa bắt đầu** | Đồng bộ toàn bộ tính năng học tập, thông báo đẩy (FCM) nhắc nhở học hàng ngày lên iOS/Android. |

# Thuật toán Ghi nhớ & Vòng đời Trí nhớ Từ vựng (SM-2 SRS Lifecycle)

Tài liệu kỹ thuật đặc tả cơ chế ghi nhớ dài hạn (**Pillar 2** — `M04` kết hợp `M03` & `M08`) dựa trực tiếp trên mã nguồn hiện tại của `WordSoul.Domain`, `WordSoul.Application` và `WordSoul.Infrastructure`.

> Tài liệu này đi cùng [LEARNING_QUESTION_FLOW.md](./LEARNING_QUESTION_FLOW.md) (luồng câu hỏi v1–v5) và [LEARNING_GAMIFICATION.md](./LEARNING_GAMIFICATION.md) (gamification phiên học) để làm cơ sở phân tích, đánh giá và nâng cấp thuật toán (như SM-2 ➔ FSRS).

---

## 1. Thực thể Lưu trữ & Các Trạng thái Trí nhớ

Hệ thống quản lý trạng thái ghi nhớ cho từng cặp `(UserId, VocabularyId)` trên bảng `UserVocabularyProgress` ([UserVocabularyProgress.cs](../WordSoul.Domain/Entities/UserVocabularyProgress.cs)) và ghi nhận nhật ký biến động tại `VocabularyReviewHistory` ([VocabularyReviewHistory.cs](../WordSoul.Domain/Entities/VocabularyReviewHistory.cs)).

### 1.1. Các trường lõi trên `UserVocabularyProgress`

| Nhóm trường | Tên thuộc tính | Mặc định | Ý nghĩa |
|---|---|---|---|
| **SM-2 Parameters** | `EasinessFactor` | `2.5` | Hệ số dễ/khó ($EF \in [1.3, 4.0]$ theo cấu hình mặc định) |
| | `Interval` | `1` | Số ngày giãn cách tới lần ôn kế tiếp |
| | `Repetition` | `0` | Số lần nhớ đúng liên tiếp (`Grade >= 3`); sai (`Grade < 3`) reset về `0` |
| | `LastGrade` | `0` | Điểm phản xạ lần ôn gần nhất (`0..5`) |
| | `NextReviewTime` | `UtcNow + 1 day` | Mốc UTC mà kể từ đó từ vựng được xem là đến hạn (`IsDue => NextReviewTime <= UtcNow`) |
| **Vòng đời & Retention** | `MemoryState` | `"New"` | Trạng thái vòng đời: `New`, `Learning`, `Review`, `Mastered`, `Relearning` |
| | `RetentionScore` | `0` | Điểm duy trì `0..100` (tính từ tỷ lệ `InitialRecall` + thưởng `Repetition`) |
| | `FirstLearnedAt`, `MasteredAt` | `null` | Mốc hoàn thành học lần đầu & mốc chạm `Mastered` đầu tiên |
| **Telemetry tách bạch (v2+)** | `InitialRecallCount`, `InitialRecallCorrectCount` | `0` | Số lượt gợi nhớ đầu tiên trong phiên `Review` (không lẫn sửa sai) |
| | `LearningPracticeAttemptCount`, `LearningPracticeSuccessCount` | `0` | Tổng số câu `CountsAsRecall` trong phiên `Learning` |
| | `RemediationAttemptCount`, `RemediationSuccessCount` | `0` | Số lượt luyện sửa sai (Stage 2 `CorrectiveRecall` của `Review`) |
| **Telemetry Legacy (v1)** | `TotalAttempt`, `CorrectAttempt`, `CorrectCount`, `WrongCount` | `0` | Bộ đếm cũ chỉ cập nhật khi `FlowVersion == 1` |

*Thuộc tính suy diễn không lưu DB*: `ProficiencyLevel` dựa hoàn toàn vào `Repetition`: `<= 1 -> 0 (Beginner)`, `2..3 -> 1 (Learning)`, `4..5 -> 2 (Intermediate)`, `6..7 -> 3 (Advanced)`, `>= 8 -> 4 (Mastered)`.

---

## 2. Sơ đồ Vòng đời `MemoryState` & Luồng Cập nhật

```mermaid
flowchart TD
    Start(["Chua co ban ghi UserVocabularyProgress"]) -->|"Answer dau tien trong Learning (EnsureUserVocabularyProgressAsync)"| New["New (EF=2.5, Interval=1, Rep=0, NextReview=UtcNow+1d)"]
    New -->|"Hoan thanh tu trong Learning"| LearnInit["Learning (FirstLearnedAt=UtcNow, giu NextReview=UtcNow+1d)"]
    LearnInit -->|"Den han Review & InitialRecall Grade >= 3 (Rep=1,2)"| Learning["Learning (Rep=1 -> 1d; Rep=2 -> 6d)"]
    Learning -->|"Review Grade >= 3 (Rep >= 3 & Interval < 21d)"| Review["Review (Interval = ceil(Interval * EF))"]
    Review -->|"Review Grade >= 3 & Interval >= 21d"| Mastered["Mastered (MasteredAt duoc ghi 1 lan)"]
    Learning -->|"Review Grade < 3"| Relearn["Relearning (Rep=0, Interval=0)"]
    Review -->|"Review Grade < 3"| Relearn
    Mastered -->|"Review Grade < 3"| Relearn
    Relearn -->|"Review Grade >= 3"| Learning
```

### Quy tắc chuyển `MemoryState` trong `SRSAlgorithm.DetermineMemoryState`

1. `repetition == 0` ➔ `"Relearning"`
2. `repetition <= 2` ➔ `"Learning"`
3. `interval >= settings.MasteredIntervalDays` (mặc định `21`) ➔ `"Mastered"`
4. Còn lại (`repetition >= 3` và `interval < 21`) ➔ `"Review"`

*Ghi chú về phiên `Learning`*: Trong [`LearningSessionService.PersistAnswerOutcomeAsync`](../WordSoul.Application/Services/LearningSessionService.cs#L2395-L2407), khi từ hoàn thành toàn bộ stage của phiên `Learning`, hệ thống chỉ gán `progress.MemoryState = "Learning"` và `progress.FirstLearnedAt ??= UtcNow`, **không** gọi `SRSAlgorithm` và giữ nguyên `NextReviewTime = UtcNow + FirstIntervalDays` (`1` ngày).

---

## 3. Thu thập Bằng chứng Gợi nhớ (`InitialRecall` Isolation vs Legacy v1)

Hệ thống phân biệt hai nhánh ghi nhận kết quả trong phiên `Review` ([LearningSessionService.cs](../WordSoul.Application/Services/LearningSessionService.cs)):

### 3.1. Nhánh Versioned (`FlowVersion = 2` — Mặc định `Review` hiện tại)

Thông qua [`InitialRecallRecorder.cs`](../WordSoul.Application/Learning/InitialRecall/InitialRecallRecorder.cs) và [`ReviewOutcomeProcessor.cs`](../WordSoul.Application/Learning/ReviewOutcome/ReviewOutcomeProcessor.cs):

1. Chỉ capture **đúng 1 lần** khi thỏa tất cả điều kiện:
   - `session.Type == SessionType.Review`
   - `session.FlowVersion == QuestionFlowVersions.Current` (`2`)
   - `flowStep.Phase == QuestionPhase.InitialRecall` và `answerRecord.StageIndexBefore == 0`
   - `!sessionVocab.IsInitialRecallCaptured`
2. Chấm điểm `Grade` theo [`InitialRecallGradingPolicy.cs`](../WordSoul.Application/Learning/InitialRecall/InitialRecallGradingPolicy.cs) (`Version = 2`):

| Kết quả | Điều kiện tốc độ & gợi ý | `Grade` (`0..5`) | `ReviewGradeReason` |
|---|---|---|---|
| Sai (`!isCorrect`) | Mọi trường hợp | **`0`** | `FailedInitialRecall` |
| Đúng | `hintCount == 0 && responseTimeSeconds <= 5` | **`5`** | `FastUnaidedRecall` |
| Đúng | `hintCount == 0 && responseTimeSeconds <= 10` | **`4`** | `HesitantUnaidedRecall` |
| Đúng | Dùng gợi ý (`hintCount > 0`) hoặc `> 10s` | **`3`** | `DifficultOrAssistedRecall` |

3. `ReviewOutcomeProcessor.ProcessAsync` thực thi ngay tại Stage 0:
   - Tăng `progress.InitialRecallCount` (và `InitialRecallCorrectCount` nếu đúng).
   - Cập nhật Daily Quest `QuestType.Accuracy` (`1.0` nếu đúng, `0.0` nếu sai).
   - Gọi `ISRSService.UpdateAfterReviewAsync(userId, vocabId, grade)` để tính `NewEaseFactor`, `NewInterval`, `NextReviewDate`, `MemoryState`, `RetentionScore`.
   - Lưu bản ghi [`VocabularyReviewHistory`](../WordSoul.Domain/Entities/VocabularyReviewHistory.cs) gắn `InitialRecallAnswerRecordId`, `GradingPolicyVersion = 2`, `GradeReason`, `SrsPolicyVersion` cùng toàn bộ cặp `Before/After` của `EaseFactor`, `Interval`, `NextReview`.
4. Các bước sửa sai sau đó (Stage 1 `Feedback`, Stage 2 `CorrectiveRecall`) ghi vào `RemediationAttemptCount` / `RemediationSuccessCount` và **tuyệt đối không ghi đè** điểm SM-2 hay `VocabularyReviewHistory`.

### 3.2. Nhánh Legacy (`FlowVersion = 1`)

- Chỉ chạy khi `session.Type == SessionType.Review && sessionVocab.IsCompleted && session.FlowVersion == QuestionFlowVersions.Legacy`.
- Gom toàn bộ `AnswerRecord` của từ trong phiên để tính `CalculateSm2Grade` (`wrongAttempts = Math.Max(0, attemptCount - TotalStages)`):
  - `wrongAttempts == 0 && avgResponseTime <= 5 && totalHints == 0` ➔ `5`
  - `wrongAttempts == 0 && avgResponseTime <= 10` ➔ `4`
  - `wrongAttempts <= 1` ➔ `3`
  - `wrongAttempts == 2` ➔ `2`
  - `wrongAttempts >= 3` ➔ `1` (hoặc nếu `!isCorrect`: `totalHints > 0 ? 1 : 0`).
- Lưu `VocabularyReviewHistory` với `InitialRecallAnswerRecordId = null`.

---

## 4. Thuật toán SM-2 & Cấu hình Động ([`SRSAlgorithm.cs`](../WordSoul.Application/Services/SRS/SRSAlgorithm.cs))

### 4.1. Công thức Toán học Thực tế

Với input `(grade, currentEF, currentInterval, currentRepetition)` và bộ tham số [`SrsAlgorithmSettings`](../WordSoul.Application/Services/SRS/SrsAlgorithmSettings.cs):

1. **Cập nhật Ease Factor (`CalculateNewEaseFactor`)**:
   - `EF' = currentEF + (0.1 - (5 - grade) * (0.08 + (5 - grade) * 0.02))`
   - Clamp trong `[settings.MinEaseFactor, settings.MaxEaseFactor]`.
2. **Cập nhật Repetition**:
   - Nếu `grade >= 3`: `newRepetition = currentRepetition + 1`
   - Nếu `grade < 3`: `newRepetition = 0`
3. **Cập nhật Interval (`CalculateNewInterval`, đơn vị: ngày)**:
   - `newRepetition == 0`: `0` (ôn lại ngay trong ngày / phiên kế)
   - `newRepetition == 1`: `settings.FirstIntervalDays` (mặc định `1`)
   - `newRepetition == 2`: `settings.SecondIntervalDays` (mặc định `6`)
   - `newRepetition >= 3`: `(int)Math.Ceiling(currentInterval * newEF)`
4. **Ngày ôn kế tiếp**: `UtcNow.AddDays(newInterval)`.
5. **Điểm duy trì (`CalculateRetentionScore`)**:
   - Nếu `correctCount + wrongCount == 0` ➔ `0`.
   - Ngược lại: `accuracy = (decimal)correctCount / (correctCount + wrongCount) * 100`
   - `repetitionBonus = Min(repetition * RetentionBonusPerRepetition, RetentionBonusMaximum)`
   - `RetentionScore = Min(accuracy + repetitionBonus, 100)`
   - *Lưu ý*: `SRSService` truyền vào `correctCount = progress.InitialRecallCorrectCount` và `wrongCount = progress.InitialRecallCount - progress.InitialRecallCorrectCount`.

### 4.2. Tham số `SrsAlgorithmSettings` trong `SystemConfiguration`

| Key cấu hình | Giá trị `Default` | Ràng buộc Validate |
|---|---|---|
| `SrsPolicyVersion` | `1` | `> 0` |
| `SrsMinEf` | `1.3` | `> 0` và `<= MaxEaseFactor` |
| `SrsMaxEf` | `4.0` | `>= MinEaseFactor` |
| `SrsDefaultEf` | `2.5` | Trong `[MinEaseFactor, MaxEaseFactor]` |
| `SrsInitialInterval1` | `1` | `>= 0` |
| `SrsInitialInterval2` | `6` | `>= FirstIntervalDays` |
| `SrsMasteredIntervalDays` | `21` | `>= SecondIntervalDays` |
| `SrsRetentionBonusPerRepetition` | `2` | `>= 0` |
| `SrsRetentionBonusMax` | `20` | `>= RetentionBonusPerRepetition` (khi `> 0`) |

---

## 5. Hàng đợi Ôn tập, Thống kê & Tương tác Liên Module

### 5.1. Chọn Từ Đến Hạn (`SRSService.GetDueVocabulariesAsync`)

1. [`UserVocabularyProgressRepository.GetDueVocabulariesAsync`](../WordSoul.Infrastructure/Persistence/Repositories/UserVocabularyProgressRepository.cs#L35-L42) lọc `p.UserId == userId && p.NextReviewTime <= asOf`.
2. Sắp xếp ưu tiên:
   - Thứ tự 1: `NextReviewTime` tăng dần (từ quá hạn lâu nhất lên trước).
   - Thứ tự 2: `RetentionScore` tăng dần (từ hay quên lên trước).
3. `LearningSessionService.CreateReviewingSessionAsync` lấy tối đa `WordsPerSession` từ vựng (mặc định **`5`** trong `SystemConfiguration`) để tạo phiên `Review`.

### 5.2. Báo cáo Tiến độ (`GET /api/users/progress`)

[`UserVocabularyProgressService.GetUserProgressAsync`](../WordSoul.Application/Services/UserVocabularyProgressService.cs#L33-L201) tổng hợp:
- `ReviewWordCount` (`NextReviewTime <= now`) và `NextReviewTime` gần nhất sắp tới.
- `VocabularyStats` (nhóm theo `ProficiencyLevel` 0..4) và `MemoryStateStats` (nhóm theo `MemoryState`).
- `StruggleWords`: Top 10 từ có `InitialRecallCount - InitialRecallCorrectCount > 0` nhiều nhất.
- `RetentionRate` (`sum(InitialRecallCorrectCount) / sum(InitialRecallCount) * 100`), `AverageRecallSpeed` (trung bình `ResponseTimeSeconds` từ `VocabularyReviewHistory`) và `WeeklyActivities` (7 ngày gần nhất theo UTC).

### 5.3. Liên kết Mở khóa Đấu trường PvE (`RoomUnlockPolicy`)

Trong [`RoomUnlockPolicy.cs`](../WordSoul.Domain/Policies/RoomUnlockPolicy.cs#L49-L52), số lượng từ đạt `UserVocabularyProgress.MemoryState == "Mastered"` (`RequiredSrsMasteredWords`) là một trong 3 điều kiện bắt buộc để mở khóa phòng Gym PvE (cùng `PlayerLevel` và phòng tiên quyết).

---

## 6. Chính sách Bổ trợ & Các Điểm mù Hiện tại (Cơ sở Phân tích Sâu)

Dưới đây là những chi tiết thực tế phát hiện từ mã nguồn hiện tại đáng chú ý khi đánh giá hoặc nâng cấp thuật toán ghi nhớ:

1. **Từ bỏ dở phiên `Learning` vẫn lọt vào hàng đợi `Review` (`MemoryState = "New"`)**:
   - `EnsureUserVocabularyProgressAsync` tạo bản ghi `UserVocabularyProgress` ngay khi người học trả lời câu đầu tiên (như `PreTest`) với `MemoryState = "New"` và `NextReviewTime = UtcNow + 1 ngày`.
   - Cả `UserVocabularyProgressRepository.GetDueVocabulariesAsync` và `UserVocabularyProgressService.GetUserProgressAsync` đều **chỉ kiểm tra `NextReviewTime <= now` mà không lọc `MemoryState != "New"` hay `FirstLearnedAt != null`**. Nếu người học bỏ dở một phiên `Learning` quá 24 giờ, các từ chưa hoàn thành việc học lần đầu vẫn bị kéo vào phiên `Review`.
2. **Dữ liệu `MasteredAt` không reset khi Relapse & Nhãn `"Learning"` kép**:
   - Khi từ từ `"Mastered"` trả lời sai ở `Review`, `MemoryState` chuyển về `"Relearning"` (`Repetition = 0`), nhưng `MasteredAt` vẫn giữ nguyên mốc cũ (lần đầu đạt Mastered).
   - Ngoài ra, `"Learning"` được dùng cả cho trạng thái sau khi xong phiên học mới (`FirstLearnedAt != null, Repetition = 0`) lẫn sau 1–2 lần ôn đúng (`Repetition = 1..2`), trong khi `ProficiencyLevel` gán `Repetition <= 1` là `0 (Beginner)`.
3. **`Grade` SM-2 thiếu phân biệt cấp `1` và `2` ở Review v2+**:
   - `InitialRecallGradingPolicy` (v2) hiện chỉ trả về 4 mức `{0, 3, 4, 5}` (`Review` Stage 0 không hỗ trợ retry `NearMiss`), bỏ trống hoàn toàn mức `1` và `2` của SM-2 chuẩn (trái với Legacy `CalculateSm2Grade` có đủ `0..5`). Nếu Stage 0 gặp lỗi typo nhẹ `NearMiss`, SM-2 vẫn bị phạt gắt về `Grade = 0` và reset `Repetition = 0`.
4. **`CalculateRetentionScore` không suy giảm theo thời gian (*Time Decay*)**:
   - `RetentionScore` là tỷ lệ cộng dồn tuyến tính `InitialRecallCorrectCount / InitialRecallCount` + bonus `Repetition` tối đa `+20`, chỉ được tính lại **khi có lượt ôn mới**. Từ đã `Mastered` bị bỏ quên 6 tháng vẫn giữ nguyên `RetentionScore` cao cho tới khi bị ôn lại và rớt.
5. **Ba Policy đã đăng ký DI nhưng chưa nối vào luồng runtime chính**:
   - [`ReviewQueueHandoffPolicy`](../WordSoul.Application/Services/SRS/ReviewQueueHandoffPolicy.cs), [`ReviewScheduleSignalPolicy`](../WordSoul.Application/Services/SRS/ReviewScheduleSignalPolicy.cs) và [`SrsPolicyRecoveryPolicy`](../WordSoul.Application/Services/SRS/SrsPolicyRecoveryPolicy.cs) đã được đăng ký Singleton trong [`Program.cs`](../WordSoul.Api/Program.cs#L328-L330) (`M04`/`M10`), nhưng mới dừng ở các pure evaluator (chưa có bảng/store lưu snapshot hoặc chỉ số trượt) và chưa được `SRSService` / `LearningSessionService` gọi tới.
   - Ranh giới giữa `SRS` nghĩa (`M04`) và phát âm (`M05`) hiện chủ động cô lập qua [`PronunciationMemoryImpactPolicy`](../WordSoul.Application/Services/PronunciationMemoryImpactPolicy.cs) (`m04-pronunciation-memory-impact-v1`: `ImpactDisposition = "PROFILE_ONLY"`, `MemoryMutationAllowed = false`) cùng [`PronunciationSkillMessageConsumer`](../WordSoul.Application/Services/PronunciationSkillMessageConsumer.cs); đồng thời `SRSService` còn ghi chú `TODO` cho tự động mở Achievement khi đạt `Mastered`.

---

## 7. Cơ sở Khoa học & Benchmark Công khai (Bối cảnh Pre-launch)

Vì WordSoul chưa phát hành cho người dùng thật, các quyết định nâng cấp trước khi ra mắt (**Pre-launch**) không thể dựa vào thử nghiệm A/B hay đo Log-Loss/RMSE trên `VocabularyReviewHistory` nội bộ. Thay vào đó, lộ trình dựa trên 3 nguồn bằng chứng học thuật và benchmark cộng đồng quy mô lớn sau:

1. **Lý thuyết Giảm sử dụng Mới (*New Theory of Disuse*, Bjork & Bjork)**:
   - Trí nhớ gồm *Storage Strength* (độ bền lưu trữ — không bị xóa sạch về `0` sau một lần quên) và *Retrieval Strength* (khả năng truy xuất tức thời — suy giảm nhanh khi quên nhưng khôi phục nhanh hơn từ chưa học).
   - Cơ sở trực tiếp cho *Soft Lapse* ở SM-2 nâng cao và công thức *Post-Lapse Stability* trong FSRS-4.5 / FSRS-5:

$$S_f' = \min\Bigl(S,\; w_{11} \cdot D^{-w_{12}} \cdot \bigl((S + 1)^{w_{13}} - 1\bigr) \cdot e^{w_{14} \cdot (1 - R)}\Bigr)$$

2. **Benchmark quy mô lớn `open-spaced-repetition/srs-benchmark` (727 triệu – 1,7 tỷ lượt ôn tập Anki thực tế)**:
   - Bảng đối chiếu sai số dự đoán xác suất nhớ $R$ (Log Loss / RMSE càng thấp càng tốt; AUC càng cao càng tốt):

| Thuật toán | Số tham số | Log Loss ↓ | RMSE (bins) ↓ | AUC ↑ | Ý nghĩa cho WordSoul |
|---|---|---|---|---|---|
| **Original SM-2 (1987)** | `0` | `~0.7220` | `~0.2030` | `~0.6030` | Mô hình quy tắc tĩnh tương đương cốt lõi `SRSAlgorithm` hiện tại. |
| **Anki SM-2 Variant** | Heuristic | `~0.6160` | `~0.1720` | `~0.6130` | Biến thể SM-2 có bonus ôn trễ, độ lệch xác suất vẫn cao. |
| **Trainable SM-2** | Tùy biến | `~0.5805` | — | — | Ngay cả khi tối ưu tham số, kiến trúc SM-2 vẫn bị giới hạn trần độ chính xác. |
| **FSRS-5** | `19` (`w0..w18`) | `~0.3560` | `~0.0741` | `~0.7011` | **Pre-trained default weights** đã vượt SM-2 từ ngày đầu; tách xử lý ôn trong ngày. |
| **FSRS-6** | `21` | `~0.3460` | `~0.0653` | `~0.7034` | Phiên bản mới hơn cho phép tùy biến độ dốc đường cong quên theo user. |

   - Trên từng tập dữ liệu người dùng, FSRS vượt trội SM-2 tối ưu ở khoảng **97.4%** bộ sưu tập. Quan trọng nhất ở giai đoạn Pre-launch: bộ tham số mặc định (*pre-trained default parameters*) của FSRS-5 vận hành hiệu quả ngay mà chưa cần dữ liệu lịch sử riêng của người dùng để huấn luyện lại.
   - Ngoài ra, FSRS hoạt động ổn định với cả **chấm điểm nhị phân (`Again`/`Good`)** lẫn **4 mức chuẩn hóa (`Again`/`Hard`/`Good`/`Easy`)**, phù hợp với cơ chế chấm tự động dựa trên đúng/sai + tốc độ + gợi ý của WordSoul (tránh sai lệch cảm tính khi người dùng tự bấm nút `Hard`).
3. **Half-Life Regression (*HLR*, Settles & Meeder — ACL 2016)**:
   - Nghiên cứu trên **12,9 triệu** lượt học ngôn ngữ của Duolingo cho thấy mô hình ước lượng *half-life* từ đặc trưng từ vựng/kỹ năng (*lexeme features*) cải thiện rõ độ chính xác so với Leitner/Pimsleur và tăng khoảng **12%** mức độ gắn kết hàng ngày (*daily engagement*). Tuy nhiên, HLR đòi hỏi dữ liệu thực tế lớn để hồi quy trọng số nên giai đoạn Pre-launch chỉ nên kế thừa tư duy phân tách kênh, chưa tự đặt trọng số hồi quy phức tạp.

---

## 8. Lộ trình Nâng cấp Thuật toán Ghi nhớ 3 Giai đoạn (Đã Hiệu chỉnh Pre-launch / Post-launch)

### Giai đoạn 1: Vá lỗ hổng & Tối ưu SM-2 (Ngắn hạn — Không đổi Schema lớn)

1. **Chặn rò rỉ từ `"New"` vào hàng đợi `Review`**:
   - Sửa đồng bộ tại cả **3 điểm**: `GetDueVocabulariesAsync` và `GetDueProgressesAsync` trong [`UserVocabularyProgressRepository.cs`](../WordSoul.Infrastructure/Persistence/Repositories/UserVocabularyProgressRepository.cs#L35-L59), cùng phần tính `ReviewWordCount` và `NextReviewTime` trong [`UserVocabularyProgressService.cs`](../WordSoul.Application/Services/UserVocabularyProgressService.cs#L61-L70) (lọc `p.MemoryState != "New" && p.FirstLearnedAt != null`).
2. **Giảm xóc khi quên (*Soft Lapse*) trong [`SRSAlgorithm.cs`](../WordSoul.Application/Services/SRS/SRSAlgorithm.cs#L47-L120)**:
   - Thay vì luôn ép `Interval = 0` khi `Grade < 3`, áp dụng *Post-Lapse Interval* bảo toàn một phần nền tảng cho từ có `currentInterval >= SecondIntervalDays` (hoặc từng đạt `Review`/`Mastered`), nhưng kẹp trần hợp lý (ví dụ `Math.Clamp((int)Math.Round(currentInterval * 0.2), 1, 7)`) để không giãn quá xa sau khi vừa quên.
   - Xử lý nhất quán mốc `MasteredAt` (giữ là mốc đạt `Mastered` đầu tiên hoặc tách trường trạng thái/mốc relapse thay vì gây hiểu nhầm với `MemoryState = "Relearning"`).
3. **Phân hóa `NearMiss` ở Stage 0 `Review`**:
   - Hiện tại [`LearningSessionService.cs`](../WordSoul.Application/Services/LearningSessionService.cs#L1727-L1729) tắt retry tại chỗ cho Stage 0 `Review` (`isNearMissRetry = false`), còn [`AnswerEvaluator.cs`](../WordSoul.Application/Learning/QuestionFlow/AnswerEvaluator.cs#L48-L57) phân loại lỗi chính tả nhẹ thành `AnswerOutcome.NearMiss` (`AcademicCorrect = false`), dẫn tới [`InitialRecallRecorder.cs`](../WordSoul.Application/Learning/InitialRecall/InitialRecallRecorder.cs#L26-L29) chỉ truyền `IsCorrect = false` và phạt `Grade = 0`.
   - **Điều chỉnh**: Mở rộng [`IInitialRecallGradingPolicy.cs`](../WordSoul.Application/Learning/InitialRecall/IInitialRecallGradingPolicy.cs) nhận thêm `AnswerOutcome` (vẫn giữ `isNearMissRetry = false` để bảo toàn *Academic Truth* ở Stage 0). Khi `Outcome == NearMiss`, có thể gán `Grade = 2` (giảm nhẹ `EF` `-0.32` thay vì `-0.80` và đi qua nhánh *Soft Lapse*, vì `SRSAlgorithm` hiện reset `Repetition = 0` với mọi `Grade < 3`) hoặc cân nhắc `Grade = 3` nếu chính sách cho phép giữ `Repetition`.
4. **Kết nối 3 Policy đang bỏ trống đúng tầng kiến trúc (không gộp hết vào `SRSService`)**:
   - `ReviewQueueHandoffPolicy` ➔ gắn vào [`CreateReviewingSessionAsync`](../WordSoul.Application/Services/LearningSessionService.cs#L265) (lưu snapshot/reservation 15 phút, loại trừ từ vừa recall để tránh lặp phiên).
   - `ReviewScheduleSignalPolicy` ➔ gắn vào luồng thông báo/worker (`NotificationBackgroundService`) sau khi lịch ôn đổi.
   - `SrsPolicyRecoveryPolicy` ➔ bổ sung lớp tổng hợp chỉ số cửa sổ trượt (`relapseRatePercent > 35%`, `errorRatePercent > 5%`) từ `VocabularyReviewHistory` / telemetry trước khi kích hoạt rollback về `SrsAlgorithmSettings.Default`.
5. **Tính `EstimatedRetrievability` động & Sắp xếp hàng đợi theo đường cong quên**:
   - *Lưu ý schema*: `UserVocabularyProgress` hiện chỉ có `LastUpdated` (chưa tách `LastReviewedAt`), cần chuẩn hóa mốc review gần nhất (hoặc đọc `ReviewTime` gần nhất từ `VocabularyReviewHistory`) trước khi tính thời gian trôi qua $\Delta t$.
   - *Công thức liên thông FSRS*: Giữ nguyên `RetentionScore` cho tương thích ngược và bổ sung hàm động dùng công thức lũy thừa của FSRS:

$$R(\Delta t) = \left(1 + \frac{19}{81} \cdot \frac{\Delta t}{S}\right)^{-0.5}, \qquad S \approx \max(1, \text{Interval})$$

   - Tại $\Delta t = \text{Interval}$, mô hình cho $R = 0.90$ (khớp trực tiếp giả định 90% của SM-2). Dùng giá trị `EstimatedRetrievability` tăng dần làm tiêu chí ưu tiên hàng đợi ôn tập (thay vì `NextReviewTime` thô) và hiển thị độ "phai màu" trên UI.

### Giai đoạn 2: Chuyển đổi sang FSRS (Trung hạn — Tách pha Pre-launch & Post-launch)

- **Ánh xạ đầu vào `InitialRecall` ➔ 4 hạng FSRS**: Thay vì thêm nút bấm chủ quan trên UI, ánh xạ trực tiếp từ kết quả Stage 0:
  - Sai (`!isCorrect`, và tùy chọn `NearMiss`) ➔ `Again (1)` *(hoặc `NearMiss -> Hard (2)` nếu cho qua typo nhẹ)*.
  - Đúng dùng gợi ý hoặc chậm `> 10s` ➔ `Hard (2)`.
  - Đúng không gợi ý `5–10s` ➔ `Good (3)`.
  - Đúng không gợi ý `<= 5s` ➔ `Easy (4)`.
- **Pha 2A — Triển khai trước khi có dữ liệu người dùng thật (Pre-launch)**:
  1. Bỏ bước đánh giá Log-Loss/RMSE nội bộ trước khi launch; sử dụng trực tiếp **bộ trọng số mặc định pre-trained của FSRS-5** (`w0..w18`) bên cạnh SM-2 (theo chế độ *Shadow Mode*, bổ sung 3 cột `Difficulty`, `Stability`, `Retrievability` trên `UserVocabularyProgress`).
  2. Thay thế thử nghiệm user thật bằng **Unit Tests & Property-based Simulation**: kiểm chứng tính đơn điệu của `Stability`, hành vi hồi phục sau lapse (`Post-Lapse Stability`), và bảo đảm công thức nghịch đảo tìm `Interval` khớp mục tiêu `DesiredRetention = 0.90` cấu hình qua `SrsAlgorithmSettings`.
- **Pha 2B — Hậu kiểm & Cá nhân hóa sau khi có người dùng thật (Post-launch Gate)**:
  1. Khi `VocabularyReviewHistory` đã tích lũy đủ lịch sử thực tế, chạy đánh giá ngoại tuyến **Log-Loss** & **RMSE (bins)** so sánh xác suất dự đoán `Retrievability` (FSRS) với `EstimatedRetrievability` / `RetentionScore` (SM-2) trên dữ liệu WordSoul.
  2. Chuyển quyền điều phối lịch chính sang FSRS điều khiển bằng `DesiredRetention`, và kích hoạt optimizer cá nhân hóa tham số khi từng người dùng đạt đủ ngưỡng lịch sử ôn tập (vài trăm đến hàng nghìn lượt).

### Giai đoạn 3: Hợp nhất SRS Đa phương thức (Dài hạn — Gắn với `FlowVersion >= 6`)

- **Nâng cấp hợp đồng `M04` ↔ `M05`**: Đã có nền tảng sạch tại [`PronunciationMemoryImpactPolicy.cs`](../WordSoul.Application/Services/PronunciationMemoryImpactPolicy.cs) (`m04-pronunciation-memory-impact-v1`) và [`PronunciationSkillMessageConsumer.cs`](../WordSoul.Application/Services/PronunciationSkillMessageConsumer.cs). Khi triển khai *Dynamic Review Modality (`v6`)*, nâng cấp policy lên version mới cho phép ghi nhận đóng góp theo từng kênh (`Meaning`, `Listening`, `Speaking`).
- **Chiến lược khởi tạo (Pre-launch ➔ Post-launch)**:
  - *Trước khi có đủ dữ liệu theo kênh*: Không tự đặt hệ số hồi quy HLR tùy ý; giữ 1 trục `Stability` chung (FSRS) cho từ vựng kèm **quy tắc khởi tạo bảo thủ theo kênh (*rule-based priors*)** (ví dụ thất bại ở `Speaking` chỉ rút ngắn lịch luyện nói hoặc điều chỉnh nhẹ bước nhảy, không kéo tụt toàn bộ lịch `Mastered` nghĩa).
  - *Sau khi thu thập đủ log `VocabularyReviewHistory` gắn kèm `QuestionVariant`*: Dùng dữ liệu thực tế để hiệu chỉnh *Modality Weight* riêng cho `Meaning`, `Listening`, `Speaking` theo hướng HLR.

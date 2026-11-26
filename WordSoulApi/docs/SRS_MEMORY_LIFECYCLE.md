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
   - [`ReviewQueueHandoffPolicy`](../WordSoul.Application/Services/SRS/ReviewQueueHandoffPolicy.cs), [`ReviewScheduleSignalPolicy`](../WordSoul.Application/Services/SRS/ReviewScheduleSignalPolicy.cs) và [`SrsPolicyRecoveryPolicy`](../WordSoul.Application/Services/SRS/SrsPolicyRecoveryPolicy.cs) đã được đăng ký Singleton trong `Program.cs` (`M04`/`M10`), nhưng `SRSService` và `LearningSessionService` hiện chưa gọi tới (ví dụ auto-rollback khi tỷ lệ relapse > `35%`).
   - Dữ liệu `SRS` nghĩa (`M04`) và phát âm (`M05`, `PronunciationAttempt.StreakDisposition`) hiện hoàn toàn độc lập; đồng thời `SRSService` còn ghi chú `TODO` cho tự động mở Achievement khi đạt `Mastered`.

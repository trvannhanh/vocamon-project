# Thuật toán Ghi nhớ & Vòng đời Trí nhớ Từ vựng (SM-2 SRS Lifecycle)

Tài liệu kỹ thuật đặc tả cơ chế ghi nhớ dài hạn (**Pillar 2** — `M04` kết hợp `M03` & `M08`) dựa trực tiếp trên mã nguồn hiện tại của `WordSoul.Domain`, `WordSoul.Application` và `WordSoul.Infrastructure`.

> Tài liệu này đi cùng [LEARNING_QUESTION_FLOW.md](./LEARNING_QUESTION_FLOW.md) (luồng câu hỏi v1–v5) và [LEARNING_GAMIFICATION.md](./LEARNING_GAMIFICATION.md) (gamification phiên học) để làm cơ sở phân tích, đánh giá và nâng cấp thuật toán (SM-2 ➔ FSRS ➔ Đa phương thức).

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
| | `NextReviewTime` | `UtcNow + 1 day` | Mốc UTC mà kể từ đó từ vựng được xem là đến hạn (khi đủ điều kiện ôn) |
| **Vòng đời & Retention** | `MemoryState` | `"New"` | Trạng thái vòng đời: `New`, `Learning`, `Review`, `Mastered`, `Relearning` |
| | `RetentionScore` | `0` | Điểm duy trì `0..100` (tính từ tỷ lệ `InitialRecall` + thưởng `Repetition`) |
| | `FirstLearnedAt`, `MasteredAt`, `LastReviewedAt` | `null` | Mốc hoàn thành học lần đầu, chạm `Mastered`, và mốc UTC ôn thực sự phục vụ `ResolveEffectiveLastReviewUtc` / FSRS $\Delta t$ |
| **FSRS-5 Shadow State (Pha 2A)** | `Difficulty`, `Stability`, `Retrievability` | `null` | Trạng thái mô hình 3 tham số $(D, S, R)$ cập nhật song song bên cạnh SM-2 khi `SrsFsrsShadowEnabled = true` (kèm telemetry `Fsrs*` trên `VocabularyReviewHistory`) |
| **Telemetry tách bạch (v2+)** | `InitialRecallCount`, `InitialRecallCorrectCount` | `0` | Số lượt gợi nhớ đầu tiên trong phiên `Review` (không lẫn sửa sai) |
| | `LearningPracticeAttemptCount`, `LearningPracticeSuccessCount` | `0` | Tổng số câu `CountsAsRecall` trong phiên `Learning` |
| | `RemediationAttemptCount`, `RemediationSuccessCount` | `0` | Số lượt luyện sửa sai (Stage 2 `CorrectiveRecall` của `Review`) |
| **Telemetry Legacy (v1)** | `TotalAttempt`, `CorrectAttempt`, `CorrectCount`, `WrongCount` | `0` | Bộ đếm cũ chỉ cập nhật khi `FlowVersion == 1` |

*Thuộc tính suy diễn không lưu DB*:
- `ProficiencyLevel` dựa vào `Repetition`: `<= 1 -> 0 (Beginner)`, `2..3 -> 1 (Learning)`, `4..5 -> 2 (Intermediate)`, `6..7 -> 3 (Advanced)`, `>= 8 -> 4 (Mastered)`.
- `IsEligibleForReview => MemoryState != "New" && FirstLearnedAt != null`.
- `IsDue => IsEligibleForReview && NextReviewTime <= DateTime.UtcNow`.

---

## 2. Sơ đồ Vòng đời `MemoryState` & Luồng Cập nhật

```mermaid
flowchart TD
    Start(["Chua co ban ghi UserVocabularyProgress"]) -->|"Answer dau tien trong Learning (EnsureUserVocabularyProgressAsync)"| New["New (EF=2.5, Interval=1, Rep=0, FirstLearnedAt=null)"]
    New -->|"Hoan thanh tu trong Learning"| LearnInit["Learning (FirstLearnedAt=UtcNow, giu NextReview=UtcNow+1d)"]
    LearnInit -->|"Den han Review & InitialRecall Grade >= 3 (Rep=1,2)"| Learning["Learning (Rep=1 -> 1d; Rep=2 -> 6d)"]
    Learning -->|"Review Grade >= 3 (Rep >= 3 & Interval < 21d)"| Review["Review (Interval = ceil(Interval * EF))"]
    Review -->|"Review Grade >= 3 & Interval >= 21d"| Mastered["Mastered (MasteredAt duoc ghi 1 lan)"]
    Learning -->|"Review Grade < 3"| Relearn["Relearning (Rep=0; Soft Lapse 1..7d hoac 0d)"]
    Review -->|"Review Grade < 3 (Soft Lapse)"| Relearn
    Mastered -->|"Review Grade < 3 (Soft Lapse)"| Relearn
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

### 3.1. Nhánh Versioned (`FlowVersion = 2` legacy & `FlowVersion = 6` — Mặc định `Review` hiện tại)

Thông qua [`InitialRecallRecorder.cs`](../WordSoul.Application/Learning/InitialRecall/InitialRecallRecorder.cs) và [`ReviewOutcomeProcessor.cs`](../WordSoul.Application/Learning/ReviewOutcome/ReviewOutcomeProcessor.cs):

1. Chỉ capture **đúng 1 lần** khi thỏa tất cả điều kiện:
   - `session.Type == SessionType.Review`
   - `session.FlowVersion` thuộc nhánh versioned (`QuestionFlowVersions.ReviewV6 = 6` hoặc `QuestionFlowVersions.Current = 2`)
   - `flowStep.Phase == QuestionPhase.InitialRecall` và `answerRecord.StageIndexBefore == 0`
   - `!sessionVocab.IsInitialRecallCaptured`
   *(Tại Stage 0 `Review`, `isNearMissRetry` luôn là `false` để bảo toàn Academic Truth.)*
2. Chấm điểm `Grade` theo [`InitialRecallGradingPolicy.cs`](../WordSoul.Application/Learning/InitialRecall/InitialRecallGradingPolicy.cs) (`Version = 3`, hỗ trợ thêm `SpeakingScoreSnapshot` >= 85 ➔ `5`, >= 75 ➔ `4`, pass ➔ `3`, `NearMiss` ➔ `2`):

| Kết quả | Điều kiện tốc độ, gợi ý & `AnswerOutcome` | `Grade` (`0..5`) | `ReviewGradeReason` |
|---|---|---|---|
| Sai hoàn toàn (`!isCorrect`) | `Outcome != NearMiss` | **`0`** | `FailedInitialRecall` |
| Sai chính tả nhẹ (`!isCorrect`) | `Outcome == AnswerOutcome.NearMiss` | **`2`** | `NearMissInitialRecall` |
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

## 4. Thuật toán SM-2, Soft Lapse & Cấu hình Động ([`SRSAlgorithm.cs`](../WordSoul.Application/Services/SRS/SRSAlgorithm.cs))

### 4.1. Công thức Toán học Thực tế

Với input `(grade, currentEF, currentInterval, currentRepetition)` và bộ tham số [`SrsAlgorithmSettings`](../WordSoul.Application/Services/SRS/SrsAlgorithmSettings.cs):

1. **Cập nhật Ease Factor (`CalculateNewEaseFactor`)**:
   - `EF' = currentEF + (0.1 - (5 - grade) * (0.08 + (5 - grade) * 0.02))`
   - Clamp trong `[settings.MinEaseFactor, settings.MaxEaseFactor]`.
2. **Cập nhật Repetition**:
   - Nếu `grade >= 3`: `newRepetition = currentRepetition + 1`
   - Nếu `grade < 3`: `newRepetition = 0`
3. **Cập nhật Interval (`CalculateNewInterval`, đơn vị: ngày)**:
   - `newRepetition == 0`:
     - Nếu `currentRepetition >= 2 || currentInterval >= settings.SecondIntervalDays` (*Soft Lapse*): giữ lại một phần khoảng cách, `ratio = (grade == 2 ? 0.3 : 0.2)`, giá trị `Math.Clamp((int)Math.Round(currentInterval * ratio, AwayFromZero), 1, 7)` (từ `1` đến tối đa `7` ngày).
     - Ngược lại (từ còn ở giai đoạn đầu): `0` (ôn lại ngay trong ngày / phiên kế).
   - `newRepetition == 1`: `settings.FirstIntervalDays` (mặc định `1`)
   - `newRepetition == 2`: `settings.SecondIntervalDays` (mặc định `6`)
   - `newRepetition >= 3`: `(int)Math.Ceiling(currentInterval * newEF)`
4. **Ngày ôn kế tiếp**: `UtcNow.AddDays(newInterval)`.
5. **Điểm duy trì tĩnh (`CalculateRetentionScore`)**:
   - Nếu `correctCount + wrongCount == 0` ➔ `0`.
   - Ngược lại: `accuracy = (decimal)correctCount / (correctCount + wrongCount) * 100`
   - `repetitionBonus = Min(repetition * RetentionBonusPerRepetition, RetentionBonusMaximum)`
   - `RetentionScore = Min(accuracy + repetitionBonus, 100)`
   - *Lưu ý*: `SRSService` truyền vào `correctCount = progress.InitialRecallCorrectCount` và `wrongCount = progress.InitialRecallCount - progress.InitialRecallCorrectCount`.
6. **Xác suất nhớ động (`CalculateEstimatedRetrievability` & `ResolveEffectiveLastReviewUtc`)**:
   - Sử dụng đường cong quên lũy thừa chuẩn FSRS-4.5/5 với $S \approx \max(1, \text{Interval})$ và $\Delta t$ tính từ mốc review gần nhất trong `VocabularyReviewHistory` (fallback suy từ `NextReviewTime - Interval` hoặc `FirstLearnedAt` / `LastUpdated`):

$$R(\Delta t) = \left(1 + \frac{19}{81} \cdot \frac{\Delta t}{S}\right)^{-0.5} \in [0, 1]$$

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
| `SrsDesiredRetention` | `0.90` | `> 0.5 && < 1.0` |
| `SrsFsrsShadowEnabled` | `true` | `Boolean` |

---

## 5. Hàng đợi Ôn tập, Thống kê & Tương tác Liên Module

### 5.1. Chọn Từ Đến Hạn (`SRSService.GetDueVocabulariesAsync` & Handoff)

1. [`UserVocabularyProgressRepository.GetDueVocabulariesAsync`](../WordSoul.Infrastructure/Persistence/Repositories/UserVocabularyProgressRepository.cs#L35-L45) lọc `p.UserId == userId && p.MemoryState != "New" && p.FirstLearnedAt != null && p.NextReviewTime <= asOf` (đồng bộ cùng `GetDueProgressesAsync`, `SetVocabularyRepository.GetUnreviewdVocabulariesFromSetAsync`, `AdminDashboardService`, và `NotificationBackgroundService`).
2. `SRSService.GetDueVocabulariesAsync` lấy mốc review gần nhất qua `IVocabularyReviewHistoryRepository.GetLatestReviewTimesByUserAsync`, tính `EstimatedRetrievability` và sắp xếp ưu tiên:
   - Thứ tự 1: `EstimatedRetrievability` tăng dần (từ sắp quên nhất theo đường cong quên lên trước).
   - Thứ tự 2: `NextReviewTime` tăng dần.
   - Thứ tự 3: `RetentionScore` tăng dần.
3. [`LearningSessionService.CreateReviewingSessionAsync`](../WordSoul.Application/Services/LearningSessionService.cs#L265) đi qua [`ReviewQueueHandoffPolicy`](../WordSoul.Application/Services/SRS/ReviewQueueHandoffPolicy.cs) (`Create` & `Replay`, loại trùng, bảo toàn thứ tự `EstimatedRetrievability`) và lấy tối đa `WordsPerSession` từ vựng (mặc định **`5`** trong `SystemConfiguration`) để tạo phiên `Review`.

### 5.2. Tự Giám sát Policy & Tín hiệu Nhắc ôn

- **`SrsPolicyRecoveryPolicy` trong [`SRSService.cs`](../WordSoul.Application/Services/SRS/SRSService.cs)**: Khi `PolicyVersion != Default.PolicyVersion` và cửa sổ 7 ngày gần nhất có đủ tối thiểu `20` bản ghi trong `VocabularyReviewHistory`, hệ thống kiểm tra tỷ lệ relapse (`Grade < 3`). Nếu vượt `35%`, `SRSService` log cảnh báo `CRITICAL_SRS_POLICY_ROLLBACK` và tự fallback sang `SrsAlgorithmSettings.Default`.
- **`ReviewScheduleSignalPolicy` trong [`NotificationBackgroundService.cs`](../WordSoul.Infrastructure/BackgroundServices/NotificationBackgroundService.cs)**: Lọc `MemoryState != "New" && FirstLearnedAt != null`, phát tín hiệu lịch ôn cho user active; nếu không còn từ đến hạn (`CurrentDueCount == 0`) sẽ tự đánh dấu đã đọc các nhắc ôn cũ chưa đọc để chống thông báo ma.

### 5.3. Báo cáo Tiến độ (`GET /api/users/progress`)

[`UserVocabularyProgressService.GetUserProgressAsync`](../WordSoul.Application/Services/UserVocabularyProgressService.cs#L33-L220) tổng hợp:
- `ReviewWordCount` và `NextReviewTime` chỉ tính trên tập đã hoàn thành học lần đầu (`IsEligibleForReview`).
- `AverageEstimatedRetrievability` (`0..100`, làm tròn 1 chữ số thập phân) dùng dữ liệu `VocabularyReviewHistory` của người học.
- `VocabularyStats` (nhóm theo `ProficiencyLevel` 0..4) và `MemoryStateStats` (nhóm theo `MemoryState`).
- `StruggleWords`: Top 10 từ có `InitialRecallCount - InitialRecallCorrectCount > 0` nhiều nhất.
- `RetentionRate` (`sum(InitialRecallCorrectCount) / sum(InitialRecallCount) * 100`), `AverageRecallSpeed` (trung bình `ResponseTimeSeconds` từ `VocabularyReviewHistory`) và `WeeklyActivities` (7 ngày gần nhất theo UTC).

### 5.4. Liên kết Mở khóa Đấu trường PvE (`RoomUnlockPolicy`)

Trong [`RoomUnlockPolicy.cs`](../WordSoul.Domain/Policies/RoomUnlockPolicy.cs#L49-L52), số lượng từ đạt `UserVocabularyProgress.MemoryState == "Mastered"` (`RequiredSrsMasteredWords`) là một trong 3 điều kiện bắt buộc để mở khóa phòng Gym PvE (cùng `PlayerLevel` và phòng tiên quyết).

---

## 6. Trạng thái Các Điểm mù Sau Giai đoạn 1 (Cơ sở cho Giai đoạn 2–3)

1. **Đã khắc phục ở Giai đoạn 1**:
   - Chặn triệt để từ bỏ dở `MemoryState = "New"` rò rỉ vào `GetDueVocabulariesAsync`, `GetDueProgressesAsync`, `GetUserProgressAsync`, `AdminDashboardService`, `SetVocabularyRepository` và `NotificationBackgroundService`.
   - Hỗ trợ *Soft Lapse* (`1..7` ngày) trong `SRSAlgorithm` và nhận diện `NearMiss` ở Stage 0 `Review` (`Grade = 2`, `ReviewGradeReason.NearMissInitialRecall`) trong `InitialRecallGradingPolicy` + `InitialRecallRecorder`.
   - Tích hợp `EstimatedRetrievability` động (đường cong lũy thừa FSRS) để sắp xếp hàng đợi và hiển thị `AverageEstimatedRetrievability`; nối `ReviewQueueHandoffPolicy`, `SrsPolicyRecoveryPolicy` và `ReviewScheduleSignalPolicy` đúng tầng.
2. **Các điểm còn mở cho Giai đoạn 2–3**:
   - *Dữ liệu `MasteredAt` khi Relapse & Nhãn `"Learning"` kép*: Khi từ `"Mastered"` rớt về `"Relearning"`, `MasteredAt` vẫn giữ mốc đạt `Mastered` đầu tiên; nhãn `"Learning"` vẫn dùng cho cả vừa xong phiên học mới (`Repetition = 0`) lẫn `Repetition = 1..2`.
   - *Mốc `LastReviewedAt` chuyên biệt*: Hiện dùng `VocabularyReviewHistory` gần nhất hoặc suy từ `NextReviewTime - Interval` / `LastUpdated`; khi lên FSRS (Giai đoạn 2) nên bổ sung cột `LastReviewedAt` cùng `Difficulty`, `Stability`, `Retrievability`.
   - *Tách biệt `M04` ↔ `M05` & Achievement `MasterWords`*: [`PronunciationMemoryImpactPolicy`](../WordSoul.Application/Services/PronunciationMemoryImpactPolicy.cs) (`m04-pronunciation-memory-impact-v1`) giữ `PROFILE_ONLY` cho luyện phát âm tự do cùng [`PronunciationSkillMessageConsumer`](../WordSoul.Application/Services/PronunciationSkillMessageConsumer.cs), đồng thời `LRN-117` đã nối `IUserAchievementService` mở Achievement `MasterWords` khi đạt `Mastered` và `LRN-119` đã bật lớp bảo vệ kênh phát âm trong `Review` (`SrsSpeakingChannelGuardPolicy`).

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
| **Original SM-2 (1987)** | `0` | `~0.7220` | `~0.2030` | `~0.6030` | Mô hình quy tắc tĩnh tương đương cốt lõi `SRSAlgorithm` ban đầu. |
| **Anki SM-2 Variant** | Heuristic | `~0.6160` | `~0.1720` | `~0.6130` | Biến thể SM-2 có bonus ôn trễ, độ lệch xác suất vẫn cao. |
| **Trainable SM-2** | Tùy biến | `~0.5805` | — | — | Ngay cả khi tối ưu tham số, kiến trúc SM-2 vẫn bị giới hạn trần độ chính xác. |
| **FSRS-5** | `19` (`w0..w18`) | `~0.3560` | `~0.0741` | `~0.7011` | **Pre-trained default weights** đã vượt SM-2 từ ngày đầu; tách xử lý ôn trong ngày. |
| **FSRS-6** | `21` | `~0.3460` | `~0.0653` | `~0.7034` | Phiên bản mới hơn cho phép tùy biến độ dốc đường cong quên theo user. |

   - Trên từng tập dữ liệu người dùng, FSRS vượt trội SM-2 tối ưu ở khoảng **97.4%** bộ sưu tập. Quan trọng nhất ở giai đoạn Pre-launch: bộ tham số mặc định (*pre-trained default parameters*) của FSRS-5 vận hành hiệu quả ngay mà chưa cần dữ liệu lịch sử riêng của người dùng để huấn luyện lại.
   - Ngoài ra, FSRS hoạt động ổn định với cả **chấm điểm nhị phân (`Again`/`Good`)** lẫn **4 mức chuẩn hóa (`Again`/`Hard`/`Good`/`Easy`)**, phù hợp với cơ chế chấm tự động dựa trên đúng/sai + tốc độ + gợi ý của WordSoul (tránh sai lệch cảm tính khi người dùng tự bấm nút `Hard`).
3. **Half-Life Regression (*HLR*, Settles & Meeder — ACL 2016)**:
   - Nghiên cứu trên **12,9 triệu** lượt học ngôn ngữ của Duolingo cho thấy mô hình ước lượng *half-life* từ đặc trưng từ vựng/kỹ năng (*lexeme features*) cải thiện rõ độ chính xác so với Leitner/Pimsleur và tăng khoảng **12%** mức độ gắn kết hàng ngày (*daily engagement*). Tuy nhiên, HLR đòi hỏi dữ liệu thực tế lớn để hồi quy trọng số nên giai đoạn Pre-launch chỉ nên kế thừa tư duy phân tách kênh, chưa tự đặt trọng số hồi quy phức tạp.

---

## 8. Lộ trình Nâng cấp Thuật toán Ghi nhớ 3 Giai đoạn (Chuẩn Pre-launch / Post-launch)

### Giai đoạn 1: Vá lỗ hổng & Tối ưu SM-2 (Ngắn hạn — Không đổi Schema lớn) — **[Đã hoàn thành]**

- Chặn rò rỉ từ `"New"` ở repository, progress service, admin dashboard và background notification worker.
- Áp dụng *Soft Lapse* (`1..7` ngày) trong `SRSAlgorithm` và tách `NearMiss` ở Stage 0 `Review` (`Grade = 2`).
- Kích hoạt `ReviewQueueHandoffPolicy`, `SrsPolicyRecoveryPolicy`, `ReviewScheduleSignalPolicy` đúng tầng kiến trúc và tính `EstimatedRetrievability` động để ưu tiên hàng đợi ôn tập.

### Giai đoạn 2: Chuyển đổi sang FSRS (Trung hạn — Tách pha Pre-launch & Post-launch)

- **Ánh xạ đầu vào `InitialRecall` ➔ 4 hạng FSRS**: Thay vì thêm nút bấm chủ quan trên UI, ánh xạ trực tiếp từ kết quả Stage 0:
  - Sai (`!isCorrect`, và tùy chọn `NearMiss`) ➔ `Again (1)` *(hoặc `NearMiss -> Hard (2)` nếu cho qua typo nhẹ)*.
  - Đúng dùng gợi ý hoặc chậm `> 10s` ➔ `Hard (2)`.
  - Đúng không gợi ý `5–10s` ➔ `Good (3)`.
  - Đúng không gợi ý `<= 5s` ➔ `Easy (4)`.
- **Pha 2A — Pre-launch Shadow Mode — `[Đã hoàn thành]`**:
  1. Triển khai [`FsrsAlgorithm.cs`](../WordSoul.Application/Services/SRS/FsrsAlgorithm.cs) dùng bộ **19 trọng số mặc định pre-trained của FSRS-5** (`w0..w18`, version `"fsrs-5-default-19"`, xử lý short-term `< 1d` và post-lapse stability $S'_f$), ánh xạ `NearMiss` (`Grade = 2`) ➔ `Again (1)` để log `y ∈ {0, 1}` đồng nhất.
  2. Bổ sung `LastReviewedAt`, `Difficulty`, `Stability`, `Retrievability` trên `UserVocabularyProgress`, 8 cột audit `Fsrs*` trên `VocabularyReviewHistory` (migrations SQL Server & PostgreSQL) và cấu hình `SrsDesiredRetention` (`0.90`) / `SrsFsrsShadowEnabled` (`true`) trong [`SrsAlgorithmSettings.cs`](../WordSoul.Application/Services/SRS/SrsAlgorithmSettings.cs); tích hợp không xâm lấn trong `SRSService.UpdateAfterReviewAsync` và `ReviewOutcomeProcessor`.
  3. Kiểm chứng qua Unit Tests & Property-based Simulation (`FsrsPhase2ATests`) + Integration Tests: bảo toàn 100% lịch SM-2 hiện hành, kiểm chứng tính đơn điệu của `Stability`, hành vi hồi phục sau lapse, $D \in [1, 10]$, và công thức nghịch đảo khớp `DesiredRetention`.
- **Pha 2B — Hậu kiểm & Cá nhân hóa sau khi có người dùng thật (Post-launch Gate)**:
  1. Khi `VocabularyReviewHistory` đã tích lũy đủ lịch sử thực tế, chạy đánh giá ngoại tuyến **Log-Loss** & **RMSE (bins)** so sánh xác suất dự đoán `Retrievability` (FSRS) với `EstimatedRetrievability` / `RetentionScore` (SM-2) trên dữ liệu WordSoul.
  2. Chuyển quyền điều phối lịch chính sang FSRS điều khiển bằng `DesiredRetention`, và kích hoạt optimizer cá nhân hóa tham số khi từng người dùng đạt đủ ngưỡng lịch sử ôn tập (vài trăm đến hàng nghìn lượt).

### Giai đoạn 3: Hợp nhất SRS Đa phương thức (Dài hạn — Gắn với `FlowVersion >= 6`)

- **Nâng cấp hợp đồng `M04` ↔ `M05`**: Đã có nền tảng sạch tại [`PronunciationMemoryImpactPolicy.cs`](../WordSoul.Application/Services/PronunciationMemoryImpactPolicy.cs) (`m04-pronunciation-memory-impact-v1`) và [`PronunciationSkillMessageConsumer.cs`](../WordSoul.Application/Services/PronunciationSkillMessageConsumer.cs). Khi bật `ReviewV6` (`FlowVersion = 6`), đã bổ sung [`SrsSpeakingChannelGuardPolicy.cs`](../WordSoul.Application/Services/SRS/SrsSpeakingChannelGuardPolicy.cs) (`m04-speaking-channel-guard-v1`) làm quy tắc bảo thủ bước đầu và nối `GET /api/users/me/due-vocabularies` (`VocabularyDueDto` kèm `Meaning`, `MemoryState`, `EstimatedRetrievability`).
- **Chiến lược khởi tạo (Pre-launch ➔ Post-launch)**:
  - *Trước khi có đủ dữ liệu theo kênh (Đã triển khai — `LRN-119`)*: Giữ 1 trục `Stability` chung (FSRS) cho từ vựng kèm **quy tắc bảo vệ kênh (*rule-based priors*)**: thất bại ở Stage 0 `Speaking` trên từ `Mastered` giữ nguyên `MemoryState = "Mastered"` (`Repetition`/`Interval`), kéo `NextReviewTime` về `3–7` ngày, nới nhẹ EF `-0.05`, nhưng vẫn log trung thực `FsrsRating = 1` vào `VocabularyReviewHistory` và tự hạ 1 bậc câu hỏi vào lần ôn kế tiếp khi `LastGrade < 3`.
  - *Sau khi thu thập đủ log `VocabularyReviewHistory` gắn kèm `QuestionVariant`*: Dùng dữ liệu thực tế để hiệu chỉnh *Modality Weight* riêng cho `Meaning`, `Listening`, `Speaking` theo hướng HLR.

# Luồng Câu hỏi Phiên học & Ôn tập (FlowVersion v1 – v6)

Tài liệu kỹ thuật tổng hợp kiến trúc và hành vi runtime của **Question Flow Engine** trong phân hệ học từ vựng (`M03`), đối chiếu trực tiếp mã nguồn `WordSoul.Domain`, `WordSoul.Application`, `WordSoul.Api` và `wordsoul-app`.

> **Lưu ý về phân biệt tài liệu**: Thư mục [specs/03-phien-hoc-va-kiem-tra/](./specs/03-phien-hoc-va-kiem-tra/README.md) lưu các bản đặc tả phân tích ban đầu (ví dụ mã khái niệm `FLOW_NEW_v1.0` trong `THIET-KE-PHIEN-BAN-HOA-LUONG-CAU-HOI.md`). Tài liệu này mô tả **hành vi thực thi thực tế** của `LearningSession.FlowVersion` từ `1` đến `6`.

---

## 1. Kiến trúc Điều phối & Nguyên tắc Pinning

Mỗi `LearningSession` lưu một số nguyên `FlowVersion` tại thời điểm khởi tạo và **giữ cố định suốt vòng đời phiên** (*Flow Version Pinning*). Nhờ đó, khi hệ thống nâng cấp mặc định lên phiên bản mới, các phiên đang học dở (`IsCompleted = false`) vẫn tiếp tục chạy theo đúng policy cũ cho tới khi kết thúc.

### Khởi tạo mặc định hiện tại (`LearningSessionService.CreateSessionAsync`)

| Loại phiên (`SessionType`) | `FlowVersion` được gán khi tạo mới | Hằng số `QuestionFlowVersions` | Policy thực thi qua `QuestionFlowResolver` |
|---|---|---|---|
| **Learning** (Học mới) | **`5`** | `AdaptiveV5` | `AdaptiveLearningV5FlowPolicy` (6 stages) |
| **Review** (Ôn tập) | **`6`** | `ReviewV6` | `ReviewV6FlowPolicy` (3 stages, Dynamic Stage 0) |
| Legacy fallback trên Entity | **`1`** | `Legacy` | `LegacyQuestionFlowPolicy` (4 stages) |

### Bảng so sánh nhanh qua các Version

| Tiêu chí | v1 (`Legacy`) | v2 (`Current`) | v3 (`Adaptive`) | v4 (`AdaptiveWithSpeaking`) | v5 (`AdaptiveV5`) | v6 (`ReviewV6`) |
|---|---|---|---|---|---|---|
| **Hằng số** | `Legacy` (`1`) | `Current` (`2`) | `Adaptive` (`3`) | `AdaptiveWithSpeaking` (`4`) | `AdaptiveV5` (`5`) | `ReviewV6` (`6`) |
| **IsVersioned()** | `false` | `true` | `true` | `true` | `true` | `true` |
| **Tách Learning / Review** | Không (dùng chung 1 policy) | Có (`Learning`: 4, `Review`: 3) | `Learning`: 5, `Review`: fallback v2 (3) | `Learning`: 6, `Review`: fallback v2 (3) | `Learning`: 6, `Review`: fallback v2 (3) | `Learning`: fallback v5 (6), `Review`: 3 (Dynamic Stage 0) |
| **Pre-Test đầu vào** | Không | Không | Đúng `<= 5s` hoàn thành ngay | Đúng `<= 5s` hoàn thành ngay | **Siết chặt**: `<= 5s` ➔ Stage 4 `Listening`; chậm/hint ➔ Stage 3 `FillInContext` | `Review` Stage 0 chọn động (`FillInContext` / `WordFromMeaning` / `ListenAndType` / `SpeakWord`) & pin trên `SessionVocabulary` |
| **Thứ tự Scaffolding** | Tuyến tính (`+1 / -1`) | Tuyến tính (`+1 / -1`) | `FillInContext (2)` trước `MeaningFromWord (3)` | Như v3 + `Speaking (5)` | **`MeaningFromWord (2)` trước `FillInContext (3)`** | `InitialRecall (0)` ➔ `Feedback Flashcard (1)` ➔ `CorrectiveRecall (2)` (chống trùng `Listening`) |
| **Che `Meaning` DTO** | Có gửi `Meaning` | Có gửi `Meaning` | Có gửi `Meaning` | Có gửi `Meaning` | **Ẩn `Meaning = null`** khi `MeaningFromWord` chưa reveal | Ẩn `PronunciationUrl = null` ở Stage 0 `Speaking`, tắt cloze khi `WordFromMeaning` |
| **Phát âm (`Speaking`)** | Không | Không | Không | Có (Stage 5, AI & retry 1 lần) | Có (Stage 5, AI & retry 1 lần) | Có ở Stage 0 `Review` (chấm điểm AI 85/75/pass, tắt retry tại chỗ để giữ sạch *Academic Truth*) |
| **Interleaving Retry** | Tĩnh (`DefaultRetrySpacing = 2`) | Tĩnh (`2`) | Tĩnh (`2`) | Tĩnh (`2`) | **Dynamic Expanding** (`1 / 2 / 4` theo streak `AnswerRecord`) |
| **`BonusChallenge` `WrongWord`** | Chấm thủ công | Chấm thủ công | Chấm thủ công | Chấm thủ công | **Tự động sinh** MCQ tương phản + chống farm |
| **Fallback tắt nghe / nói** | Listening ➔ `RecallFromMeaning` | Listening ➔ `RecallFromMeaning` | Listening ➔ `RecallFromMeaning` | Listening ➔ `RecallFromMeaning`; Speaking ➔ `TypeInsteadOfSpeaking` | Như v4 |
| **Sửa sai tại chỗ (`NearMiss`)** | Trong `Learning` hoặc `IsRemediation` | Trong `Learning` hoặc `IsRemediation` | Có (Text typing) | Có (Text typing & 1 lần `NeedsPractice`) | Như v4 |
| **Ghi nhận SRS (`Review`)** | SM-2 cuối từ (`CalculateSm2Grade`) | `InitialRecallRecorder` tại Stage 0 | Dùng Review v2 (`InitialRecallRecorder` chỉ capture khi `FlowVersion == 2`) | Dùng Review v2 | Dùng Review v2 |

Các tệp nguồn chính:
- [QuestionFlowVersions.cs](../WordSoul.Application/Learning/QuestionFlow/QuestionFlowVersions.cs)
- [QuestionFlowResolver.cs](../WordSoul.Application/Learning/QuestionFlow/QuestionFlowResolver.cs)
- [AdaptiveLearningV5FlowPolicy.cs](../WordSoul.Application/Learning/QuestionFlow/AdaptiveLearningV5FlowPolicy.cs)
- [FlowStep.cs](../WordSoul.Application/Learning/QuestionFlow/FlowStep.cs)
- [LearningSessionService.cs](../WordSoul.Application/Services/LearningSessionService.cs)

---

## 2. Tham chiếu Domain Enums

Các giá trị số được lưu bền vững trong DB (`AnswerRecord`, `LearningSession`) và trao đổi qua DTO.

### 2.1. `QuestionType` ([QuestionType.cs](../WordSoul.Domain/Enums/QuestionType.cs))

| Giá trị | Tên Enum | Mục đích |
|---|---|---|
| `0` | `Flashcard` | Thẻ học ghi nhớ / xem lại đáp án |
| `1` | `FillInBlank` | Tự luận điền từ vào ngữ cảnh hoặc từ gợi ý nghĩa |
| `2` | `MultipleChoice` | Trắc nghiệm 4 lựa chọn |
| `3` | `Listening` | Nghe phát âm và gõ lại từ |
| `4` | `Speaking` | Ghi âm đọc từ và chấm điểm phát âm |

### 2.2. `QuestionVariant` ([QuestionVariant.cs](../WordSoul.Domain/Enums/QuestionVariant.cs))

| Giá trị | Tên Enum | Ngữ cảnh sử dụng |
|---|---|---|
| `0` | `WordFromMeaning` | Xem nghĩa tiếng Việt ➔ chọn/nhập từ tiếng Anh (mặc định v1, v2; Stage 0 PreTest v3/v4/v5; `BonusChallenge` tương phản v5) |
| `1` | `MeaningFromWord` | MCQ đảo chiều: xem từ tiếng Anh ➔ chọn nghĩa tiếng Việt (Stage 3 v3/v4; **Stage 2 v5**; ẩn `Meaning = null` trong DTO khi chưa reveal) |
| `10` | `FillInContext` | Điền từ vào câu ví dụ khuyết (`Description` thay từ bằng `___`) (Stage 2 v3/v4; **Stage 3 v5**) |
| `11` | `FillWithFirstLetter` | Hỗ trợ render gợi ý chữ cái đầu (`BuildFirstLetterHint`) |
| `20` | `ListenAndType` | Nghe audio mẫu và gõ từ (Stage 4 v3/v4/v5) |
| `21` | `RecallFromMeaning` | Fallback của `Listening` (`FillInBlank`) khi người dùng bật "Không thể nghe lúc này" |
| `22` | `TypeInsteadOfSpeaking` | Fallback của `Speaking` (`FillInBlank`) khi bật "Không thể phát âm lúc này" hoặc server tắt pronunciation |
| `30` | `StandardFlashcard` | Flashcard tiêu chuẩn trong v3/v4/v5 |
| `40` | `SpeakWord` | Đọc to từ tiếng Anh theo mẫu (Stage 5 v4/v5) |

### 2.3. `QuestionPhase` ([QuestionPhase.cs](../WordSoul.Domain/Enums/QuestionPhase.cs)) & `AnswerOutcome` ([AnswerOutcome.cs](../WordSoul.Domain/Enums/AnswerOutcome.cs))

- **`QuestionPhase`**: `Study = 0`, `GuidedRecall = 1`, `Recognition = 2`, `ProductiveRecall = 3`, `InitialRecall = 4`, `Feedback = 5`, `CorrectiveRecall = 6`, `PreTest = 7`, `BonusChallenge = 8`.
- **`AnswerOutcome`**: `Correct = 0`, `NearMiss = 1` (gõ gần đúng theo Levenshtein hoặc phát âm `NEEDS_PRACTICE`), `WrongWord = 2` (gõ nhầm từ khác trong cùng phiên), `Forgotten = 3` (sai hoàn toàn / chưa đạt).

---

## 3. Chi tiết Luồng Câu hỏi theo Version

### 3.1. Version 1 — `Legacy` (`FlowVersion = 1`)

- **Policy**: [`LegacyQuestionFlowPolicy`](../WordSoul.Application/Learning/QuestionFlow/LegacyQuestionFlowPolicy.cs) (`TotalStages = 4`)
- **Áp dụng**: cả `SessionType.Learning` và `SessionType.Review` có `FlowVersion = 1`.

| Stage (`CurrentStageIndex`) | `QuestionType` | `QuestionPhase` | `Variant` | `RevealsAnswer` | `CountsAsRecall` | `IsRemediation` | Khi Đúng | Khi Sai |
|---|---|---|---|---|---|---|---|---|
| `0` | `Flashcard` (`0`) | `Study` (`0`) | `WordFromMeaning` (`0`) | `true` | `false` | `false` | ➔ Stage `1` | ➔ Stage `0` |
| `1` | `FillInBlank` (`1`) | `GuidedRecall` (`1`) | `WordFromMeaning` (`0`) | `false` | `true` | `true` | ➔ Stage `2` | ➔ Stage `0` |
| `2` | `MultipleChoice` (`2`) | `Recognition` (`2`) | `WordFromMeaning` (`0`) | `false` | `true` | `true` | ➔ Stage `3` | ➔ Stage `1` |
| `3` | `Listening` (`3`) | `ProductiveRecall` (`3`) | `WordFromMeaning` (`0`) | `false` | `true` | `true` | **Hoàn thành** (`IsCompleted = true`, Stage `4`) | ➔ Stage `2` |

```mermaid
flowchart LR
    S0["Stage 0: Flashcard (Study)"] -->|Tiep tuc| S1["Stage 1: FillInBlank (GuidedRecall)"]
    S1 -->|Dung| S2["Stage 2: MultipleChoice (Recognition)"]
    S1 -->|Sai| S0
    S2 -->|Dung| S3["Stage 3: Listening (ProductiveRecall)"]
    S2 -->|Sai| S1
    S3 -->|Dung| Done(["Hoan thanh tu (Stage 4)"])
    S3 -->|Sai| S2
```

**Đặc điểm v1**:
- Quy tắc chuyển stage đơn giản: đúng `stage + 1` (hoàn thành khi `>= 4`), sai `Math.Max(0, stage - 1)`.
- Với phiên `Review` v1: chỉ cập nhật SRS khi từ vừa chạm `IsCompleted = true`. Hệ thống tổng hợp tất cả `AnswerRecord` của từ trong phiên qua `CalculateSm2Grade`:
  - `wrongAttempts = Math.Max(0, attemptCount - TotalStages)`.
  - Đúng: `wrongAttempts == 0 && avgResponseTime <= 5 && totalHints == 0` ➔ `5`; `wrongAttempts == 0 && avgResponseTime <= 10` ➔ `4`; `wrongAttempts <= 1` ➔ `3`; `wrongAttempts == 2` ➔ `2`; `>= 3` ➔ `1`.
  - Chưa hoàn thành (`!isCorrect`): `totalHints > 0 ? 1 : 0`.

---

### 3.2. Version 2 — `Current` (`FlowVersion = 2`)

Version 2 tách rạch ròi giữa **Học mới (`Learning`)** và **Ôn tập (`Review`)**, đồng thời cô lập bằng chứng gợi nhớ đầu tiên (`InitialRecall`) khỏi các vòng luyện sửa sai.

#### Nhánh A: Phiên Học mới (`SessionType.Learning`, `FlowVersion = 2`)

- **Policy**: [`LearningQuestionFlowPolicy`](../WordSoul.Application/Learning/QuestionFlow/LearningQuestionFlowPolicy.cs) (`TotalStages = 4`)
- Trình tự 4 stage giống v1 (`Flashcard` ➔ `FillInBlank` ➔ `MultipleChoice` ➔ `Listening`) và quy tắc `+1 / -1` tương tự, **khác ở 2 điểm**:
  1. Tất cả các bước đều đặt `IsRemediation = false`.
  2. Vì `QuestionFlowVersions.IsVersioned(2) == true`, các bước `CountsAsRecall = true` ghi vào `LearningPracticeAttemptCount` / `LearningPracticeSuccessCount` thay vì bộ đếm legacy.

#### Nhánh B: Phiên Ôn tập (`SessionType.Review`, `FlowVersion = 2` — Mặc định Review hiện tại)

- **Policy**: [`ReviewQuestionFlowPolicy`](../WordSoul.Application/Learning/QuestionFlow/ReviewQuestionFlowPolicy.cs) (`TotalStages = 3`, được tái sử dụng cho `SessionType.Review` cả ở `FlowVersion = 2, 3, 4, 5`).

| Stage (`CurrentStageIndex`) | `QuestionType` | `QuestionPhase` | `Variant` | `RevealsAnswer` | `CountsAsRecall` | `IsRemediation` | Khi Đúng | Khi Sai |
|---|---|---|---|---|---|---|---|---|
| `0` | `FillInBlank` (`1`) | `InitialRecall` (`4`) | `WordFromMeaning` (`0`) | `false` | `true` | `false` | **Hoàn thành** (`IsCompleted = true`, Stage `3`) | ➔ Stage `1` |
| `1` | `Flashcard` (`0`) | `Feedback` (`5`) | `WordFromMeaning` (`0`) | `true` | `false` | `true` | ➔ Stage `2` | ➔ Stage `2` |
| `2` | `Listening` (`3`) | `CorrectiveRecall` (`6`) | `WordFromMeaning` (`0`) | `false` | `true` | `true` | **Hoàn thành** (`IsCompleted = true`, Stage `3`) | ➔ Stage `1` |

```mermaid
flowchart TD
    R0["Stage 0: FillInBlank (InitialRecall)"] -->|Dung| RDone(["Hoan thanh tu (Stage 3)"])
    R0 -->|Sai| R1["Stage 1: Flashcard (Feedback)"]
    R0 -.->|"Capture 1 lan duy nhat"| SRS[("InitialRecallRecorder -> SRS SM-2")]
    R1 -->|Da xem lai| R2["Stage 2: Listening (CorrectiveRecall)"]
    R2 -->|Dung| RDone
    R2 -->|Sai| R1
```

**Chính sách SRS của Review v2** ([`InitialRecallRecorder.cs`](../WordSoul.Application/Learning/InitialRecall/InitialRecallRecorder.cs) & [`InitialRecallGradingPolicy.cs`](../WordSoul.Application/Learning/InitialRecall/InitialRecallGradingPolicy.cs)):
- Chỉ capture **duy nhất 1 lần** ngay khi trả lời Stage 0 (`session.Type == Review && session.FlowVersion == 2 && flowStep.Phase == InitialRecall && StageIndexBefore == 0`).
- Bảng quy đổi điểm SM-2 (`InitialRecallGradingPolicy`, `Version = 2`):
  - Sai (`!isCorrect`) ➔ `0` (`FailedInitialRecall`)
  - Đúng, `hintCount == 0 && responseTimeSeconds <= 5` ➔ `5` (`FastUnaidedRecall`)
  - Đúng, `hintCount == 0 && responseTimeSeconds <= 10` ➔ `4` (`HesitantUnaidedRecall`)
  - Đúng các trường hợp còn lại (dùng gợi ý hoặc `> 10s`) ➔ `3` (`DifficultOrAssistedRecall`)
- Nếu sai ở Stage 0, từ đi sang Stage 1 (`Feedback`) rồi Stage 2 (`CorrectiveRecall`) để củng cố. Các bước sửa sai này ghi vào `RemediationAttemptCount` / `RemediationSuccessCount` và **không bao giờ ghi đè** điểm SRS đã chốt tại Stage 0.
- Lưu ý: ở Stage 0 (`IsRemediation == false`, `SessionType.Review`), `isNearMissRetry` là `false` nên gõ nhầm nhẹ ngay lần đầu trong phiên ôn vẫn tính là chưa nhớ và đưa sang Stage 1 xem lại; còn khi vào Stage 2 (`IsRemediation == true`), người dùng được phép thử lại tại chỗ nếu `NearMiss`.

---

### 3.3. Version 3 — `Adaptive` (`FlowVersion = 3`)

- **Policy (`Learning`)**: [`AdaptiveLearningFlowPolicy`](../WordSoul.Application/Learning/QuestionFlow/AdaptiveLearningFlowPolicy.cs) (`TotalStages = 5`)
- **Policy (`Review`)**: Fallback về `ReviewQuestionFlowPolicy` (`TotalStages = 3`).
- **Mục tiêu**: Kiểm tra kiến thức sẵn có bằng Pre-Test ở Stage 0, rút ngắn lộ trình khi người học phản xạ nhanh không cần gợi ý, và đảo chiều câu hỏi trắc nghiệm ở Stage 3 (`MeaningFromWord`).

| Stage | `QuestionType` | `QuestionPhase` | `Variant` | `RevealsAnswer` | `CountsAsRecall` | Điều kiện & Chuyển tiếp |
|---|---|---|---|---|---|---|
| `0` | `MultipleChoice` (`2`) | `PreTest` (`7`) | `WordFromMeaning` (`0`) | `false` | `true` | Đúng & `t <= 5.0s` & `hint == 0` ➔ **Hoàn thành** (`Stage 5`); Đúng nhưng `> 5.0s` hoặc `hint > 0` ➔ **Stage `4`**; Sai ➔ **Stage `1`** |
| `1` | `Flashcard` (`0`) | `Study` (`0`) | `StandardFlashcard` (`30`) | `true` | `false` | Luôn sang **Stage `2`** |
| `2` | `FillInBlank` (`1`) | `GuidedRecall` (`1`) | `FillInContext` (`10`) | `false` | `true` | Đúng & `t <= 8.0s` & `hint == 0` ➔ Nhảy thẳng **Stage `4`**; Đúng còn lại ➔ **Stage `3`**; Sai ➔ Lùi **Stage `1`** |
| `3` | `MultipleChoice` (`2`) | `Recognition` (`2`) | `MeaningFromWord` (`1`) | `false` | `true` | Đúng ➔ **Stage `4`**; Sai ➔ Lùi **Stage `2`** |
| `4` | `Listening` (`3`) | `ProductiveRecall` (`3`) | `ListenAndType` (`20`) | `false` | `true` | Đúng ➔ **Hoàn thành** (`Stage 5`); Sai ➔ Lùi **Stage `3`** |

*Hằng số ngưỡng*: `PreTestFastResponseThresholdSeconds = 5.0`, `GuidedRecallFastResponseThresholdSeconds = 8.0`. Tất cả các stage v3 đều có `IsRemediation = false`.

```mermaid
flowchart TD
    V3_0["Stage 0: PreTest (MCQ WordFromMeaning)"] -->|"Dung nhanh <= 5s, 0 hint"| V3_Done(["Hoan thanh tu (Stage 5)"])
    V3_0 -->|"Dung cham > 5s hoac dung hint"| V3_4["Stage 4: Listening (ListenAndType)"]
    V3_0 -->|"Sai"| V3_1["Stage 1: Flashcard (Study)"]
    V3_1 -->|"Tiep tuc"| V3_2["Stage 2: FillInBlank (FillInContext)"]
    V3_2 -->|"Dung nhanh <= 8s, 0 hint"| V3_4
    V3_2 -->|"Dung cham hoac dung hint"| V3_3["Stage 3: MCQ Dao chieu (MeaningFromWord)"]
    V3_2 -->|"Sai"| V3_1
    V3_3 -->|"Dung"| V3_4
    V3_3 -->|"Sai"| V3_2
    V3_4 -->|"Dung"| V3_Done
    V3_4 -->|"Sai"| V3_3
```

---

### 3.4. Version 4 — `AdaptiveWithSpeaking` (`FlowVersion = 4`)

- **Policy (`Learning`)**: [`AdaptiveSpeakingLearningFlowPolicy`](../WordSoul.Application/Learning/QuestionFlow/AdaptiveSpeakingLearningFlowPolicy.cs) (`TotalStages = 6`)
- **Policy (`Review`)**: `ReviewQuestionFlowPolicy` (`TotalStages = 3`).
- **Thay đổi so với v3**: Kế thừa toàn bộ `BaseSteps` (Stage `0..4`) của v3 và mở rộng **Stage 5 (`Speaking` / `SpeakWord`)** ở cuối luồng thông qua hàm lõi dùng chung `AdaptiveLearningFlowPolicy.EvaluateCore(..., hasSpeakingStage: true)`.

| Stage | Điểm khác biệt so với v3 |
|---|---|
| `0` (`PreTest`) | Đúng nhanh (`<= 5.0s`, `hint == 0`) vẫn **Hoàn thành ngay** (`Stage 6`); đúng chậm/có hint vẫn nhảy tới Stage `4` (`Listening`), sau đó đi qua Stage `5` (`Speaking`). |
| `1` – `3` | Giữ nguyên hoàn toàn so với v3. |
| `4` (`Listening`) | Đúng ➔ Sang **Stage `5` (`Speaking`)** thay vì hoàn thành ngay; Sai ➔ Lùi Stage `3`. |
| `5` (`Speaking`) | **Mới**: `QuestionType = Speaking (4)`, `Phase = ProductiveRecall (3)`, `Variant = SpeakWord (40)`, `RevealsAnswer = false`, `CountsAsRecall = true`, `IsRemediation = false`. Đúng ➔ **Hoàn thành** (`Stage 6`); Sai ➔ Lùi **Stage `4` (`Listening`)** để nghe lại phát âm mẫu trước khi nói tiếp. |

*Hiển thị prompt cho Stage 5*: Dù `RevealsAnswer = false`, `CreateQuizQuestionDto` đặt `showsPromptWord = revealsAnswer || type == QuestionType.Speaking` để luôn gửi `Word`, `Pronunciation` và `PronunciationUrl` giúp người học nhìn từ, nghe lại mẫu nếu cần và đọc to vào micro.

```mermaid
flowchart TD
    V4_0["Stage 0: PreTest (MCQ)"] -->|"Dung nhanh <= 5s, 0 hint"| V4_Done(["Hoan thanh tu (Stage 6)"])
    V4_0 -->|"Dung cham hoac dung hint"| V4_4["Stage 4: Listening (ListenAndType)"]
    V4_0 -->|"Sai"| V4_1["Stage 1: Flashcard (Study)"]
    V4_1 -->|"Tiep tuc"| V4_2["Stage 2: FillInBlank (FillInContext)"]
    V4_2 -->|"Dung nhanh <= 8s, 0 hint"| V4_4
    V4_2 -->|"Dung cham hoac dung hint"| V4_3["Stage 3: MCQ Dao chieu (MeaningFromWord)"]
    V4_2 -->|"Sai"| V4_1
    V4_3 -->|"Dung"| V4_4
    V4_3 -->|"Sai"| V4_2
    V4_4 -->|"Dung"| V4_5["Stage 5: Speaking (SpeakWord)"]
    V4_4 -->|"Sai"| V4_3
    V4_5 -->|"Pass (Correct)"| V4_Done
    V4_5 -.->|"NeedsPractice lan 1 (NearMiss)"| V4_5
    V4_5 -->|"Khong dat (Forgotten)"| V4_4
```

---

### 3.5. Version 5 — `AdaptiveV5` (`FlowVersion = 5`, Mặc định Learning hiện tại)

- **Policy (`Learning`)**: [`AdaptiveLearningV5FlowPolicy`](../WordSoul.Application/Learning/QuestionFlow/AdaptiveLearningV5FlowPolicy.cs) (`TotalStages = 6`)
- **Policy (`Review`)**: `ReviewQuestionFlowPolicy` (`TotalStages = 3`).
- **Mục tiêu nâng cấp so với v4**: Khắc phục rủi ro đoán mò ở `PreTest`, sắp xếp lại *Scaffolding* (nhận diện `MeaningFromWord` trước tự luận `FillInContext`), khóa rò rỉ `Meaning` trong DTO khi chưa reveal, và kích hoạt `Dynamic Expanding Retry` + `BonusChallenge` tương phản cho `WrongWord`.

| Stage | `QuestionType` | `QuestionPhase` | `Variant` | `RevealsAnswer` | `CountsAsRecall` | Điều kiện & Chuyển tiếp |
|---|---|---|---|---|---|---|
| `0` | `MultipleChoice` (`2`) | `PreTest` (`7`) | `WordFromMeaning` (`0`) | `false` | `true` | `t <= 5.0s && hint == 0` ➔ **Stage `4`** (`Listening`); chậm / có hint ➔ **Stage `3`** (`FillInContext`); Sai ➔ **Stage `1`** (`Flashcard`) |
| `1` | `Flashcard` (`0`) | `Study` (`0`) | `StandardFlashcard` (`30`) | `true` | `false` | Luôn sang **Stage `2`** (`Recognition`) |
| `2` | `MultipleChoice` (`2`) | `Recognition` (`2`) | `MeaningFromWord` (`1`) | `false` | `true` | Đúng ➔ **Stage `3`** (`FillInContext`); Sai ➔ Lùi **Stage `1`** (`Flashcard`) |
| `3` | `FillInBlank` (`1`) | `GuidedRecall` (`1`) | `FillInContext` (`10`) | `false` | `true` | Đúng ➔ **Stage `4`** (`Listening`); Sai ➔ Lùi **Stage `2`** (`Recognition`) |
| `4` | `Listening` (`3`) | `ProductiveRecall` (`3`) | `ListenAndType` (`20`) | `false` | `true` | Đúng ➔ **Stage `5`** (`Speaking`); Sai ➔ Lùi **Stage `3`** (`FillInContext`) |
| `5` | `Speaking` (`4`) | `ProductiveRecall` (`3`) | `SpeakWord` (`40`) | `false` | `true` | Đúng ➔ **Hoàn thành** (`Stage 6`); `NearMiss` (1 lần) ➔ giữ Stage `5`; `Forgotten` ➔ **Stage `4`** |

```mermaid
flowchart TD
    V5_0["Stage 0: PreTest (MCQ WordFromMeaning)"] -->|"Dung nhanh <= 5s, 0 hint"| V5_4["Stage 4: Listening (ListenAndType)"]
    V5_0 -->|"Dung cham hoac dung hint"| V5_3["Stage 3: FillInBlank (FillInContext)"]
    V5_0 -->|"Sai"| V5_1["Stage 1: Flashcard (Study)"]
    V5_1 -->|"Tiep tuc"| V5_2["Stage 2: MCQ Dao chieu (MeaningFromWord)"]
    V5_2 -->|"Dung"| V5_3
    V5_2 -->|"Sai"| V5_1
    V5_3 -->|"Dung"| V5_4
    V5_3 -->|"Sai"| V5_2
    V5_4 -->|"Dung"| V5_5["Stage 5: Speaking (SpeakWord)"]
    V5_4 -->|"Sai"| V5_3
    V5_5 -->|"Pass (Correct)"| V5_Done(["Hoan thanh tu (Stage 6)"])
    V5_5 -.->|"NeedsPractice lan 1 (NearMiss)"| V5_5
    V5_5 -->|"Khong dat (Forgotten)"| V5_4
```

---

### 3.6. Version 6 — `ReviewV6` (`FlowVersion = 6`, Mặc định `Review` hiện tại)

- **Policy (`Review`)**: [`ReviewV6FlowPolicy`](../WordSoul.Application/Learning/QuestionFlow/ReviewV6FlowPolicy.cs) (`TotalStages = 3`, kết hợp [`ReviewModalitySelector`](../WordSoul.Application/Learning/QuestionFlow/ReviewModalitySelector.cs)).
- **Policy (`Learning`)**: Fallback về `AdaptiveLearningV5FlowPolicy` (`TotalStages = 6`).
- **Luồng chọn phương thức Stage 0 (`InitialRecall`) lúc tạo phiên (`CreateReviewingSessionAsync`)**:
  1. Từ trưởng thành (`Interval >= SrsMasteredIntervalDays (21)` && `Repetition >= 3`): ưu tiên `SpeakWord` (nếu Speech provider khả dụng & không cooldown), fallback `ListenAndType`, cuối cùng `FillInContext` / `WordFromMeaning`.
  2. Từ trung bình (`Repetition >= 2` && `Interval >= SrsInitialInterval2 (6)`): ưu tiên `ListenAndType` (nếu có audio & không cooldown), fallback `FillInContext` / `WordFromMeaning`.
  3. Từ mới / relearning: `FillInContext` (khi `Description` chứa từ) hoặc `WordFromMeaning`.
  4. Pin cố định `SessionVocabulary.InitialQuestionType` & `InitialVariant` xuống DB để F5 / reload / replay idempotency không đổi dạng đề.
- **Bảo toàn *Academic Truth* & chống trùng ở Stage 2**:
  - Stage 0 `Speaking` ẩn `PronunciationUrl = null` (chỉ hiện chữ + IPA, tắt nghe mẫu trước khi nói) và tắt retry tại chỗ cho `NearMiss` (`AllowImmediateRetry = false`), ghi nhận thẳng *Soft Lapse* (`Grade = 2`) rồi chuyển qua Stage 1 (`Feedback` Flashcard).
  - `InitialRecallGradingPolicy` (Version `3`) + `InitialRecallRecorder` hỗ trợ payload `speaking:p=...;a=...;f=...;c=...` để chấm điểm phát âm (`>= 85` crisp ➔ Grade `5`, `>= 75` ➔ Grade `4`, pass ➔ Grade `3`) không phụ thuộc ngưỡng thời gian gõ phím.
  - Stage 2 (`CorrectiveRecall`) đổi sang `FillInContext` nếu Stage 0 là `Listening`, tránh lặp lại `Listening ➔ Flashcard ➔ Listening`.

---

## 4. Cơ chế Bổ trợ Xuyên suốt Phiên học

### 4.1. Đánh giá Đáp án Text & Sửa sai tại chỗ (`AnswerEvaluator` & `LevenshteinDistance`)

- Chuẩn hóa đầu vào (`AnswerEvaluator.NormalizeAnswer`): chuẩn hóa Unicode `FormKC`, gộp khoảng trắng thừa, so sánh `OrdinalIgnoreCase`.
- `MultipleChoice` với `Variant = MeaningFromWord` đối chiếu với `vocab.Meaning` (và danh sách `allMeanings` trong phiên); các dạng còn lại đối chiếu với `vocab.Word` (và `allWords`).
- `Flashcard`: luôn trả về `AnswerOutcome.Correct` (`AcademicCorrect = true`).
- Với `FillInBlank` và `Listening`, nếu không khớp tuyệt đối:
  - Kiểm tra `LevenshteinDistance.IsNearMiss` theo độ dài đáp án gốc (`NearMissThreshold`):
    - Độ dài `<= 3`: ngưỡng `0` (tắt near-miss để tránh nhầm các từ ngắn như `cat` ↔ `car`).
    - Độ dài `4–5`: cho phép sai tối đa `1` ký tự.
    - Độ dài `>= 6`: cho phép sai tối đa `2` ký tự.
  - Nếu không phải `NearMiss`: kiểm tra có khớp với một từ khác trong phiên không ➔ `WrongWord` (kèm `ConfusedWithWord`), ngược lại ➔ `Forgotten`.
- **Hành vi `isNearMissRetry`**: khi `Outcome == NearMiss` và (`session.Type == Learning` hoặc `flowStep.IsRemediation == true`):
  - Giữ nguyên `CurrentStageIndex`, `IsCompleted = false`, không phạt `CatchRate`, trả về `AllowImmediateRetry = true` để người học sửa ngay trên ô nhập mà không bị gián đoạn luồng.
  - Vẫn giữ `AcademicCorrect = false` theo nguyên tắc *Academic Truth*.

### 4.2. Chấm điểm Phát âm & Retry 1 lần (`Speaking`)

Endpoint: `POST /api/learning-sessions/{sessionId}/speaking-answers` (multipart `FormData`, file audio `1 byte .. 3 MB`, chuẩn hóa MIME mặc định `audio/wav`, `TargetAccent` hỗ trợ `en-US` hoặc `en-GB`).

1. Gọi `IPronunciationAssessmentProvider` để lấy `PronunciationScore`, `AccuracyScore`, `FluencyScore`, `CompletenessScore`, `QualityFlags`.
2. Kiểm tra guard ([`PronunciationFeedbackPolicy.Evaluate`](../WordSoul.Application/Services/PronunciationFeedbackPolicy.cs)):
   - Nếu `QualityFlags` chứa `RECOGNIZED_TEXT_MISMATCH`: ép `overall = Math.Min(score, 35.0)` và phân loại `SUBSTANDARD`.
   - Ngược lại áp dụng guard: `accuracy < 50 && fluency >= 85` (cap `55`), `completeness < 60` (cap `60`), `accuracy >= 85 && fluency < 45` (cap `72`, gán `GOOD`).
   - Ngưỡng phân loại `Classify`: `MASTERED` (`>= 85/80/80/85`), `GOOD` (`>= 70/65/60/75`), `NEEDS_PRACTICE` (`>= 50/45/40/60`), `SUBSTANDARD` (dưới ngưỡng).
3. Quyết định `AnswerVerdict` cho Stage 5:
   - Đọc `SpeakingPassScoreThreshold` từ `SystemConfiguration` (mặc định `70.0`, clamp `1..100`).
   - Đạt (`Correct`): `OverallScore >= SpeakingPassScoreThreshold` **và** `Classification != SUBSTANDARD` ➔ hoàn thành từ.
   - Gần đạt (`NearMiss` — cho thử nói lại ngay 1 lần): `Classification == NEEDS_PRACTICE` **và** `CountTrailingNearMissAtStage(attempts, stageIndex) == 0` ➔ `AllowImmediateRetry = true`, giữ nguyên Stage 5, không trừ `CatchRate`.
   - Chưa đạt (`Forgotten`): `SUBSTANDARD` hoặc đã dùng hết 1 lần retry `NearMiss` ➔ trừ `CatchRate` (nếu không có `WrongAnswerPenaltyShield`) và lùi về Stage 4 (`Listening`).

### 4.3. Điều phối Hàng đợi Câu hỏi (`QuestionInterleaver`)

Khi gọi `GET /api/learning-sessions/{sessionId}/questions` ([`QuestionInterleaver.cs`](../WordSoul.Application/Learning/QuestionFlow/QuestionInterleaver.cs)):
1. Chỉ lấy các từ `!sv.IsCompleted`, sắp xếp ban đầu theo `SessionVocabulary.Order`.
2. Tách riêng lịch sử học thuật (`ar.QuestionPhase != QuestionPhase.BonusChallenge`), sắp xếp theo `(CreatedAt, Id)`.
3. **Stage Interleaving** (`ApplyStageInterleaving`): với nhóm câu `normal`, gom theo cặp `(QuestionType, Variant)` rồi rút lần lượt round-robin để người học không gặp quá nhiều câu cùng kiểu liên tiếp.
4. **Expanding Retry Spacing** theo `FlowVersion`:
   - **`v1–v4` (`Interleave`)**: Giữ hành vi cố định — các từ có bản ghi non-bonus gần nhất bị lỗi (`!IsCorrect || Outcome is Forgotten or WrongWord`) được chèn lại sau mỗi **`2` câu** `normal` (`DefaultRetrySpacing = 2`).
   - **`v5+` (`ComputeDynamicRetrySpacings` + `InterleaveWithDynamicSpacing`)**: Điều chỉnh khoảng cách động dựa trên chuỗi `AnswerRecord` của từng từ trong phiên:
     - Sai liên tiếp `>= 2` lần ở cuối chuỗi ➔ spacing **`1`** (`StrugglingRetrySpacing`, kéo lại gần để củng cố gấp).
     - Sai `1` lần ở cuối chuỗi ➔ spacing **`2`** (`DefaultRetrySpacing`).
     - Từng sai trước đó trong phiên nhưng vừa trả lời đúng ở bước gần nhất ➔ spacing **`4`** (`ExpandingRetrySpacing`, giãn rộng khoảng cách ôn lại trong phiên).

### 4.4. Tạm tắt Nghe / Nói theo Cooldown (`Listening` & `Speaking` Fallback)

- Lưu 2 mốc độc lập trên `User`: `ListeningMutedUntilUtc` và `SpeakingMutedUntilUtc`.
- Thời lượng cooldown đọc từ `SystemConfiguration`: `ListeningMuteCooldownMinutes` (mặc định `30`, clamp `1..1440`) và `SpeakingMuteCooldownMinutes` (mặc định `30`, clamp `1..1440`).
- Endpoints cập nhật trạng thái trong phiên:
  - `PATCH /api/learning-sessions/{sessionId}/listening-mode` (`{ "isMuted": true | false }`)
  - `PATCH /api/learning-sessions/{sessionId}/speaking-mode` (`{ "isMuted": true | false }`)
  - Cả hai trả về ngay danh sách `Questions` đã được resolve lại để client (`wordsoul-app`) merge *in-place* cho các câu chưa trả lời.
- **Ánh xạ động (`ResolveEffectiveFlowStep`)** — giữ nguyên `CurrentStageIndex`, `Phase`, `CountsAsRecall`, `IsRemediation`, `CatchRate`:
  - `Listening` (khi listening cooldown đang bật) ➔ `FillInBlank` với `Variant = RecallFromMeaning (21)`.
  - `Speaking` (khi speaking cooldown đang bật **hoặc** server cấu hình `PronunciationOptions.Enabled == false`) ➔ `FillInBlank` với `Variant = TypeInsteadOfSpeaking (22)`.
- **Grace Window +5 phút (`ResolveEffectiveSubmitStep`)**: khi nhận bài nộp bằng variant fallback (`FillInBlank` + `RecallFromMeaning` hoặc `TypeInsteadOfSpeaking`), server vẫn chấp nhận thêm `5 phút` sau `*MutedUntilUtc` (hoặc vô thời hạn nếu pronunciation bị tắt trên server) nhằm tránh lỗi `409 Conflict` lúc cooldown vừa hết hạn giữa chừng câu hỏi.

### 4.5. Bonus Challenge (`QuestionPhase.BonusChallenge = 8`)

- Nếu `SubmitAnswerRequestDto.IsBonusChallenge == true`, `PersistAnswerOutcomeAsync` xử lý theo quy tắc bảo toàn *Academic Truth*:
  - Giữ nguyên `CurrentStageIndex` và `IsCompleted = false`, bỏ qua `CountsAsRecall` / metrics tiến độ từ vựng.
  - Trả lời đúng ➔ cộng thêm `CatchRate = Math.Min(1.0, CatchRate + 0.05)` (`BonusCatchRateAwarded = 0.05`).
  - Trả lời sai ➔ không trừ `CatchRate`.
- **Hành vi theo version**:
  - **`v1–v4`**: Server hỗ trợ chấm nếu client gửi request `IsBonusChallenge = true` khớp `QuestionType` hiện tại, không tự sinh câu hỏi ở `GET questions`.
  - **`v5+` (`AdaptiveV5`)**:
    - `GetSessionQuestionsCoreAsync` (`InjectContrastiveWrongWordBonusQuestions`) kiểm tra các từ chưa hoàn thành có bản ghi non-bonus gần nhất là `AnswerOutcome.WrongWord` (có `ConfusedWithWord`) và chưa có `BonusChallenge` nào sau lỗi đó ➔ tự động sinh 1 câu MCQ đối chiếu (`WordFromMeaning`, ưu tiên đưa `ConfusedWithWord` vào `Options`) chèn ngay trước lượt học kế của từ đó.
    - `SubmitAnswerAsync` (`ResolveBonusChallengeStep`) chấp nhận `MultipleChoice` ở mọi stage hiện tại của từ, chặn `QuestionType.Flashcard` và từ chối nếu không còn `WrongWord` đang chờ (chống farm `CatchRate`).

### 4.6. Tính Tiến độ Phiên (`ComputeSessionProgress`) & Bảo toàn Dữ liệu

- Công thức server-authoritative trả về đồng nhất ở cả `GET /api/learning-sessions/{sessionId}`, `POST answers` và `POST speaking-answers`:
  - `TotalStageSteps = TotalVocabularies * flowPolicy.TotalStages`
  - `CompletedStageSteps = Sum(sv.IsCompleted ? TotalStages : Clamp(sv.CurrentStageIndex, 0, TotalStages))`
  - `ProgressPercent = session.IsCompleted ? 100.0 : Round(CompletedStageSteps * 100.0 / TotalStageSteps, 1)`
- Công thức này giúp thanh tiến độ đồng bộ tức thì kể cả khi người học nhảy cóc qua `PreTest`/`GuidedRecall`, làm bài `Review`, hoặc nhấn F5 tải lại phiên đang dở.
- **Idempotency & Content Pinning**: mỗi lượt nộp gắn `SubmissionId` (`Guid`) để replay nguyên vẹn kết quả nếu gửi trùng; nội dung từ vựng trong phiên được đóng băng qua `ContentSnapshotJson` + SHA-256 `ContentRevisionDigest`.

---

## 5. Tương thích Ngược & Lưu ý Mở rộng Version

1. **Không sửa policy đã phát hành**: các phiên v1, v2, v3, v4, v5 đang còn trong DB phải giữ nguyên cấu trúc stage (`TotalStages` và ý nghĩa `CurrentStageIndex`) vì `SessionVocabulary.CurrentStageIndex` được lưu dạng số nguyên.
2. **Checklist khi thêm `FlowVersion` mới (`>= 6`)**:
   - Khai báo hằng số mới trong `QuestionFlowVersions` và cập nhật `QuestionFlowVersions.IsVersioned(...)`.
   - Tạo policy mới triển khai `IQuestionFlowPolicy` (hoặc `IAdaptiveFlowPolicy`) và đăng ký trong `QuestionFlowResolver` / `Program.cs`.
   - Kiểm tra điều kiện tại `InitialRecallRecorder.Capture(...)` nếu thay đổi `FlowVersion` áp dụng cho `SessionType.Review` (hiện chấp nhận `ReviewV6 = 6` và `Current = 2`, với `InitialRecallGradingPolicy` `Version = 3`).
   - Cập nhật giá trị gán mặc định tại `CreateSessionAsync` (hiện `Learning -> 5`, `Review -> 6`).

---

## 6. Điểm mù Học thuật (v1–v4) đã Khắc phục ở `FlowVersion = 5`

Bảng tổng hợp các vấn đề tâm lý học nhận thức ở `v1–v4` và cách **`FlowVersion = 5`** (mục **3.5**) đã xử lý hoàn chỉnh:

| Điểm mù ở `v1–v4` | Vấn đề trước đây | Cách giải quyết đã triển khai ở `v5` |
|---|---|---|
| **1. Rủi ro đoán mò ở Stage 0 `PreTest`** | Chọn đúng MCQ 4 đáp án `<= 5.0s` (0 hint) cho **Hoàn thành ngay**, bỏ qua hoàn toàn viết từ (`Listening`) & phát âm (`Speaking`). | Siết `PreTest`: đúng nhanh (`<= 5.0s`, `0` hint) nhảy thẳng **Stage 4 (`Listening`)** ➔ **Stage 5 (`Speaking`)**; đúng chậm / có hint nhảy **Stage 3 (`FillInContext`)**; không hoàn thành ngay từ MCQ. |
| **2. Đảo ngược độ khó Stage 2 & Stage 3 & rò rỉ DTO** | Sau `Flashcard (1)` gặp ngay `FillInContext (2)` rồi mới tới `MeaningFromWord (3)`; đồng thời `QuizQuestionDto` gửi kèm `Meaning` ở `MeaningFromWord`. | Đổi thứ tự *Scaffolding*: `MeaningFromWord (2)` trước `FillInContext (3)`; Backend gán `Meaning = null` khi `Variant == MeaningFromWord && !RevealsAnswer`; FE (`applyRevealedAnswerToQuestion`) cập nhật `meaning` sau khi submit. |
| **3. Khoảng cách ôn lại lỗi còn tĩnh (`DefaultRetrySpacing = 2`)** | `QuestionInterleaver` chỉ tách nhị phân theo bản ghi cuối cùng và chèn cố định sau mỗi `2` câu. | Triển khai `ComputeDynamicRetrySpacings` + `InterleaveWithDynamicSpacing` theo streak `AnswerRecord` non-bonus (`1 / 2 / 4`). |
| **4. `BonusChallenge` chưa tự kích hoạt cho lỗi `WrongWord`** | Hạ tầng `IsBonusChallenge` chỉ hoạt động thụ động và `SubmitAnswerAsync` kiểm tra khớp cứng `baseStep.QuestionType`. | Tự động sinh MCQ tương phản chứa cả từ đúng và `ConfusedWithWord` ngay trước câu lặp lại của từ bị `WrongWord`; hỗ trợ chấm `MultipleChoice` qua `ResolveBonusChallengeStep` kèm chống farm. |

---

## 7. Định hướng Kiến trúc Trung & Dài hạn (`v5+`)

Các hạng mục cần thiết kế mở rộng schema / hợp đồng M04 trước khi triển khai:

1. **Dynamic Review Modality (`FlowVersion = 6`, `ReviewV6`) — `[Đã triển khai ở LRN-115, mở rộng bảo vệ an toàn ở LRN-119]`**:
   - Đã hoàn thành [`ReviewModalitySelector.cs`](../WordSoul.Application/Learning/QuestionFlow/ReviewModalitySelector.cs), [`ReviewV6FlowPolicy.cs`](../WordSoul.Application/Learning/QuestionFlow/ReviewV6FlowPolicy.cs), [`ContextSentenceResolver.cs`](../WordSoul.Application/Learning/QuestionFlow/ContextSentenceResolver.cs) (ưu tiên `Description` và fallback `ExampleSentence` cho mọi `FillInContext` trong `Learning` lẫn `Review`), pin `InitialQuestionType`/`InitialVariant` trên `SessionVocabulary`, mở rộng `InitialRecallGradingPolicy` (`Version = 3`) & `InitialRecallRecorder`, tự hạ `1` bậc từ `Speaking` sang `Listening`/`FillInBlank` nếu từ `Mastered` vừa rớt Stage 0 (`LastGrade < 3`), tắt `PronunciationUrl` / retry `NearMiss` ở Stage 0 `Speaking`, và đồng bộ badge Stage 0/2 trên `GameScreen.tsx`.
2. **Variable Context (Đa câu ví dụ luân phiên)**:
   - `Vocabulary` hiện mới lưu 1 `Description` và 1 `ExampleSentence` (`VocabularyVariant` dùng cho biến thể đáp án từ). Cần bổ sung bảng câu ví dụ nhiều ngữ cảnh (2–3 câu/từ) kèm audio TTS cache để chống ghi nhớ vẹt theo ngữ cảnh (*Context-Dependent Memory*).
3. **Chuyển SM-2 sang FSRS (Free Spaced Repetition Scheduler) — `[Đã hoàn thành Pha 2A ở LRN-118]`**:
   - Đã triển khai FSRS-5 Shadow Mode (`FsrsAlgorithm`, 19 weights mặc định `fsrs-5-default-19`, cột `LastReviewedAt`, `Difficulty`, `Stability`, `Retrievability` và telemetry `VocabularyReviewHistory.Fsrs*`) song song cùng SM-2. Xem chi tiết tại [SRS_MEMORY_LIFECYCLE.md](./SRS_MEMORY_LIFECYCLE.md).
4. **Generative Learning (Đặt câu ngắn AI chấm)**:
   - Tách thành chế độ luyện nâng cao cho từ đã `MemoryState = "Mastered"` thay vì đưa vào vòng phiên học nhanh để tránh chi phí AI và độ trễ.

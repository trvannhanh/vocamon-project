# Hệ thống Gamification trong Phiên Học & Ôn Tập (Learning Gamification Loop)

Tài liệu kỹ thuật đặc tả toàn bộ cơ chế thưởng, buff, tỷ lệ bắt Pet, tiến trình kinh tế và phản hồi UX trong quá trình học và ôn tập (**Pillar 3** — liên thông `M03`, `M06`, `M07`, `M08`), đối chiếu trực tiếp mã nguồn Backend và `wordsoul-app`.

> Tài liệu này đi cùng [LEARNING_QUESTION_FLOW.md](./LEARNING_QUESTION_FLOW.md) (luồng câu hỏi v1–v6) và [SRS_MEMORY_LIFECYCLE.md](./SRS_MEMORY_LIFECYCLE.md) (vòng đời ghi nhớ SM-2 & FSRS Shadow).

---

## 1. Kiến trúc Tổng thể Vòng lặp Gamification

Một phiên học (`Learning`) hoặc ôn tập (`Review`) kích hoạt gamification ở **3 thời điểm** chính:

```mermaid
flowchart TD
    Create["1. Khoi tao Phien (CreateSessionAsync)"] -->|"Learning"| Encounter["SetRewardPetService chon Pet & tinh base CatchRate"]
    Create -->|"Learning & Review"| BuffSnap["PetBuffService + PetEffectCatalogService dong bang Buff Snapshot"]
    BuffSnap --> Loop["2. Trong Phien Hoc / On Tap"]
    Loop -->|"Tra loi sai (non-NearMiss, non-Bonus)"| Penalty["Giam CatchRate (neu khong co WrongAnswerPenaltyShield)"]
    Loop -->|"BonusChallenge dung (v5+)"| Boost["Cong +0.05 CatchRate (khong anh huong Academic Truth)"]
    Loop -->|"Tra loi tung cau tren FE"| UxFeed["Combo, +XP floaty, Moc 25/50/75%, Review Berry Drop"]
    Loop -->|"Hoan thanh tat ca tu"| Complete["3. Chot Phien (CompleteSessionCoreAsync)"]
    Complete -->|"Active Set & Review"| UserXp["Cong User XP * runtimeXpMultiplier (AP = 0) + 100 Active Pet XP"]
    Complete -->|"Chi Learning (Set Active)"| CatchRoll["UserOwnedPetService.GrantPetAsync roll bat Pet hoac tao DuplicateClaim"]
    Complete -->|"Transactional Outbox (30s worker)"| Outbox["LearningSessionCompletionDeliveryService -> DailyQuest Learn/Review & Gym Unlock"]
```

---

## 2. Cơ chế Gặp gỡ & Thu phục Pet (Chỉ `SessionType.Learning`)

### 2.1. Chọn Pet Gặp gỡ ([`SetRewardPetService.SelectRewardPetAsync`](../WordSoul.Application/Services/SetRewardPetService.cs#L37-L105))

Khi tạo phiên `Learning` mới:
1. Lấy danh sách `SetRewardPet` gắn với bộ từ (`VocabularySetId`), kiểm tra hợp lệ (`ConfigVersion`, `IsActive`, `0 < DropRate <= 1`).
2. Tính hệ số tăng tỉ lệ hiếm (`GetRarityMultiplier(milestone)`) theo `UserVocabularySet.TotalCompletedSession`:
   - `< 5` phiên xong: **`1.0x`**
   - `5..9`: **`5.0x`**
   - `10..19`: **`10.0x`**
   - `20..49`: **`20.0x`**
   - `>= 50`: **`50.0x`**
3. Nhân trọng số cho các Pet hiếm (`DropRate <= 0.1`): `effectiveWeight = entry.DropRate * rarityMultiplier` (còn lại giữ nguyên `DropRate`).
4. Roll ngẫu nhiên bằng `RandomNumberGenerator.GetInt32(0, 1_000_000)` và **đóng băng toàn bộ cấu hình roll** (`PetRewardConfigVersion`, `PetRewardPolicyVersion`, SHA-256 `PetRewardConfigDigest`, `PetRewardConfigSnapshotJson`, `PetRewardRoll`, `PetRewardTotalWeight`) lên `LearningSession`.

### 2.2. Biến thiên `CatchRate` trong Phiên

- **Giá trị khởi điểm theo độ hiếm ([`GetPetCatchRate`](../WordSoul.Application/Services/LearningSessionService.cs#L2596-L2607))**:
  - `Common = 1.0` (`100%`)
  - `Uncommon = 0.8` (`80%`)
  - `Rare = 0.6` (`60%`)
  - `Epic = 0.4` (`40%`)
  - `Legendary = 0.2` (`20%`)
- **Cộng buff Pet lúc tạo phiên**: `session.CatchRate += session.PetCatchBonus` (có thể vượt ngưỡng `1.0` khi cộng trực tiếp lúc tạo nếu Common + bonus).
- **Khi trả lời sai ở câu thường** (không phải `NearMiss` retry và không phải `BonusChallenge`):
  - Nếu **không** có hiệu ứng `WrongAnswerPenaltyShield >= 1`: trừ `CatchRateWrongPenalty` (SystemConfig mặc định **`0.05`**, clamp đáy `0.0`).
- **Khi trả lời `BonusChallenge`**:
  - Đúng: cộng `+0.05`, clamp trần `1.0`.
  - Sai: không bị trừ `CatchRate`.

### 2.3. Roll Bắt Pet & Xử lý Pet Trùng ([`UserOwnedPetService.GrantPetAsync`](../WordSoul.Application/Services/UserOwnedPetService.cs#L124-L325))

Tại `CompleteSessionCoreAsync`:
- Kiểm tra điều kiện: `rewardsAllowed` (bộ từ vẫn `IsActive == true`) && `sessionType == Learning` && có `PetId` & `CatchRate`.
- Tỷ lệ truyền vào `GrantPetAsync`: `Math.Max(0, session.CatchRate.Value - session.PetCatchBonus + (double)runtimeCatchBonus)` với khóa idempotency `("M03", "learning-session:{session.Id}")`.
- **Trường hợp 1 — Chưa sở hữu Pet**: Roll `RandomNumberGenerator.GetInt32(0, 1_000_000) < effectiveCatchRate * 1_000_000`. Nếu đạt ➔ tạo `UserOwnedPet` (`Level = 1`, `Experience = 0`, tự đặt `IsActive = true` nếu người chơi chưa có active Pet).
- **Trường hợp 2 — Đã sở hữu Pet**: Không roll bắt lại; sinh bản ghi `PetDuplicateClaim` (`State = "PENDING"`, `OutcomeCode = "DUPLICATE_PENDING"` trên DTO) theo chính sách `M06-PET-DUPLICATE-POLICY-1.0`. Người dùng có 3 lựa chọn phân giải qua `POST /api/pets/duplicate-claims/{claimId}/resolve`:

| `Action` | Giá trị cấp theo Rarity (`Common / Uncommon / Rare / Epic / Legendary`) | Giới hạn |
|---|---|---|
| `STAR_PROGRESS` | `StarUnits`: `1 / 2 / 3 / 5 / 8` (tăng sao khi đủ `StarUnits * StarCostMultiplier(star)` với hệ số `2/3/5/8`) | Tối đa `StarLevel = 5` |
| `KEEP_VARIANT` | Lưu `1` biến thể sở hữu (`OwnedPetVariant`) | Tối đa `5` biến thể |
| `GROWTH_MATERIAL` | `GrowthMaterialAmount`: `10 / 20 / 35 / 60 / 100` | Trần `1,000` / ngày UTC |

---

## 3. Hệ thống Buff của Active Pet & Rào chắn Học thuật

### 3.1. Công thức Buff theo Hệ & Độ hiếm ([`PetBuffService.cs`](../WordSoul.Application/Services/PetBuffService.cs))

- Hệ số nhân theo `PetRarity`: `Common = 1.0`, `Uncommon = 1.2`, `Rare = 1.4`, `Epic = 1.7`, `Legendary = 2.0`.
- Bảng buff theo `PetType` (nếu có `SecondaryType` khác tên buff, phần thưởng XP/Catch cộng dồn và cờ `HintShield` / `ReducePenalty` lấy phép OR):

| `PetType` | Tên Buff | Hiệu ứng cơ bản (chưa nhân `RarityMultiplier`) | Ánh xạ sang `PetContextSnapshotPolicy` |
|---|---|---|---|
| `Fire` | Blaze (`🔥`) | `+10% * mult` XP | `LEARNING_XP_MULTIPLIER` |
| `Water` | Torrent (`💧`) | `+5% * mult` CatchRate | `CATCH_RATE_BONUS` |
| `Electric` | Static (`⚡`) | `+8% * mult` CatchRate | `CATCH_RATE_BONUS` |
| `Grass` | Overgrow (`🌿`) | `+5% * mult` CatchRate | `CATCH_RATE_BONUS` |
| `Psychic` | Telepathy (`🔮`) | `HasHintShield = true` | `SESSION_HINT_SHIELD` |
| `Rock` | Sturdy (`🪨`) | `ReducePenalty = true` | `WRONG_ANSWER_PENALTY_SHIELD` |
| `Dragon` | Multiscale (`🐉`) | `+20% * mult` XP | `LEARNING_XP_MULTIPLIER` |
| `Fairy` | Pixilate (`✨`) | `+10% * mult` XP, `+5% * mult` CatchRate | Kết hợp cả 2 mã |
| Các hệ khác | Steadfast (`⭐`) | `+5% * mult` XP | `LEARNING_XP_MULTIPLIER` |

### 3.2. Governance & Clamp Giới hạn ([`LearningPetEffectBoundaryPolicy.cs`](../WordSoul.Application/Policies/LearningPetEffectBoundaryPolicy.cs) & [`PetEffectCatalogService.cs`](../WordSoul.Application/Services/PetEffectCatalogService.cs))

- Mọi buff học tập phải đi qua `ComposeAsync` cho module `"M03"` và bị clamp trong giới hạn an toàn:
  - `LEARNING_XP_MULTIPLIER` (`MULTIPLIER`): **`[1.0, 1.4]`** (ví dụ Dragon Legendary `1.0 + 0.20*2.0 = 1.40` nằm vừa trần; nếu vượt sẽ bị `WasCapped`).
  - `CATCH_RATE_BONUS` (`RATIO_DELTA`): **`[0.0, 0.2]`** (tối đa `+20%`).
  - `SESSION_HINT_SHIELD` (`COUNT`): **`[0, 1]`**.
  - `WRONG_ANSWER_PENALTY_SHIELD` (`COUNT`): **`[0, 1]`**.
- Hệ thống hỗ trợ **Release Versioning** và **Emergency Disable**: nếu release được pinned (`session.PetEffectPolicyVersion`) bị admin bật tắt khẩn cấp (`IsEmergencyDisabled = true`), lúc chốt phiên `ResolvePinnedLearningEffectsAsync` trả về danh sách rỗng để fallback về giá trị baseline (`XpMultiplier = 1`, `CatchBonus = 0`, `ReducePenalty = false`).

---

## 4. Kinh tế XP, Level Người chơi, Pet EXP & Tiến hóa

### 4.1. Thưởng Người chơi tại `CompleteSessionCoreAsync`

- **Base XP**:
  - `SessionType.Learning`: `XpRewardNewSession` (SystemConfig mặc định **`20`**)
  - `SessionType.Review`: `XpRewardReviewSession` (SystemConfig mặc định **`100`**)
- **XP thực nhận**: `xpEarned = (int)Math.Round(baseXp * (double)runtimeXpMultiplier)` (nếu bộ từ bị thu hồi `!rewardsAllowed`, ép `xpEarned = 0`).
- **AP (Activity/Achievement Points)**: Cố định **`apEarned = 0`** (đã đóng băng theo quyết định D-011 / CT-07).
- **Cấp độ người chơi (`PlayerLevel`)**: Theo [`RoomUnlockPolicy.CalculatePlayerLevel`](../WordSoul.Domain/Policies/RoomUnlockPolicy.cs#L10-L11): `1 + Math.Max(0, user.XP) / 100`.

### 4.2. Thưởng EXP & Lên cấp cho Active Pet

- Nếu người chơi có `activePet` (`rewardsAllowed && activePet != null`), cả phiên `Learning` và `Review` đều gọi `AwardPetExperienceAsync(userId, activePet.Id, experience: 100, "M03", "learning-session:{sessionId}:active-pet-xp")`.
- Ngưỡng lên cấp theo [`PetLevelPolicy.cs`](../WordSoul.Application/Policies/PetLevelPolicy.cs) (`MaximumLevel = 100`):
  - `ExperienceRequired(currentLevel, rarity) = Ceiling((100 + 25 * (currentLevel - 1)) * rarityMultiplier)`
  - `rarityMultiplier`: `Common = 1.00`, `Uncommon = 1.10`, `Rare = 1.25`, `Epic = 1.50`, `Legendary = 2.00`.
- **Tiến hóa tách riêng (`IsEvolved`)**: `AwardPetExperienceAsync` luôn đặt `UserPetIsEvolved = false`; tiến hóa thực hiện thủ công qua `EvolvePetAsync` ([UserOwnedPetService.cs](../WordSoul.Application/Services/UserOwnedPetService.cs#L665)) khi đạt `Pet.RequiredLevel` và tiêu hao vật phẩm `ItemType.Evolution` theo [`PetEvolutionPolicy.cs`](../WordSoul.Application/Policies/PetEvolutionPolicy.cs) (`Common = 1`, `Uncommon = 2`, `Rare = 3`, `Epic = 5`, `Legendary = 8`).

---

## 5. Nhiệm vụ Hàng ngày, Streak, Hint & Phản hồi Frontend

### 5.1. Daily Quests & Outbox Bất đồng bộ

- **Đồng bộ trong phiên (`Review`)**: Khi chấm Stage 0 (`InitialRecall` v2) hoặc hoàn thành từ (`Review` v1), gọi `IDailyQuestService.UpdateQuestProgressAsync(userId, QuestType.Accuracy, 1, accuracy)`: nếu `accuracy >= 0.8` ➔ `+1` tiến độ nhiệm vụ độ chính xác (`DailyQuestService.cs:370-373`).
- **Bất đồng bộ khi chốt phiên (`LearningSessionCompletedOutboxMessages`)**:
  - `CompleteSessionCoreAsync` ghi 1 thông điệp Outbox trong cùng transaction chốt phiên.
  - Background worker [`LearningSessionCompletionWorker`](../WordSoul.Infrastructure/BackgroundServices/LearningSessionCompletionWorker.cs) quét mỗi **30 giây** (lô 50 bản ghi, retry backoff `30s * 2^(n-1)` tối đa `3600s`) qua [`LearningSessionCompletionDeliveryService`](../WordSoul.Infrastructure/Services/LearningSessionCompletionDeliveryService.cs):
    1. Tăng tiến độ `QuestType.Learn` (nếu `Learning`) hoặc `QuestType.Review` (nếu `Review`) theo `OccurredAtUtc.Date`.
    2. Gọi `IGymLeaderService.CheckAndUnlockGymsAsync(userId)` để kiểm tra mở khóa phòng Gym mới (theo Level mới & số từ `Mastered`).

### 5.2. Chuỗi Ngày Học (`StreakDays`) & Hint Balance

- **Hint**: Client gọi `POST /api/users/me/hints/consume` (`UserService.ConsumeHintAsync`), trừ trực tiếp `user.HintBalance--` khi sử dụng nút Hint trên `AnswerScreen` (`50/50` loại 2 đáp án sai cho MCQ hoặc mở `HintText` cho điền từ/nghe).
- **Streak**: Tính động khi gọi `GET /api/users/me` (`UserService.GetUserByIdAsync` ➔ `GetLearningSessionDatesAsync` ➔ `CalculateStreak`).

### 5.3. Phản hồi Trực quan trên `wordsoul-app`

- **Trước & Trong phiên `Learning`**: `PokemonEncounterIntro` giới thiệu Pet xuất hiện; [`BuffBadge.tsx`](../../wordsoul-app/src/features/learningSession/components/BuffBadge.tsx) hiển thị buff active Pet; [`PetProgressBar.tsx`](../../wordsoul-app/src/features/learningSession/components/PetProgressBar.tsx) hiển thị sprite Pet, `%` tiến độ server-authoritative và màu `CatchRate` (`>= 70%` xanh ngọc, `40–69%` vàng đồng, `< 40%` đỏ).
- **Mốc tiến độ & Phản hồi trả lời**: Mốc **`25% / 50% / 75%`** trong `LearningSession.tsx`; `+XP` floaty và `comboCount` từ 2 trở lên trên `AnswerScreen.tsx`.
- **Phiên `Review` (`ReviewLayout.tsx`)**: Active Pet phản ứng theo chuỗi đúng/sai (`idle`, `happy`, `excited`, `sad`, `eating`), tung `1 / 2 / 3` trái Berry khi `streak >= 1 / 3 / 5` lúc người học bấm "Tiếp theo".
- **Tổng kết phiên (`PetScreen.tsx` + `petScreenSummary.ts`)**: Animation Pokeball (nếu bắt thành công) hoặc Pet bỏ chạy (`!isPetRewardGranted && !isPetAlreadyOwned`), hiển thị XP, trạng thái `already_owned` và nút đóng phiên.

---

## 6. Khoảng trống & Điểm mù Gamification Hiện tại (Cơ sở Phân tích Sâu)

1. **`SessionHintShield` (`PetType.Psychic` — Telepathy) mới chỉ là hiển thị UI**:
   - Dù `PetBuffService` đặt `HasHintShield = true`, `PetContextSnapshotPolicy` compose `SESSION_HINT_SHIELD = 1`, `LearningSessionDto.PetHintShield = true` và `BuffBadge` hiển thị `"1 gợi ý miễn phí mỗi phiên học"`, nhưng `UserService.ConsumeHintAsync` (`POST /api/users/me/hints/consume`) và `AnswerScreen` **không** kiểm tra cờ này nên vẫn trừ `HintBalance` của người dùng.
2. **Hai lỗi logic trong `CalculateStreak` & `GetLearningSessionDatesAsync`**:
   - [`UserRepository.GetLearningSessionDatesAsync`](../WordSoul.Infrastructure/Persistence/Repositories/UserRepository.cs#L96-L104) lấy `EndTime.Date` từ **mọi `LearningSession` bất kể `IsCompleted`**, trong khi `CreateSessionAsync` khởi tạo sẵn `EndTime = UtcNow + 1h` ➔ người dùng chỉ cần mở phiên rồi thoát vẫn được tính một ngày học.
   - [`UserService.CalculateStreak`](../WordSoul.Application/Services/UserService.cs#L353-L387) kiểm tra điều kiện bảo vệ ở dòng 367 (`today` hoặc `yesterday`), nhưng ngay sau đó gán `var current = today` ở dòng 371. Do đó, nếu hôm nay chưa học (chỉ mới học đến hôm qua), vòng `while` dừng ngay ở vòng 1 và trả về **`0`**. Ngoài ra phép so sánh đang chạy theo `DateTime.UtcNow.Date` thay vì UTC+7.
3. **Mất cân bằng phần thưởng XP giữa `Learning` và `Review`**:
   - Phiên `Learning` (v4/v5 yêu cầu tới 6 stages/từ + phát âm + thử thách) chỉ thưởng **`20` User XP**, trong khi phiên `Review` thưởng **`100` User XP** (gấp 5 lần) và cả hai đều cộng cố định **`100` Pet XP** không phụ thuộc số từ hoàn thành hay độ chính xác (`Accuracy`).
4. **Hạn hiệu lực Buff Snapshot (`PetEffectValidUntilUtc`) chưa được thực thi**:
   - `CreateSessionAsync` đặt `PetEffectValidUntilUtc = contextCreatedAtUtc.AddHours(1)`, nhưng [`ResolvePinnedLearningEffectsAsync`](../WordSoul.Application/Services/LearningSessionService.cs#L1181-L1203) không đối chiếu `UtcNow <= session.PetEffectValidUntilUtc` khi chấm sai hay chốt phiên. Đồng thời nếu khóa cứng `1 giờ`, người học quay lại hoàn thành phiên dở vào cuối ngày có nguy cơ mất trắng buff (cần nới TTL hợp lý trước khi bật kiểm tra).
5. **Chưa nối UI giải quyết Pet Trùng (`PetDuplicateClaim`) & Achievement tự động**:
   - Backend đã có endpoint `POST /api/pets/duplicate-claims/{claimId}/resolve` ([PetController.cs](../WordSoul.Api/Controllers/PetController.cs#L78)) và trả đầy đủ `PetDuplicateClaimId`, `PetDuplicatePolicyVersion`, `PetDuplicateActions` khi gặp Pet đã sở hữu, nhưng [`PetScreen.tsx`](../../wordsoul-app/src/features/learningSession/components/PetScreen.tsx) hiện mới chỉ hiển thị thông báo `"Bạn đã sở hữu sinh vật này."` mà chưa cho người dùng chọn ngay `STAR_PROGRESS / KEEP_VARIANT / GROWTH_MATERIAL`.
   - [`LearningSessionCompletionDeliveryService`](../WordSoul.Infrastructure/Services/LearningSessionCompletionDeliveryService.cs) hiện mới cập nhật `DailyQuest` (`Learn`/`Review`) và `CheckAndUnlockGymsAsync`; [`UserAchievementService.UpdateAchievementProgressAsync`](../WordSoul.Application/Services/UserAchievementService.cs#L75-L89) tự mở `BeginTransactionAsync` bên trong nên cần được nối ở một pha độc lập ngoài transaction của Quest (cả từ Outbox lẫn khi từ đạt `Mastered` ở SRS).

---

## 7. Phân tích Chiều sâu Tâm lý học Động lực & Đánh giá Hiện trạng

### 7.1. Khung Lý thuyết Nền tảng

Để gamification nuôi dưỡng thói quen học tập thay vì làm sai lệch mục tiêu nhận thức, thiết kế được soi chiếu qua 4 lý thuyết cốt lõi:

1. **Thuyết Tự quyết (*Self-Determination Theory — SDT*, Deci & Ryan, 2000)**: Động lực nội sinh bền vững hình thành khi đáp ứng 3 nhu cầu tâm lý — **Tự chủ (*Autonomy*)** (quyền tự lựa chọn hướng đi/phần thưởng), **Năng lực (*Competence*)** (thấy rõ tiến bộ nhờ nỗ lực thật), và **Gắn kết (*Relatedness*)**.
2. **Hiệu ứng Quá biện minh (*Overjustification Effect*, Lepper et al., 1973)**: Nếu phần thưởng ngoại sinh (XP, Pet) lệch pha với nỗ lực nhận thức (ví dụ việc dễ nhận thưởng gấp nhiều lần việc khó), người học dễ chuyển từ "học để nhớ" sang "cày để tối ưu điểm".
3. **Ác cảm Mất mát (*Loss Aversion*, Kahneman & Tversky, 1979)**: Tổn thất tâm lý khi mất thành quả sẵn có (đứt Streak, Pet bỏ chạy, mất buff đã hứa) mạnh gấp ~2 lần niềm vui khi nhận thưởng tương đương. Dùng chuẩn sẽ giữ chân người học; dính lỗi logic sẽ gây ức chế và rời bỏ app nhanh.
4. **Tỷ lệ Củng cố Biến thiên (*Variable Ratio Reinforcement*, Skinner) & *Peak-End Rule***: Thưởng ngẫu nhiên có kiểm soát (tỷ lệ gặp/bắt Pet hiếm) tạo hứng thú cao nhưng phải có cơ chế đệm (*Pity* / bù đắp công sức) để tránh **Bất lực Học được (*Learned Helplessness*)**; đồng thời khoảnh khắc chốt phiên là đỉnh cảm xúc (*Peak-End*) quyết định ấn tượng đọng lại của cả buổi học.

### 7.2. Các Điểm mạnh Đã Đạt chuẩn Khoa học

- **Rào chắn Học thuật & Governance**: Tách bạch tuyệt đối gamification khỏi `AcademicCorrect`/SM-2, áp trần cứng cho buff qua `LearningPetEffectBoundaryPolicy` (`LEARNING_XP_MULTIPLIER <= 1.4`, `CATCH_RATE_BONUS <= +0.2`) và hỗ trợ `IsEmergencyDisabled` — chống tình trạng buff quá đà làm loãng mục tiêu học tập.
- **Pity theo Tiến trình (`RarityMultiplier`: `1x` ➔ `50x`)**: Thưởng xác suất gặp Pet hiếm tăng dần theo `TotalCompletedSession` giúp người học thấy công bằng giữa tích lũy dài hạn và vận may.
- **Quyền Tự chủ khi Nhận Pet Trùng (`Autonomy`)**: Thiết kế 3 hướng xử lý `STAR_PROGRESS / KEEP_VARIANT / GROWTH_MATERIAL` tôn trọng chiến lược chơi của từng người dùng thay vì ép một phần thưởng cứng.
- **Phản hồi Vi mô (*Micro-feedback*)**: Mốc `25% / 50% / 75%`, `comboCount >= 2` và tương tác Pet tung Berry theo chuỗi trong phiên `Review` duy trì trạng thái dòng chảy (*Flow State*).

### 7.3. Tổng hợp 5 Rủi ro Tâm lý học Cần Khắc phục

| Điểm mù hiện tại | Hệ quả tâm lý học | Ưu tiên |
|---|---|---|
| **1. Lỗi logic `CalculateStreak` & `GetLearningSessionDatesAsync`** | **Phá vỡ niềm tin & *Loss Aversion* tiêu cực:** Học chăm đến hôm qua nhưng sáng nay mở app thấy `StreakDays = 0` (do bắt đầu đếm từ `today` UTC thay vì `yesterday` / `UTC+7`), trong khi mở phiên bỏ dở vẫn được tính ngày (`!IsCompleted`). | **Rất cao (Bắt buộc)** |
| **2. `SessionHintShield` (`Psychic`) chỉ dừng ở hiển thị UI** | **Lời hứa bị phá vỡ (*Broken Contract*):** `BuffBadge` cam kết `"1 gợi ý miễn phí mỗi phiên học"` nhưng bấm Hint vẫn trừ `HintBalance` (và còn bị khóa nút nếu `hintBalance == 0`). | **Rất cao (Bắt buộc)** |
| **3. Mất cân bằng XP giữa `Learning` (`20`) và `Review` (`100`)** | **Lệch pha Nỗ lực – Phần thưởng (*Overjustification*):** Phiên `Learning` (v5 có 6 stages, gồm Listening & Speaking) tốn sức hơn hẳn `Review` (3 stages) nhưng nhận base XP bằng `1/5`; Active Pet XP cũng cộng phẳng `100` không phụ thuộc độ chính xác hay số từ. | **Cao** |
| **4. Vòng lặp thưởng cuối phiên bị đứt (`PetDuplicateClaim` & Achievement)** | **Sụt đỉnh cảm xúc (*Peak-End Rule*):** Khoảnh khắc kết phiên có `PetDuplicateClaim` nhưng `PetScreen.tsx` chưa cho phân giải tại chỗ, còn Achievement chưa tự mở khóa sau phiên/Mastered. | **Trung bình – Cao** |
| **5. Rủi ro bất lực khi trượt roll Pet hiếm (`Legendary = 20%`, `Epic = 40%`)** | ***Learned Helplessness*:** Hoàn thành phiên học dài 100% vẫn trượt roll `80%` khiến Pet `Legendary` bỏ chạy mà không có bất kỳ tài nguyên bù đắp nào. | **Trung bình** |

---

## 8. Lộ trình Nâng cấp Gamification 2 Giai đoạn (Đã Hiệu chỉnh Kiến trúc)

### Giai đoạn 1: Vá lỗi Niềm tin & Cân bằng Kinh tế (Đã hoàn thành ✅)

1. **Sửa triệt để `StreakDays` & Đồng bộ Múi giờ `UTC+7`:**
   - [`UserRepository.GetLearningSessionDatesAsync`](../WordSoul.Infrastructure/Persistence/Repositories/UserRepository.cs) lọc bắt buộc `s.IsCompleted` và trả timestamp `s.EndTime` UTC thay vì cắt `.Date` trên SQL UTC.
   - [`UserService.ComputeStreakStatus`](../WordSoul.Application/Services/UserService.cs) chuẩn hóa qua `VietnamTimeHelper` (`UTC+7`), bắt đầu đếm từ `yesterday` nếu hôm nay chưa hoàn thành phiên nào và trả cờ `IsStreakAtRiskToday` trên `UserDetailDto` để `ProfilePage.tsx` hiển thị nhắc nhở duy trì chuỗi.
   - *Lưu ý hợp đồng UTC với `DailyQuestService`*: `DailyQuestService` giữ nguyên mốc ngày UTC (`OccurredAtUtc.Date`) để bảo toàn hợp đồng idempotency M03/M07 (`CompletionDelivery_RollbackReplayAndUtcEventDayArePreserved`).
2. **Thực thi thật `SessionHintShield` & Điều chỉnh hạn `PetEffectValidUntilUtc`:**
   - Bổ sung cột `LearningSession.PetHintShieldConsumed` và endpoint `POST /api/learning-sessions/{sessionId}/hints/consume` (`LearningSessionService.ConsumeSessionHintAsync`): ưu tiên tiêu thụ lá chắn `PetHintShield` tối đa `1` lần/phiên (không trừ `HintBalance`), tự fallback sang `HintBalance` khi đã dùng hoặc snapshot hết hạn; FE `AnswerScreen.tsx` & `BuffBadge.tsx` mở khóa nút Gợi ý ngay cả khi `hintBalance == 0`.
   - Nới `PetEffectValidUntilUtc` từ `+1 giờ` lên **`+24 giờ`** trong `CreateSessionAsync` và bắt buộc kiểm tra `IsPinnedPetEffectsExpired` tại `ResolvePinnedLearningEffectsAsync`, `CompleteSessionCoreAsync` và `PersistAnswerOutcomeAsync` (hết hạn tự động đưa XP/CatchBonus/ReducePenalty về baseline thay vì fallback `session.Pet*`).
3. **Tái cân bằng Công thức User XP & Pet EXP:**
   - Nâng cấu hình `XpRewardNewSession` trong `WordSoulDbContext` (và fallback trong `LearningSessionService`) từ `20` lên **`70 XP`** (giữ `XpRewardReviewSession = 100`).
   - Nâng cấp `AwardPetExperienceAsync` từ hằng số `100` sang `LearningSessionService.CalculateSessionPetExperience` theo `Accuracy` các câu không phải `BonusChallenge` và hệ số quy mô số từ `Math.Clamp(wordCount / 5.0, 0.5, 1.5)` trong biên `[25, 150]` Pet XP.
4. **Khép kín Vòng lặp Thưởng Cuối phiên (`PetDuplicateClaim` & Achievements):**
   - Nối `resolvePetDuplicateClaim` (`POST /api/pets/duplicate-claims/{claimId}/resolve`) và giao diện chọn trực tiếp `STAR_PROGRESS / KEEP_VARIANT / GROWTH_MATERIAL` trong [`PetScreen.tsx`](../../wordsoul-app/src/features/learningSession/components/PetScreen.tsx) kèm `crypto.randomUUID()` chống gửi trùng.
   - Mở rộng Outbox (`IsNewPetCaught`, `IsVocabularySetNewlyCompleted`, `AchievementDispatchedAtUtc`), bổ sung hỗ trợ `_uow.HasActiveTransaction` cho [`UserAchievementService.UpdateAchievementProgressAsync`](../WordSoul.Application/Services/UserAchievementService.cs), kết nối `LearningSessionCompletionDeliveryService` (`CatchedPets`, `CompletedSet` ở pha độc lập ngoài transaction Quest) và `SRSService.UpdateAfterReviewAsync` (`MasterWords` khi lần đầu đạt `Mastered`).

### Giai đoạn 2: Chiều sâu Tâm lý học Dài hạn (Đã hoàn thành ✅ — `LRN-119`)

1. **Giảm xóc khi Pet Bỏ chạy (*Effort Compensation* & *Per-Pet Pity Catch*)**:
   - [`PetEffortCompensationPolicy`](../WordSoul.Application/Policies/PetEffortCompensationPolicy.cs) (`m06-effort-pity-1.0`) + [`UserOwnedPetService.GrantEffortCompensationAsync`](../WordSoul.Application/Services/UserOwnedPetService.cs): khi phiên `Learning` kết thúc với `NOT_GRANTED`, tự động thưởng `GrowthMaterial` theo độ hiếm (`Common=5`, `Uncommon=8`, `Rare=12`, `Epic=15`, `Legendary=20`), hạch toán vào `PetGrowthMaterialLedgerEntry` (cộng chung trần `1000/ngày` với Duplicate Claim) và tính `+10%` mỗi lần trượt liên tiếp theo `(UserId, PetId)` (trần `+50%` trên `LearningSession.PityCatchBonus`), hiển thị trực tiếp trên [`PetScreen.tsx`](../../wordsoul-app/src/features/learningSession/components/PetScreen.tsx).
2. **Cơ chế *Streak Freeze* (Đóng băng Chuỗi `UTC+7`)**:
   - Bổ sung `User.StreakFreezeCount` (tối đa `MaxStreakFreezes = 2`), bảng `UserStreakFreezeHistories` (`(UserId, FrozenVietnamDate)` unique) và cấu hình `StreakFreezeCostGrowthMaterial = 30`.
   - `UserService.GetUserByIdAsync` tự động tiêu thụ `1` lá chắn nếu lỡ duy nhất ngày hôm qua (`UTC+7`) để bảo toàn `StreakDays` (`WasStreakProtectedYesterday`), và `POST /api/users/me/streak-freeze/purchase` cho phép đổi `30 GrowthMaterial` lấy `1` lá chắn ngay trên [`ProfilePage.tsx`](../../wordsoul-app/src/features/userProfile/ProfilePage.tsx).
3. **Dịch chuyển sang Động lực Nội sinh (*Mastery Feedback*) & Hàng đợi Ôn tập**:
   - Đưa `averageEstimatedRetrievability` (`FSRS R(t)`) lên vị trí nổi bật trong [`SrsStatsDashboard.tsx`](../../wordsoul-app/src/shared/components/UserDashboard/SrsStatsDashboard.tsx), đồng thời nối `GET /api/users/me/due-vocabularies` (`VocabularyDueDto` kèm `Meaning`, `MemoryState`) vào [`ReviewBox.tsx`](../../wordsoul-app/src/shared/components/UserDashboard/ReviewBox.tsx) để người học xem trước danh sách từ ưu tiên sắp quên và bắt đầu ôn ngay.

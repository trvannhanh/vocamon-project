using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using WordSoul.Application.Common;
using WordSoul.Application.DTOs.Battle;
using WordSoul.Application.DTOs.Pet;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Domain.Entities;
using WordSoul.Domain.Enums;
using WordSoul.Domain.Policies;

namespace WordSoul.Infrastructure.Persistence
{
    /// <summary>
    /// Triển khai IArenaBattleService – xử lý toàn bộ state machine Battle real-time.
    /// PvE: bot giả lập tự động submit câu trả lời dựa trên BotAccuracy + BotAvgResponseMs.
    /// </summary>
    public class ArenaBattleService : IArenaBattleService
    {
        private readonly WordSoulDbContext _db;
        private readonly ILogger<ArenaBattleService> _logger;
        private readonly IMemoryCache _cache;
        private readonly IPetCombatAssetVerifier _petCombatAssetVerifier;
        private readonly IPetEffectCatalogService _petEffectCatalogService;
        private readonly ICombatRulesetCatalogService _combatRulesets;
        private readonly IRoomUnlockEvaluator _roomUnlockEvaluator;
        private readonly IRoomUnlockService _roomUnlockService;
        private readonly ITimeProvider _timeProvider;
        private static readonly Random _rng = new();

        public ArenaBattleService(
            WordSoulDbContext db,
            ILogger<ArenaBattleService> logger,
            IMemoryCache cache,
            IPetCombatAssetVerifier petCombatAssetVerifier,
            IPetEffectCatalogService petEffectCatalogService,
            ICombatRulesetCatalogService combatRulesets,
            IRoomUnlockEvaluator roomUnlockEvaluator,
            IRoomUnlockService roomUnlockService,
            ITimeProvider timeProvider)
        {
            _db = db;
            _logger = logger;
            _cache = cache;
            _petCombatAssetVerifier = petCombatAssetVerifier;
            _petEffectCatalogService = petEffectCatalogService;
            _combatRulesets = combatRulesets;
            _roomUnlockEvaluator = roomUnlockEvaluator;
            _roomUnlockService = roomUnlockService;
            _timeProvider = timeProvider;
        }

        // ═══════════════════════════════════════════════════════════
        // CREATE SESSION (gọi từ REST API)
        // ═══════════════════════════════════════════════════════════

        public async Task<int> CreateSessionAsync(
            StartArenaBattleRequestDto dto, int userId, CancellationToken ct = default)
        {
            await EnsurePveStartAllowedAsync(userId, dto.GymLeaderId, ct);
            var verifiedFormation = await ResolveOwnedFormationAsync(
                userId, dto.SelectedPetIds, BattleType.GymBattle, ct);
            var ownedPets = verifiedFormation.Units;

            // 3. Authorize from current source data; a stale persisted unlock row is never trusted.
            var unlockEvaluation = await _roomUnlockEvaluator
                .EvaluateAsync(userId, dto.GymLeaderId, ct)
                ?? throw new KeyNotFoundException($"Gym {dto.GymLeaderId} không tồn tại.");
            if (!unlockEvaluation.IsUnlocked)
                throw new RoomLockedException(unlockEvaluation);
            await _roomUnlockService.RecordEligibleAsync(
                userId, dto.GymLeaderId, RoomUnlockTriggerSources.ProgressionReconciliation, ct);

            // 4. Load Gym + GymLeaderPets
            var gym = await _db.GymLeaders
                .Include(gl => gl.GymLeaderPets).ThenInclude(gp => gp.Pet)
                .FirstOrDefaultAsync(gl => gl.Id == dto.GymLeaderId, ct)
                ?? throw new KeyNotFoundException($"Gym {dto.GymLeaderId} không tồn tại.");

            if (gym.GymLeaderPets.Count != 3 ||
                gym.GymLeaderPets.Any(x => x.Pet is null || !x.Pet.IsActive))
                throw new InvalidOperationException("Gym Leader chưa có đủ 3 Pokémon trong hệ thống.");

            // 5. Chọn câu hỏi
            var ruleset = await _combatRulesets.GetActiveSnapshotAsync(ct);
            var requiredRoundCount = ruleset.GetRoundCount(BattleType.GymBattle);
            var vocabs = await SelectBattleVocabsAsync(userId, gym, requiredRoundCount, ct);
            if (vocabs.Count != requiredRoundCount)
                throw new InvalidOperationException($"A PvE match requires exactly {requiredRoundCount} eligible vocabulary questions.");

            // 6. Tạo BattleSession cùng pet snapshot tại ranh giới chọn đội hình.
            var snapshottedAtUtc = _timeProvider.UtcNow;
            var effectSnapshot = verifiedFormation.EffectComposition!;
            var petStates = ownedPets.Select((pet, index) =>
                    CreateOwnedPetState(pet, 1, index, snapshottedAtUtc, verifiedFormation, BattleType.GymBattle))
                .Concat(gym.GymLeaderPets.OrderBy(p => p.SlotIndex).Select((pet, index) =>
                    CreateGymPetState(pet, index, snapshottedAtUtc, effectSnapshot)))
                .ToList();
            var session = new BattleSession
            {
                ChallengerUserId = userId,
                GymLeaderId = gym.Id,
                Type = BattleType.GymBattle,
                TotalQuestions = vocabs.Count,
                ChallengerPetIds = JsonSerializer.Serialize(ownedPets.Select(p => p.OwnershipId).ToList()),
                ChallengerFormationDigest = ComputeFormationDigest(BattleType.GymBattle, ownedPets),
                FormationPolicyVersion = BattleFormationPolicy.Version,
                OpponentPetIds = JsonSerializer.Serialize(gym.GymLeaderPets.OrderBy(p => p.SlotIndex).Select(p => p.Id).ToList()),
                PetStates = petStates,
                Rounds = vocabs.Select((vocabulary, index) => new BattleRound
                {
                    RoundIndex = index,
                    VocabularyId = vocabulary.Id,
                    StartedAt = snapshottedAtUtc
                    }).ToList()
            };
            session.PinRuleset(ruleset);
            session.PinFormationSnapshot(CreateFormationSnapshot(session.Type, snapshottedAtUtc, petStates));
            session.InitializeLifecycle(snapshottedAtUtc, BattleStatus.InProgress);

            _db.BattleSessions.Add(session);
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                _db.ChangeTracker.Clear();
                var winner = await FindActivePveMatchAsync(userId, ct);
                if (winner is not null)
                    throw new ActiveMatchExistsException(
                        winner.Id, MatchVocabulary.ToLifecycleCode(winner.Status));
                throw;
            }

            _logger.LogInformation("ArenaBattle session {S} created for user {U} vs gym {G}", session.Id, userId, gym.Id);
            return session.Id;
        }

        // ═══════════════════════════════════════════════════════════
        // START PVE BATTLE (called from the REST boundary)
        // ═══════════════════════════════════════════════════════════

        public async Task<BattleStartedDto?> StartBattleAsync(
            int sessionId, int userId, CancellationToken ct = default)
        {
            var session = await _db.BattleSessions
                .Include(s => s.GymLeader).ThenInclude(gl => gl!.GymLeaderPets).ThenInclude(p => p.Pet)
                .Include(s => s.Rounds.OrderBy(r => r.RoundIndex))
                .FirstOrDefaultAsync(s => s.Id == sessionId && s.ChallengerUserId == userId, ct);

            if (session == null) return null;
            if (await ExpireAndPersistIfDueAsync(session, ct))
                throw Finalized(session);
            if (MatchLifecycleStateMachine.IsTerminal(session.Status))
                throw Finalized(session);
            if (session.Status != BattleStatus.InProgress) return null;

            var existingStates = await _db.BattlePetStates
                .Where(bps => bps.BattleSessionId == sessionId)
                .ToListAsync(ct);
            EnsureCompleteFormationSnapshot(session, existingStates);

            var petStates = existingStates;
            var ruleset = session.ReadVerifiedRuleset();

            var firstRound = session.Rounds.First();
            if (!firstRound.ActivatedAtUtc.HasValue)
            {
                firstRound.ActivatedAtUtc = _timeProvider.UtcNow;
                await _db.SaveChangesAsync(ct);
            }
            var firstVocab = await _db.Vocabularies.FindAsync([firstRound.VocabularyId], ct);

            return new BattleStartedDto
            {
                BattleSessionId = sessionId,
                TotalRounds = session.TotalQuestions,
                P1Pets = petStates.Where(p => p.PlayerIndex == 1).OrderBy(p => p.SlotIndex)
                    .Select(pet => MapPetState(pet, session.Type)).ToList(),
                P2Pets = petStates.Where(p => p.PlayerIndex == 2).OrderBy(p => p.SlotIndex)
                    .Select(pet => MapPetState(pet, session.Type)).ToList(),
                FirstQuestion = BuildRoundQuestion(firstRound, firstVocab!,
                    await _db.Vocabularies.AsNoTracking()
                        .Where(v => v.CEFRLevel == firstVocab!.CEFRLevel)
                        .ToListAsync(ct),
                    ruleset),
                Opponent = new OpponentInfoDto
                {
                    Name = session.GymLeader!.Name,
                    AvatarUrl = session.GymLeader.AvatarUrl,
                    IsBot = true
                },
                RulesetVersion = session.RulesetVersion,
                RulesetDigest = session.RulesetDigest,
                ChallengerFormationDigest = session.ChallengerFormationDigest ?? string.Empty,
                OpponentFormationDigest = session.OpponentFormationDigest,
                FormationPolicyVersion = session.FormationPolicyVersion ?? string.Empty
            };
        }

        // ═══════════════════════════════════════════════════════════
        // SUBMIT ANSWER
        // ═══════════════════════════════════════════════════════════

        public async Task<SubmitAnswerResultWrapper?> SubmitAnswerAsync(
            SubmitRoundAnswerDto dto, int userId, CancellationToken ct = default)
        {
            var session = await _db.BattleSessions
                .Include(s => s.GymLeader).ThenInclude(gl => gl!.GymLeaderPets)
                .Include(s => s.Rounds.OrderBy(r => r.RoundIndex))
                .FirstOrDefaultAsync(s => s.Id == dto.BattleSessionId && s.ChallengerUserId == userId, ct);

            if (session == null) return null;
            if (await ExpireAndPersistIfDueAsync(session, ct))
                throw Finalized(session);
            if (MatchLifecycleStateMachine.IsTerminal(session.Status))
                throw Finalized(session);
            if (session.Status != BattleStatus.InProgress) return null;

            var round = session.Rounds.FirstOrDefault(r => r.RoundIndex == dto.RoundIndex);
            if (round == null || round.ResolvedAt.HasValue || dto.RoundIndex != session.CurrentRound) return null;

            var vocab = await _db.Vocabularies.FindAsync([round.VocabularyId], ct)
                ?? throw new KeyNotFoundException("Vocab không tồn tại.");

            string correctAnswer = vocab.Meaning ?? "";
            var ruleset = session.ReadVerifiedRuleset();

            // 1. Chấm điểm P1
            var resolvedAtUtc = _timeProvider.UtcNow;
            var p1ElapsedMs = GetAuthoritativeElapsedMs(round, resolvedAtUtc);
            var answerMatches = string.Equals(
                dto.Answer.Trim(), correctAnswer.Trim(), StringComparison.OrdinalIgnoreCase);
            var p1Attack = CombatCalculator.CalculateAttack(
                ruleset,
                answerMatches,
                p1ElapsedMs,
                GetNextComboCount(session.Rounds, dto.RoundIndex, playerIndex: 1, answerMatches),
                CombatCalculator.IsCritical(ruleset, Random.Shared.NextDouble()));
            bool p1Correct = p1Attack.IsCorrect;
            int p1Score = p1Attack.Score;

            // PvE is asymmetric: correct attacks the boss; wrong/timeout triggers its counterattack.
            bool botCorrect = false;
            int botMs = 0;
            int p2Score = p1Correct ? 0 : ruleset.BossCounterAttack;
            int baseDamage = p1Correct ? p1Attack.Damage : ruleset.BossCounterAttack;
            int damagedPlayer = p1Correct ? 2 : 1;

            // Load pet states up front for type effectiveness
            var petStates = await _db.BattlePetStates
                .Where(bps => bps.BattleSessionId == dto.BattleSessionId)
                .ToListAsync(ct);

            double typeMultiplier = 1.0;
            string? typeEffectivenessText = null;
            int damage = baseDamage;

            if (baseDamage > 0 && damagedPlayer > 0)
            {
                int attackerPlayerIndex = damagedPlayer == 1 ? 2 : 1;
                var attackerPet = petStates.Where(p => p.PlayerIndex == attackerPlayerIndex && !p.IsFainted).OrderBy(p => p.SlotIndex).FirstOrDefault();
                var defenderPet = petStates.Where(p => p.PlayerIndex == damagedPlayer && !p.IsFainted).OrderBy(p => p.SlotIndex).FirstOrDefault();

                if (attackerPet != null && defenderPet != null)
                {
                    typeMultiplier = WordSoul.Domain.DomainServices.TypeEffectivenessCalculator.Calculate(
                        attackerPet.PetType, defenderPet.PetType, defenderPet.SecondaryPetType);

                    if (typeMultiplier != 1.0)
                    {
                        typeEffectivenessText = WordSoul.Domain.DomainServices.TypeEffectivenessCalculator.GetEffectivenessText(typeMultiplier);
                    }

                    var attackerEffects = await ResolveBattleEffectsAtConsumptionAsync(attackerPet, session.Type, ct);
                    var defenderEffects = await ResolveBattleEffectsAtConsumptionAsync(defenderPet, session.Type, ct);
                    damage = BattlePetEffectBoundaryPolicy.ApplyDamage(
                        baseDamage, typeMultiplier, attackerEffects, defenderEffects, session.Type);
                }

                ApplyDamage(petStates, damagedPlayer, damage);
            }

            // 4. Cập nhật round
            round.P1Score = p1Score;
            round.P1Answer = dto.Answer;
            round.P1Correct = p1Correct;
            round.P1AnswerMs = p1ElapsedMs;
            round.P2Score = p2Score;
            round.P2Answer = p1Correct ? null : "BOSS_COUNTER";
            round.P2Correct = botCorrect;
            round.P2AnswerMs = botMs;
            round.DamageDealt = damage;
            round.DamagedPlayer = damagedPlayer;
            round.TypeMultiplier = typeMultiplier;
            round.P1ComboCount = p1Attack.ComboCount;
            round.P1Critical = p1Attack.IsCritical;
            round.P1SpeedMultiplier = p1Attack.SpeedMultiplier;
            round.ResolvedAt = resolvedAtUtc;

            // 5. Tính điểm session

            // 6. Cập nhật session scores
            if (p1Correct) session.ChallengerCorrect++;
            if (botCorrect) session.OpponentCorrect++;
            session.ChallengerTotalScore += p1Score;
            session.OpponentTotalScore += p2Score;
            session.CurrentRound = dto.RoundIndex + 1;

            // 7. Kiểm tra kết thúc
            bool allP1Fainted = petStates.Where(p => p.PlayerIndex == 1).All(p => p.IsFainted);
            bool allP2Fainted = petStates.Where(p => p.PlayerIndex == 2).All(p => p.IsFainted);

            BattleEndedDto? battleEnded = null;
            RoundQuestionDto? nextQuestion = null;

            // Chế độ sinh tồn 100%: Chỉ kết thúc khi 1 trong 2 bên chết hết sạch Pet (hoặc lỡ hết câu hỏi dữ trữ)
            bool noMoreQuestions = dto.RoundIndex >= session.TotalQuestions - 1;
            if (allP1Fainted || allP2Fainted || noMoreQuestions)
            {
                // Xác định người thắng
                bool p1Won = allP2Fainted && !allP1Fainted;
                session.ChallengerWon = p1Won;
                var outcomeAtUtc = _timeProvider.UtcNow;
                session.TransitionTo(p1Won ? BattleStatus.Victory : BattleStatus.Defeat, outcomeAtUtc);
                var retryDecision = session.RecordRetryOutcome(
                    p1Won ? BattleRetryOutcomes.Victory : BattleRetryOutcomes.Defeat,
                    outcomeAtUtc);

                var gym = session.GymLeader!;
                var gymProgress = await GetOrCreateGymProgressAsync(userId, gym.Id, ct);
                gymProgress.TotalAttempts++;
                gymProgress.RecordBattleOutcome(retryDecision);
                int roundsPlayed = dto.RoundIndex + 1;
                int scoreP = roundsPlayed == 0 ? 0
                    : (int)Math.Round((double)session.ChallengerCorrect / roundsPlayed * 100);
                PveRoomVictoryRecord? victoryRecord = null;

                if (p1Won)
                {
                    var playerPets = petStates.Where(pet => pet.PlayerIndex == 1).ToList();
                    var progressDecision = PveRoomProgressPolicy.EvaluateVictory(
                        scoreP,
                        playerPets.Sum(pet => pet.CurrentHp),
                        playerPets.Sum(pet => pet.MaxHp));
                    Guid? firstClearEventId = gymProgress.HasCleared
                        ? null
                        : Guid.NewGuid();
                    victoryRecord = gymProgress.RecordVictory(
                        progressDecision, outcomeAtUtc, firstClearEventId);

                    if (victoryRecord.IsFirstClear)
                    {
                        var payloadJson = JsonSerializer.Serialize(new
                        {
                            eventId = victoryRecord.FirstClearEventId,
                            userId,
                            roomId = gym.Id,
                            battleSessionId = session.Id,
                            occurredAtUtc = outcomeAtUtc,
                            scorePercent = victoryRecord.HighScore,
                            starRating = victoryRecord.BestStarRating,
                            policyVersion = victoryRecord.PolicyVersion,
                            rewardDisposition = victoryRecord.RewardDisposition
                        });
                        _db.PveRoomFirstClearedOutboxMessages.Add(
                            PveRoomFirstClearedOutboxMessage.Create(
                                victoryRecord.FirstClearEventId!.Value,
                                userId,
                                gym.Id,
                                session.Id,
                                outcomeAtUtc,
                                victoryRecord.HighScore,
                                victoryRecord.BestStarRating,
                                victoryRecord.PolicyVersion,
                                victoryRecord.RewardDisposition,
                                payloadJson));
                    }
                }

                battleEnded = new BattleEndedDto
                {
                    BattleSessionId = session.Id,
                    P1Won = p1Won,
                    RulesetVersion = session.RulesetVersion,
                    RulesetDigest = session.RulesetDigest,
                    P1TotalScore = session.ChallengerTotalScore,
                    P2TotalScore = session.OpponentTotalScore,
                    P1CorrectCount = session.ChallengerCorrect,
                    P2CorrectCount = session.OpponentCorrect,
                    TotalRounds = dto.RoundIndex + 1,
                    // M08 owns progress signals, not XP/items/achievement assets.
                    XpEarned = 0,
                    BadgeEarned = false,
                    RetryOutcomeCode = retryDecision.OutcomeCode,
                    RetryAvailableAtUtc = retryDecision.AvailableAtUtc,
                    RetryPolicyVersion = retryDecision.PolicyVersion,
                    IsFirstClear = victoryRecord?.IsFirstClear ?? false,
                    FirstClearEventId = victoryRecord?.FirstClearEventId,
                    FirstClearedAtUtc = victoryRecord?.FirstClearedAtUtc,
                    HighScore = victoryRecord?.HighScore,
                    BestStarRating = victoryRecord?.BestStarRating,
                    TotalClearsCount = victoryRecord?.TotalClearsCount,
                    FirstClearRewardDisposition = victoryRecord?.RewardDisposition,
                    RoomProgressPolicyVersion = victoryRecord?.PolicyVersion
                };
            }
            else
            {
                // Tạo câu hỏi tiếp theo
                var nextRound = session.Rounds.ElementAtOrDefault(dto.RoundIndex + 1);
                if (nextRound != null)
                {
                    var nextVocab = await _db.Vocabularies.FindAsync([nextRound.VocabularyId], ct);
                    var allVocabs = await _db.Vocabularies.AsNoTracking()
                        .Where(v => v.CEFRLevel == nextVocab!.CEFRLevel)
                        .ToListAsync(ct);
                    nextRound.ActivatedAtUtc = resolvedAtUtc.AddMilliseconds(ruleset.RoundTransitionDelayMs);
                    nextQuestion = BuildRoundQuestion(nextRound, nextVocab!, allVocabs, ruleset);
                }
            }

            await _db.SaveChangesAsync(ct);

            if (battleEnded?.P1Won == true)
            {
                var unlockResults = await _roomUnlockService.ReconcileEligibleAsync(
                    userId, RoomUnlockTriggerSources.PveVictory, ct);
                battleEnded.UnlockedRooms = unlockResults
                    .Where(result => result.Status == "NEWLY_UNLOCKED" && result.EventId.HasValue && result.UnlockedAtUtc.HasValue)
                    .Select(result => new RoomUnlockSignalDto
                    {
                        RoomId = result.RoomId,
                        EventId = result.EventId!.Value,
                        UnlockedAtUtc = result.UnlockedAtUtc!.Value
                    })
                    .ToList();
            }

            // Build round result
            var roundResult = new RoundResultDto
            {
                RoundIndex = dto.RoundIndex,
                VocabularyId = vocab.Id,
                CorrectAnswer = correctAnswer,
                P1Score = p1Score,
                P2Score = p2Score,
                P1Correct = p1Correct,
                P2Correct = botCorrect,
                P1AnswerMs = p1ElapsedMs,
                P2AnswerMs = botMs,
                P1Answer = dto.Answer,
                P2Answer = p1Correct ? null : "BOSS_COUNTER",
                DamageDealt = damage,
                DamagedPlayer = damagedPlayer,
                TypeMultiplier = typeMultiplier,
                TypeEffectivenessText = typeEffectivenessText,
                P1ComboCount = p1Attack.ComboCount,
                P1Critical = p1Attack.IsCritical,
                P1SpeedMultiplier = p1Attack.SpeedMultiplier,
                CombatRulesVersion = ruleset.DamageFormulaVersion,
                RulesetVersion = session.RulesetVersion,
                RulesetDigest = session.RulesetDigest,
                P1Pets = petStates.Where(p => p.PlayerIndex == 1).OrderBy(p => p.SlotIndex)
                    .Select(pet => MapPetState(pet, session.Type)).ToList(),
                P2Pets = petStates.Where(p => p.PlayerIndex == 2).OrderBy(p => p.SlotIndex)
                    .Select(pet => MapPetState(pet, session.Type)).ToList(),
                P1TotalScore = session.ChallengerTotalScore,
                P2TotalScore = session.OpponentTotalScore
            };

            return new SubmitAnswerResultWrapper
            {
                RoundResult = roundResult,
                NextQuestion = nextQuestion,
                BattleEnded = battleEnded
            };
        }

        // ═══════════════════════════════════════════════════════════
        // PRIVATE HELPERS
        // ═══════════════════════════════════════════════════════════

        private static int GetAuthoritativeElapsedMs(BattleRound round, DateTime receivedAtUtc)
        {
            if (!round.ActivatedAtUtc.HasValue)
                throw new InvalidOperationException("The battle round has not been activated by the server.");

            var elapsed = receivedAtUtc - round.ActivatedAtUtc.Value;
            if (elapsed <= TimeSpan.Zero) return 0;
            return elapsed.TotalMilliseconds >= int.MaxValue
                ? int.MaxValue
                : (int)Math.Ceiling(elapsed.TotalMilliseconds);
        }

        private static int GetNextComboCount(
            IEnumerable<BattleRound> rounds,
            int currentRoundIndex,
            int playerIndex,
            bool answerMatches)
        {
            if (!answerMatches) return 0;
            var priorCorrect = rounds
                .Where(candidate => candidate.RoundIndex < currentRoundIndex && candidate.ResolvedAt.HasValue)
                .OrderByDescending(candidate => candidate.RoundIndex)
                .TakeWhile(candidate => playerIndex == 1 ? candidate.P1Correct : candidate.P2Correct)
                .Count();
            return priorCorrect + 1;
        }

        private static void EnsureCompleteFormationSnapshot(
            BattleSession session,
            IReadOnlyCollection<BattlePetState> states)
        {
            BattleFormationSnapshot snapshot;
            try
            {
                snapshot = session.ReadVerifiedFormationSnapshot();
            }
            catch (InvalidOperationException exception)
            {
                throw new FormationSnapshotCorruptedException(exception);
            }
            var hasCompleteSlots = states.Count == 6 &&
                states.GroupBy(x => x.PlayerIndex).All(group =>
                    group.Key is 1 or 2 &&
                    group.Select(x => x.SlotIndex).Order().SequenceEqual([0, 1, 2])) &&
                states.All(state =>
                    state.PetIdSnapshot.HasValue &&
                    state.LevelSnapshot.HasValue &&
                    state.BaseMaxHpSnapshot > 0 &&
                    state.AttackPowerSnapshot > 0 &&
                    state.SnapshotPolicyVersion == PetContextSnapshotPolicy.Version &&
                    state.StatPolicyVersion == PetCombatStatPolicy.Version &&
                    state.PetEffectBoundaryPolicyVersion == BattlePetEffectBoundaryPolicy.ContractVersion &&
                    !string.IsNullOrWhiteSpace(state.PetEffectPolicyVersion) &&
                    !string.IsNullOrWhiteSpace(state.PetEffectCompositionVersion) &&
                    !string.IsNullOrWhiteSpace(state.PetEffectSnapshotJson) &&
                    state.SnapshottedAtUtc.HasValue);
            if (!hasCompleteSlots)
                throw new FormationSnapshotCorruptedException();

            var persistedBaseline = CreateFormationSnapshot(
                session.Type, session.FormationSnapshottedAtUtc, states);
            if (!string.Equals(
                    BattleFormationSnapshot.ComputeDigest(persistedBaseline.ToCanonicalJson()),
                    session.FormationSnapshotDigest,
                    StringComparison.Ordinal) ||
                snapshot.Units.Sum(unit => unit.MaxHp) != states.Sum(state => state.MaxHp))
                throw new FormationSnapshotCorruptedException();
        }

        private static BattlePetState CreateOwnedPetState(
            VerifiedPetCombatUnit ownership,
            int playerIndex,
            int slotIndex,
            DateTime snapshottedAtUtc,
            PetCombatAssetVerificationResult verification,
            BattleType mode)
        {
            var effectSnapshot = verification.EffectComposition
                ?? throw new InvalidOperationException("Verified combat effects are required for snapshotting.");
            var maxHp = BattlePetEffectBoundaryPolicy.ApplyMaxHp(
                ownership.BaseMaxHp, effectSnapshot, mode);
            return new BattlePetState
            {
                PlayerIndex = playerIndex,
                SlotIndex = slotIndex,
                UserOwnedPetId = ownership.OwnershipId,
                PetIdSnapshot = ownership.CatalogPetId,
                LevelSnapshot = ownership.Level,
                StarLevelSnapshot = ownership.StarLevel,
                AssetVersionSnapshot = ownership.AssetVersion,
                AssetStatusSnapshot = ownership.AssetStatus.ToString().ToUpperInvariant(),
                CombatEligibleUntilUtcSnapshot = ownership.CombatEligibleUntilUtc,
                BaseMaxHpSnapshot = ownership.BaseMaxHp,
                AttackPowerSnapshot = ownership.AttackPower,
                RaritySnapshot = ownership.Rarity.ToString().ToUpperInvariant(),
                SnapshotPolicyVersion = PetContextSnapshotPolicy.Version,
                StatPolicyVersion = verification.StatPolicyVersion,
                AssetVerificationContractVersion = verification.ContractVersion,
                AssetVerifiedAtUtc = verification.VerifiedAtUtc,
                AssetVerificationValidUntilUtc = verification.ValidUntilUtc,
                PetEffectPolicyVersion = effectSnapshot.PolicyVersion,
                PetEffectCompositionVersion = effectSnapshot.ContractVersion,
                PetEffectBoundaryPolicyVersion = BattlePetEffectBoundaryPolicy.ContractVersion,
                PetEffectSnapshotJson = JsonSerializer.Serialize(effectSnapshot.Effects),
                PetEffectsEmergencyDisabled = effectSnapshot.IsEmergencyDisabled,
                SnapshottedAtUtc = snapshottedAtUtc,
                DisplayName = ownership.DisplayName,
                ImageUrl = ownership.ImageUrl,
                ImageAssetVersionSnapshot = ownership.ImageAssetVersion,
                PetType = ownership.PetType,
                SecondaryPetType = ownership.SecondaryPetType,
                MaxHp = maxHp,
                CurrentHp = maxHp
            };
        }

        private static BattlePetState CreateGymPetState(
            GymLeaderPet gymPet,
            int slotIndex,
            DateTime snapshottedAtUtc,
            PetEffectCompositionDto effectSnapshot)
        {
            var pet = gymPet.Pet
                ?? throw new InvalidOperationException("Pet catalog data is required to snapshot a gym formation.");
            var maxHp = BattlePetEffectBoundaryPolicy.ApplyMaxHp(
                PetCombatStatPolicy.CalculateBaseMaxHp(pet.Rarity, gymPet.Level), effectSnapshot, BattleType.GymBattle);
            var baseMaxHp = PetCombatStatPolicy.CalculateBaseMaxHp(pet.Rarity, gymPet.Level);
            return new BattlePetState
            {
                PlayerIndex = 2,
                SlotIndex = slotIndex,
                GymLeaderPetId = gymPet.Id,
                PetIdSnapshot = pet.Id,
                LevelSnapshot = gymPet.Level,
                StarLevelSnapshot = 0,
                AssetStatusSnapshot = "CATALOG_ACTIVE",
                BaseMaxHpSnapshot = baseMaxHp,
                AttackPowerSnapshot = PetCombatStatPolicy.CalculateAttackPower(pet.Rarity, gymPet.Level, 0),
                RaritySnapshot = pet.Rarity.ToString().ToUpperInvariant(),
                SnapshotPolicyVersion = PetContextSnapshotPolicy.Version,
                StatPolicyVersion = PetCombatStatPolicy.Version,
                PetEffectPolicyVersion = effectSnapshot.PolicyVersion,
                PetEffectCompositionVersion = effectSnapshot.ContractVersion,
                PetEffectBoundaryPolicyVersion = BattlePetEffectBoundaryPolicy.ContractVersion,
                PetEffectSnapshotJson = JsonSerializer.Serialize(effectSnapshot.Effects),
                PetEffectsEmergencyDisabled = effectSnapshot.IsEmergencyDisabled,
                SnapshottedAtUtc = snapshottedAtUtc,
                DisplayName = gymPet.Nickname ?? pet.Name,
                ImageUrl = pet.ImageUrl,
                ImageAssetVersionSnapshot = pet.ImageAssetVersion,
                PetType = pet.Type,
                SecondaryPetType = pet.SecondaryType,
                MaxHp = maxHp,
                CurrentHp = maxHp
            };
        }

        private static BattleFormationSnapshot CreateFormationSnapshot(
            BattleType battleType,
            DateTime capturedAtUtc,
            IEnumerable<BattlePetState> states) => new(
                BattleFormationSnapshot.CurrentVersion,
                AsUtc(capturedAtUtc),
                battleType,
                states.OrderBy(state => state.PlayerIndex).ThenBy(state => state.SlotIndex)
                    .Select(state => new BattleFormationSnapshotUnit(
                        state.PlayerIndex,
                        state.SlotIndex,
                        state.UserOwnedPetId.HasValue ? "USER_OWNED" : "GYM_CATALOG",
                        state.UserOwnedPetId ?? state.GymLeaderPetId
                            ?? throw new InvalidOperationException("A formation snapshot unit has no source record."),
                        state.PetIdSnapshot ?? throw new InvalidOperationException("A formation snapshot unit has no catalog pet."),
                        state.AssetVersionSnapshot,
                        state.AssetStatusSnapshot,
                        AsUtc(state.CombatEligibleUntilUtcSnapshot),
                        state.LevelSnapshot ?? 0,
                        state.StarLevelSnapshot,
                        state.RaritySnapshot ?? string.Empty,
                        state.PetType,
                        state.SecondaryPetType,
                        state.DisplayName,
                        state.ImageUrl,
                        state.ImageAssetVersionSnapshot,
                        state.BaseMaxHpSnapshot,
                        state.MaxHp,
                        state.AttackPowerSnapshot,
                        state.SnapshotPolicyVersion ?? string.Empty,
                        state.StatPolicyVersion ?? string.Empty,
                        state.AssetVerificationContractVersion,
                        AsUtc(state.AssetVerifiedAtUtc),
                        AsUtc(state.AssetVerificationValidUntilUtc),
                        state.PetEffectPolicyVersion ?? string.Empty,
                        state.PetEffectCompositionVersion ?? string.Empty,
                        state.PetEffectBoundaryPolicyVersion ?? string.Empty,
                        state.PetEffectSnapshotJson ?? string.Empty,
                        state.PetEffectsEmergencyDisabled))
                    .ToArray());

        private static DateTime? AsUtc(DateTime? value) => value switch
        {
            null => null,
            { Kind: DateTimeKind.Utc } utc => utc,
            { Kind: DateTimeKind.Local } local => local.ToUniversalTime(),
            { } unspecified => DateTime.SpecifyKind(unspecified, DateTimeKind.Utc)
        };

        private static DateTime AsUtc(DateTime value) => value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        private static void ApplyDamage(List<BattlePetState> states, int targetPlayer, int damage)
        {
            var activePet = states
                .Where(p => p.PlayerIndex == targetPlayer && !p.IsFainted)
                .OrderBy(p => p.SlotIndex)
                .FirstOrDefault();

            if (activePet == null) return;

            activePet.CurrentHp = Math.Max(0, activePet.CurrentHp - damage);
            if (activePet.CurrentHp == 0)
            {
                activePet.IsFainted = true;
                activePet.FaintedAt = DateTime.UtcNow;
            }
        }

        private static PetStateDto MapPetState(BattlePetState bps, BattleType mode)
        {
            var effects = bps.PetEffectsEmergencyDisabled
                ? []
                : JsonSerializer.Deserialize<List<ComposedPetEffectDto>>(bps.PetEffectSnapshotJson ?? "[]") ?? [];
            var composition = new PetEffectCompositionDto
            {
                ConsumerModule = "M08",
                PolicyVersion = bps.PetEffectPolicyVersion ?? string.Empty,
                Effects = effects
            };
            return new PetStateDto
            {
                SlotIndex = bps.SlotIndex,
                PetIdSnapshot = bps.PetIdSnapshot,
                LevelSnapshot = bps.LevelSnapshot,
                RaritySnapshot = bps.RaritySnapshot,
                SnapshotPolicyVersion = bps.SnapshotPolicyVersion,
                PetEffectPolicyVersion = bps.PetEffectPolicyVersion,
                PetEffectCompositionVersion = bps.PetEffectCompositionVersion,
                PetEffectBoundaryPolicyVersion = bps.PetEffectBoundaryPolicyVersion,
                PetEffectsEmergencyDisabled = bps.PetEffectsEmergencyDisabled,
                CombatEffects = effects.Select(effect => new BattlePetEffectDto
                {
                    EffectCode = effect.EffectCode,
                    Value = effect.Value,
                    ApplicationOrder = effect.ApplicationOrder
                }).ToList(),
                EffectBalance = BattlePetEffectBoundaryPolicy.DescribeBalance(composition, mode),
                SnapshottedAtUtc = bps.SnapshottedAtUtc,
                DisplayName = bps.DisplayName,
                ImageUrl = bps.ImageUrl,
                ImageAssetVersionSnapshot = bps.ImageAssetVersionSnapshot,
                PetType = bps.PetType.ToString(),
                SecondaryPetType = bps.SecondaryPetType?.ToString(),
                MaxHp = bps.MaxHp,
                CurrentHp = bps.CurrentHp,
                IsFainted = bps.IsFainted
            };
        }

        private async Task<PetEffectCompositionDto> ResolveBattleEffectsAtConsumptionAsync(
            BattlePetState state,
            BattleType mode,
            CancellationToken ct)
        {
            if (state.PetEffectBoundaryPolicyVersion != BattlePetEffectBoundaryPolicy.ContractVersion ||
                string.IsNullOrWhiteSpace(state.PetEffectPolicyVersion) ||
                string.IsNullOrWhiteSpace(state.PetEffectSnapshotJson))
                throw new InvalidOperationException("Battle pet effect snapshot is missing or unsupported.");

            var snapshot = JsonSerializer.Deserialize<List<ComposedPetEffectDto>>(state.PetEffectSnapshotJson) ?? [];
            var composition = await _petEffectCatalogService.ComposeAsync(new ComposePetEffectsRequestDto
            {
                ConsumerModule = "M08",
                PolicyVersion = state.PetEffectPolicyVersion,
                Contributions = snapshot.Select(effect => new PetEffectContributionDto
                {
                    EffectCode = effect.EffectCode,
                    SourceKey = $"BATTLE_SNAPSHOT:{state.Id}",
                    Value = effect.Value
                }).ToList()
            }, ct);
            BattlePetEffectBoundaryPolicy.EnsureRuntimeBalanceAllowed(composition, mode);
            state.PetEffectsEmergencyDisabled = composition.IsEmergencyDisabled;
            return composition;
        }

        private static RoundQuestionDto BuildRoundQuestion(
            BattleRound round,
            Vocabulary vocab,
            List<Vocabulary> allVocabs,
            CombatRulesetSnapshot ruleset)
        {
            var distractors = allVocabs
                .Where(v => !string.Equals(v.Meaning, vocab.Meaning, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(v.Meaning))
                .Select(v => v.Meaning!)
                .OrderBy(_ => _rng.Next())
                .Take(3)
                .ToList();
            while (distractors.Count < 3) distractors.Add("—");
            var options = distractors.Append(vocab.Meaning ?? "").OrderBy(_ => _rng.Next()).ToList();

            return new RoundQuestionDto
            {
                RoundIndex = round.RoundIndex,
                VocabularyId = vocab.Id,
                Word = vocab.Word,
                Meaning = vocab.Meaning,
                Pronunciation = vocab.Pronunciation,
                QuestionPrompt = null, // Không còn Fill In Blank
                QuestionType = "MultipleChoice",
                Options = options,
                TimeLimitMs = ruleset.TurnTimeLimitMs
            };
        }

        private async Task<List<Vocabulary>> SelectBattleVocabsAsync(
            int userId, GymLeader gym, int needed, CancellationToken ct)
        {
            var priorityStates = new[] { "Learning", "Review", "Mastered" };

            var priority = await _db.UserVocabularyProgresses
                .AsNoTracking()
                .Where(uvp => uvp.UserId == userId
                    && priorityStates.Contains(uvp.MemoryState)
                    && uvp.Vocabulary!.CEFRLevel == gym.RequiredCefrLevel)
                .Include(uvp => uvp.Vocabulary)
                .OrderBy(_ => Guid.NewGuid())
                .Take(needed)
                .Select(uvp => uvp.Vocabulary!)
                .ToListAsync(ct);

            if (priority.Count >= needed) return priority;

            var taken = priority.Select(v => v.Id).ToHashSet();
            var fallback = await _db.Vocabularies
                .AsNoTracking()
                .Where(v => v.CEFRLevel == gym.RequiredCefrLevel
                    && !taken.Contains(v.Id)) // Removed sv.VocabularySet query
                .OrderBy(_ => Guid.NewGuid())
                .Take(needed - priority.Count)
                .ToListAsync(ct);

            priority.AddRange(fallback);
            return priority.OrderBy(_ => Guid.NewGuid()).ToList();
        }

        // ═══════════════════════════════════════════════════════════
        // PVP – Tạo phòng
        // ═══════════════════════════════════════════════════════════

        public async Task<PvpRoomCreatedDto> CreatePvpSessionAsync(
            CreatePvpSessionDto dto, int userId, CancellationToken ct = default)
        {
            var verifiedFormation = await ResolveOwnedFormationAsync(userId, dto.SelectedPetIds, BattleType.PvP, ct);
            var ownedPets = verifiedFormation.Units;

            // Sinh RoomCode 6 ký tự alphanumeric
            string roomCode = GenerateRoomCode();

            var snapshottedAtUtc = _timeProvider.UtcNow;
            var ruleset = await _combatRulesets.GetActiveSnapshotAsync(ct);
            var session = new BattleSession
            {
                ChallengerUserId = userId,
                Type = BattleType.PvP,
                RoomCode = roomCode,
                ChallengerPetIds = JsonSerializer.Serialize(ownedPets.Select(p => p.OwnershipId).ToList()),
                ChallengerFormationDigest = ComputeFormationDigest(BattleType.PvP, ownedPets),
                FormationPolicyVersion = BattleFormationPolicy.Version,
                PetStates = ownedPets.Select((pet, index) =>
                    CreateOwnedPetState(pet, 1, index, snapshottedAtUtc, verifiedFormation, BattleType.PvP)).ToList()
            };
            session.PinRuleset(ruleset);
            session.InitializeLifecycle(snapshottedAtUtc, BattleStatus.MatchInit);

            _db.BattleSessions.Add(session);
            await _db.SaveChangesAsync(ct);

            _logger.LogInformation("PvP room {Code} created by user {U}, sessionId={S}", roomCode, userId, session.Id);
            return new PvpRoomCreatedDto
            {
                SessionId = session.Id,
                RoomCode = roomCode,
                FormationDigest = session.ChallengerFormationDigest,
                FormationPolicyVersion = session.FormationPolicyVersion
            };
        }

        // ═══════════════════════════════════════════════════════════
        // PVP – Join phòng
        // ═══════════════════════════════════════════════════════════

        public async Task<(int sessionId, int opponentUserId)> JoinPvpSessionAsync(
            JoinPvpSessionDto dto, int userId, CancellationToken ct = default)
        {
            var session = await _db.BattleSessions
                .FirstOrDefaultAsync(s =>
                    s.RoomCode == dto.RoomCode.ToUpper() &&
                    s.Type == BattleType.PvP &&
                    s.Status == BattleStatus.MatchInit, ct)
                ?? throw new KeyNotFoundException("Không tìm thấy phòng với mã này hoặc phòng đã đầy.");

            if (session.ChallengerUserId == userId)
                throw new InvalidOperationException("Bạn không thể tự join phòng của mình.");

            var verifiedFormation = await ResolveOwnedFormationAsync(userId, dto.SelectedPetIds, BattleType.PvP, ct);
            var ownedPets = verifiedFormation.Units;

            // Chọn vocab: 50% từ P1 + 50% từ P2
            var ruleset = session.ReadVerifiedRuleset();
            var requiredRoundCount = ruleset.GetRoundCount(BattleType.PvP);
            var vocabs = await SelectPvpVocabsAsync(session.ChallengerUserId, userId, requiredRoundCount, ct);
            if (vocabs.Count != requiredRoundCount)
                throw new InvalidOperationException($"A PvP match requires exactly {requiredRoundCount} eligible vocabulary questions.");

            session.OpponentUserId = userId;
            if (session.ExpireIfDue(_timeProvider.UtcNow))
            {
                await _db.SaveChangesAsync(ct);
                throw Finalized(session);
            }
            session.TotalQuestions = vocabs.Count;
            session.OpponentPetIds = JsonSerializer.Serialize(ownedPets.Select(p => p.OwnershipId).ToList());
            session.OpponentFormationDigest = ComputeFormationDigest(BattleType.PvP, ownedPets);
            session.FormationPolicyVersion = BattleFormationPolicy.Version;
            var snapshottedAtUtc = _timeProvider.UtcNow;
            foreach (var state in ownedPets.Select((pet, index) =>
                         CreateOwnedPetState(pet, 2, index, snapshottedAtUtc, verifiedFormation, BattleType.PvP)))
            {
                state.BattleSessionId = session.Id;
                _db.BattlePetStates.Add(state);
            }

            var completeStates = await _db.BattlePetStates
                .Where(state => state.BattleSessionId == session.Id)
                .ToListAsync(ct);
            completeStates.AddRange(_db.ChangeTracker.Entries<BattlePetState>()
                .Where(entry => entry.State == EntityState.Added && entry.Entity.BattleSessionId == session.Id)
                .Select(entry => entry.Entity));
            session.PinFormationSnapshot(CreateFormationSnapshot(
                session.Type, snapshottedAtUtc, completeStates));
            session.TransitionTo(BattleStatus.InProgress, snapshottedAtUtc);

            // Tạo BattleRounds
            for (int i = 0; i < vocabs.Count; i++)
            {
                _db.BattleRounds.Add(new BattleRound
                {
                    BattleSessionId = session.Id,
                    RoundIndex = i,
                    VocabularyId = vocabs[i].Id,
                    StartedAt = snapshottedAtUtc
                });
            }

            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("User {U} joined PvP room {Code} (session {S})", userId, dto.RoomCode, session.Id);
            return (session.Id, session.ChallengerUserId);
        }

        // ═══════════════════════════════════════════════════════════
        // PVP – Start battle (cả 2 vào Hub)
        // ═══════════════════════════════════════════════════════════

        public async Task<BattleStartedDto?> StartPvpBattleAsync(
            int sessionId, int userId, string connectionId, CancellationToken ct = default)
        {
            var session = await _db.BattleSessions
                .Include(s => s.Rounds.OrderBy(r => r.RoundIndex))
                .FirstOrDefaultAsync(s =>
                    s.Id == sessionId &&
                    s.Type == BattleType.PvP &&
                    (s.Status == BattleStatus.InProgress || s.Status == BattleStatus.MatchInit || s.Status == BattleStatus.Paused) &&
                    (s.ChallengerUserId == userId || s.OpponentUserId == userId), ct);

            if (session == null) return null;
            if (await ExpireAndPersistIfDueAsync(session, ct))
                throw Finalized(session);

            bool isChallenger = session.ChallengerUserId == userId;

            // ── Đọc trạng thái phía kia trước khi set của mình ───────────────
            // Ghi nhận xem phía kia đã ready chưa TRƯỚC KHI mình set.
            // "otherWasReady=true" → mình đến sau → mình là người trigger.
            bool otherWasReady = isChallenger ? session.P2Ready : session.P1Ready;

            // Set ConnectionId và Ready flag của mình
            if (isChallenger) { session.P1ConnectionId = connectionId; session.P1Ready = true; }
            else { session.P2ConnectionId = connectionId; session.P2Ready = true; }

            await _db.SaveChangesAsync(ct);

            // Nếu phía kia chưa ready khi mình load → mình đến trước → return null,
            // chờ phía kia đến sau và trigger.
            // Cần reload để biết thực tế phía kia có arrive không (tránh race).
            if (!otherWasReady)
            {
                await _db.Entry(session).ReloadAsync(ct);
                // Nếu sau reload phía kia vẫn chưa ready → thực sự chưa đến → wait
                bool otherNowReady = isChallenger ? session.P2Ready : session.P1Ready;
                if (!otherNowReady) return null;
                // Nếu phía kia đã ready sau reload → 2 bên đến cùng lúc;
                // người isChallenger sẽ được ưu tiên trigger để tránh cả 2 trigger.
                if (!isChallenger) return null; // P2 nhường P1
            }

            // Reload để lấy connectionId cập nhật nhất của cả 2 bên
            await _db.Entry(session).ReloadAsync(ct);

            // Status Waiting = P2 chưa join qua REST (shouldn't happen in matchmaking flow)
            if (MatchLifecycleStateMachine.IsTerminal(session.Status))
                throw Finalized(session);
            if (session.Status == BattleStatus.MatchInit) return null;
            if (!session.P1Ready || !session.P2Ready) return null;
            if (session.Status == BattleStatus.Paused)
            {
                var resumedAtUtc = _timeProvider.UtcNow;
                session.TransitionTo(BattleStatus.InProgress, resumedAtUtc);
                await _db.SaveChangesAsync(ct);
            }

            var existing = await _db.BattlePetStates
                .Where(bps => bps.BattleSessionId == sessionId)
                .ToListAsync(ct);
            EnsureCompleteFormationSnapshot(session, existing);

            var petStates = existing;
            var ruleset = session.ReadVerifiedRuleset();

            var firstRound = session.Rounds.First();
            if (!firstRound.ActivatedAtUtc.HasValue)
            {
                firstRound.ActivatedAtUtc = _timeProvider.UtcNow;
                await _db.SaveChangesAsync(ct);
            }
            var firstVocab = await _db.Vocabularies.FindAsync([firstRound.VocabularyId], ct);
            var allVocabs = await _db.Vocabularies.AsNoTracking()
                .Where(v => v.CEFRLevel == firstVocab!.CEFRLevel)
                .ToListAsync(ct);

            // Lấy thông tin opponent
            int opponentId = isChallenger ? session.OpponentUserId!.Value : session.ChallengerUserId;
            var opponent = await _db.Users
                .Include(u => u.UserOwnedPets).ThenInclude(uop => uop.Pet)
                .FirstOrDefaultAsync(u => u.Id == opponentId, ct);

            return new BattleStartedDto
            {
                BattleSessionId = sessionId,
                TotalRounds = session.TotalQuestions,
                P1Pets = petStates.Where(p => p.PlayerIndex == 1).OrderBy(p => p.SlotIndex).Select(pet => MapPetState(pet, session.Type)).ToList(),
                P2Pets = petStates.Where(p => p.PlayerIndex == 2).OrderBy(p => p.SlotIndex).Select(pet => MapPetState(pet, session.Type)).ToList(),
                FirstQuestion = BuildRoundQuestion(firstRound, firstVocab!, allVocabs, ruleset),
                Opponent = new OpponentInfoDto
                {
                    Name = opponent?.Username ?? "",
                    AvatarUrl = opponent?.AvatarUrl ?? opponent?.UserOwnedPets?.FirstOrDefault(p => p.IsActive)?.Pet.ImageUrl,
                    IsBot = false
                },
                // IsP1 sẽ được set ở Hub 
                IsP1 = false,
                // Ai là người trigger (gọi second) → CallerIsChallenger = true nếu P1 trigger
                CallerIsChallenger = isChallenger,
                // Hub dùng hai connection ID này để route đúng BattleStarted đến player còn lại
                P1ConnectionId = session.P1ConnectionId,
                P2ConnectionId = session.P2ConnectionId,
                RulesetVersion = session.RulesetVersion,
                RulesetDigest = session.RulesetDigest,
                ChallengerFormationDigest = session.ChallengerFormationDigest ?? string.Empty,
                OpponentFormationDigest = session.OpponentFormationDigest,
                FormationPolicyVersion = session.FormationPolicyVersion ?? string.Empty
            };
        }

        // ═══════════════════════════════════════════════════════════
        // PVP – Submit Answer (buffer + resolve khi đủ 2)
        // ═══════════════════════════════════════════════════════════

        private record PvpPendingAnswer(string Answer, DateTime SubmittedAtUtc);

        public async Task<SubmitAnswerResultWrapper?> SubmitPvpAnswerAsync(
            SubmitRoundAnswerDto dto, int userId, CancellationToken ct = default)
        {
            var session = await _db.BattleSessions
                .Include(s => s.Rounds.OrderBy(r => r.RoundIndex))
                .FirstOrDefaultAsync(s =>
                    s.Id == dto.BattleSessionId &&
                    s.Type == BattleType.PvP &&
                    (s.ChallengerUserId == userId || s.OpponentUserId == userId), ct);

            if (session == null) return null;
            if (await ExpireAndPersistIfDueAsync(session, ct))
                throw Finalized(session);
            if (MatchLifecycleStateMachine.IsTerminal(session.Status))
                throw Finalized(session);
            if (session.Status != BattleStatus.InProgress) return null;

            var round = session.Rounds.FirstOrDefault(r => r.RoundIndex == dto.RoundIndex);
            if (round == null || round.ResolvedAt.HasValue || dto.RoundIndex != session.CurrentRound) return null;

            bool isChallenger = session.ChallengerUserId == userId;
            string cacheKey = $"pvp-{session.Id}-round-{dto.RoundIndex}-{(isChallenger ? "p1" : "p2")}";
            string waitKey = $"pvp-{session.Id}-round-{dto.RoundIndex}-{(isChallenger ? "p2" : "p1")}";

            // Lưu câu trả lời vào cache (1 giờ TTL)
            var currentAnswer = new PvpPendingAnswer(dto.Answer, _timeProvider.UtcNow);
            _cache.Set(cacheKey, currentAnswer,
                TimeSpan.FromHours(1));

            // Kiểm tra opponent đã submit chưa
            if (!_cache.TryGetValue(waitKey, out PvpPendingAnswer? opponentAnswer) || opponentAnswer == null)
            {
                // Chưa đủ – báo WaitingOpponent cho caller (Hub sẽ handle)
                return null;
            }

            // Cả 2 đã submit – xóa cache
            _cache.Remove(cacheKey);
            _cache.Remove(waitKey);

            var vocab = await _db.Vocabularies.FindAsync([round.VocabularyId], ct)
                ?? throw new KeyNotFoundException("Vocab không tồn tại.");

            string correctAnswer = vocab.Meaning ?? "";
            var ruleset = session.ReadVerifiedRuleset();

            // P1 = Challenger, P2 = Opponent
            PvpPendingAnswer p1Raw = isChallenger ? currentAnswer : opponentAnswer;
            PvpPendingAnswer p2Raw = isChallenger ? opponentAnswer : currentAnswer;

            var p1Matches = string.Equals(p1Raw.Answer.Trim(), correctAnswer.Trim(), StringComparison.OrdinalIgnoreCase);
            var p2Matches = string.Equals(p2Raw.Answer.Trim(), correctAnswer.Trim(), StringComparison.OrdinalIgnoreCase);
            var p1ElapsedMs = GetAuthoritativeElapsedMs(round, p1Raw.SubmittedAtUtc);
            var p2ElapsedMs = GetAuthoritativeElapsedMs(round, p2Raw.SubmittedAtUtc);
            var p1Attack = CombatCalculator.CalculateAttack(
                ruleset,
                p1Matches,
                p1ElapsedMs,
                GetNextComboCount(session.Rounds, dto.RoundIndex, playerIndex: 1, p1Matches),
                CombatCalculator.IsCritical(ruleset, Random.Shared.NextDouble()));
            var p2Attack = CombatCalculator.CalculateAttack(
                ruleset,
                p2Matches,
                p2ElapsedMs,
                GetNextComboCount(session.Rounds, dto.RoundIndex, playerIndex: 2, p2Matches),
                CombatCalculator.IsCritical(ruleset, Random.Shared.NextDouble()));
            bool p1Correct = p1Attack.IsCorrect;
            bool p2Correct = p2Attack.IsCorrect;
            int p1Score = p1Attack.Score;
            int p2Score = p2Attack.Score;
            var competitiveDamage = CombatCalculator.ResolveCompetitiveDamage(p1Attack, p2Attack);
            int baseDamage = competitiveDamage.Damage;
            int damagedPlayer = competitiveDamage.DamagedPlayer;

            // Type Effectiveness
            var petStates = await _db.BattlePetStates
                .Where(bps => bps.BattleSessionId == session.Id)
                .ToListAsync(ct);

            double typeMultiplier = 1.0;
            string? typeEffectivenessText = null;
            int damage = baseDamage;

            if (baseDamage > 0 && damagedPlayer > 0)
            {
                int attackerIdx = damagedPlayer == 1 ? 2 : 1;
                var attackerPet = petStates.Where(p => p.PlayerIndex == attackerIdx && !p.IsFainted).OrderBy(p => p.SlotIndex).FirstOrDefault();
                var defenderPet = petStates.Where(p => p.PlayerIndex == damagedPlayer && !p.IsFainted).OrderBy(p => p.SlotIndex).FirstOrDefault();
                if (attackerPet != null && defenderPet != null)
                {
                    typeMultiplier = WordSoul.Domain.DomainServices.TypeEffectivenessCalculator.Calculate(
                        attackerPet.PetType, defenderPet.PetType, defenderPet.SecondaryPetType);
                    if (typeMultiplier != 1.0)
                        typeEffectivenessText = WordSoul.Domain.DomainServices.TypeEffectivenessCalculator.GetEffectivenessText(typeMultiplier);
                    var attackerEffects = await ResolveBattleEffectsAtConsumptionAsync(attackerPet, session.Type, ct);
                    var defenderEffects = await ResolveBattleEffectsAtConsumptionAsync(defenderPet, session.Type, ct);
                    damage = BattlePetEffectBoundaryPolicy.ApplyDamage(
                        baseDamage, typeMultiplier, attackerEffects, defenderEffects, session.Type);
                }
                ApplyDamage(petStates, damagedPlayer, damage);
            }

            // Cập nhật Round
            round.P1Score = p1Score; round.P1Answer = p1Raw.Answer; round.P1Correct = p1Correct; round.P1AnswerMs = p1ElapsedMs;
            round.P2Score = p2Score; round.P2Answer = p2Raw.Answer; round.P2Correct = p2Correct; round.P2AnswerMs = p2ElapsedMs;
            round.DamageDealt = damage; round.DamagedPlayer = damagedPlayer; round.TypeMultiplier = typeMultiplier;
            round.P1ComboCount = p1Attack.ComboCount; round.P2ComboCount = p2Attack.ComboCount;
            round.P1Critical = p1Attack.IsCritical; round.P2Critical = p2Attack.IsCritical;
            round.P1SpeedMultiplier = p1Attack.SpeedMultiplier; round.P2SpeedMultiplier = p2Attack.SpeedMultiplier;
            var resolvedAtUtc = _timeProvider.UtcNow;
            round.ResolvedAt = resolvedAtUtc;

            if (p1Correct) session.ChallengerCorrect++;
            if (p2Correct) session.OpponentCorrect++;
            session.ChallengerTotalScore += p1Score;
            session.OpponentTotalScore += p2Score;
            session.CurrentRound = dto.RoundIndex + 1;

            bool allP1Fainted = petStates.Where(p => p.PlayerIndex == 1).All(p => p.IsFainted);
            bool allP2Fainted = petStates.Where(p => p.PlayerIndex == 2).All(p => p.IsFainted);
            bool noMoreQ = dto.RoundIndex >= session.TotalQuestions - 1;

            BattleEndedDto? battleEnded = null;
            RoundQuestionDto? nextQuestion = null;

            if (allP1Fainted || allP2Fainted || noMoreQ)
            {
                var p1RemainingHp = petStates.Where(p => p.PlayerIndex == 1).Sum(p => p.CurrentHp);
                var p2RemainingHp = petStates.Where(p => p.PlayerIndex == 2).Sum(p => p.CurrentHp);
                bool? p1Won = allP2Fainted && !allP1Fainted
                    ? true
                    : allP1Fainted && !allP2Fainted
                        ? false
                        : session.ChallengerTotalScore != session.OpponentTotalScore
                            ? session.ChallengerTotalScore > session.OpponentTotalScore
                            : p1RemainingHp != p2RemainingHp
                                ? p1RemainingHp > p2RemainingHp
                                : null;

                session.ChallengerWon = p1Won;
                session.TransitionTo(
                    p1Won is null ? BattleStatus.Draw : p1Won.Value ? BattleStatus.Victory : BattleStatus.Defeat,
                    _timeProvider.UtcNow);

                // Apply ELO
                var (eloP1, eloP2) = await ApplyEloAsync(session, p1Won, ct);

                battleEnded = new BattleEndedDto
                {
                    BattleSessionId = session.Id,
                    P1Won = p1Won ?? false,
                    IsDraw = p1Won is null,
                    RulesetVersion = session.RulesetVersion,
                    RulesetDigest = session.RulesetDigest,
                    P1TotalScore = session.ChallengerTotalScore,
                    P2TotalScore = session.OpponentTotalScore,
                    P1CorrectCount = session.ChallengerCorrect,
                    P2CorrectCount = session.OpponentCorrect,
                    TotalRounds = dto.RoundIndex + 1,
                    XpEarned = 0,
                    EloResult = eloP1,
                    P2EloResult = eloP2
                };
            }
            else
            {
                var nextRound = session.Rounds.ElementAtOrDefault(dto.RoundIndex + 1);
                if (nextRound != null)
                {
                    var nextVocab = await _db.Vocabularies.FindAsync([nextRound.VocabularyId], ct);
                    var allVocabs = await _db.Vocabularies.AsNoTracking()
                        .Where(v => v.CEFRLevel == nextVocab!.CEFRLevel).ToListAsync(ct);
                    nextRound.ActivatedAtUtc = resolvedAtUtc.AddMilliseconds(ruleset.RoundTransitionDelayMs);
                    nextQuestion = BuildRoundQuestion(nextRound, nextVocab!, allVocabs, ruleset);
                }
            }

            await _db.SaveChangesAsync(ct);

            return new SubmitAnswerResultWrapper
            {
                RoundResult = new RoundResultDto
                {
                    RoundIndex = dto.RoundIndex,
                    VocabularyId = vocab.Id,
                    CorrectAnswer = correctAnswer,
                    P1Score = p1Score,
                    P2Score = p2Score,
                    P1Correct = p1Correct,
                    P2Correct = p2Correct,
                    P1AnswerMs = p1ElapsedMs,
                    P2AnswerMs = p2ElapsedMs,
                    P1Answer = p1Raw.Answer,
                    P2Answer = p2Raw.Answer,
                    DamageDealt = damage,
                    DamagedPlayer = damagedPlayer,
                    TypeMultiplier = typeMultiplier,
                    TypeEffectivenessText = typeEffectivenessText,
                    P1ComboCount = p1Attack.ComboCount,
                    P2ComboCount = p2Attack.ComboCount,
                    P1Critical = p1Attack.IsCritical,
                    P2Critical = p2Attack.IsCritical,
                    P1SpeedMultiplier = p1Attack.SpeedMultiplier,
                    P2SpeedMultiplier = p2Attack.SpeedMultiplier,
                    CombatRulesVersion = ruleset.DamageFormulaVersion,
                    RulesetVersion = session.RulesetVersion,
                    RulesetDigest = session.RulesetDigest,
                    P1Pets = petStates.Where(p => p.PlayerIndex == 1).OrderBy(p => p.SlotIndex).Select(pet => MapPetState(pet, session.Type)).ToList(),
                    P2Pets = petStates.Where(p => p.PlayerIndex == 2).OrderBy(p => p.SlotIndex).Select(pet => MapPetState(pet, session.Type)).ToList(),
                    P1TotalScore = session.ChallengerTotalScore,
                    P2TotalScore = session.OpponentTotalScore
                },
                NextQuestion = nextQuestion,
                BattleEnded = battleEnded
            };
        }

        // ═══════════════════════════════════════════════════════════
        // PVP – Forfeit (disconnect)
        // ═══════════════════════════════════════════════════════════

        public async Task<MatchLifecycleDto?> PausePvpBattleAsync(
            string connectionId, CancellationToken ct = default)
        {
            var session = await _db.BattleSessions.FirstOrDefaultAsync(s =>
                s.Type == BattleType.PvP &&
                (s.Status == BattleStatus.MatchInit || s.Status == BattleStatus.InProgress) &&
                (s.P1ConnectionId == connectionId || s.P2ConnectionId == connectionId), ct);

            if (session is null) return null;

            if (session.P1ConnectionId == connectionId)
            {
                session.P1Ready = false;
                session.P1ConnectionId = null;
            }
            else
            {
                session.P2Ready = false;
                session.P2ConnectionId = null;
            }

            session.TransitionTo(
                session.Status == BattleStatus.MatchInit ? BattleStatus.Abandoned : BattleStatus.Paused,
                _timeProvider.UtcNow);
            await _db.SaveChangesAsync(ct);
            return MapLifecycle(session);
        }

        public async Task<BattleEndedDto?> ForfeitPvpBattleAsync(
            string connectionId, CancellationToken ct = default)
        {
            var session = await _db.BattleSessions
                .FirstOrDefaultAsync(s =>
                    s.Type == BattleType.PvP &&
                    (s.Status == BattleStatus.InProgress || s.Status == BattleStatus.MatchInit) &&
                    (s.P1ConnectionId == connectionId || s.P2ConnectionId == connectionId), ct);

            if (session == null) return null;

            // Nếu session chưa bắt đầu (Waiting) → đơn giản hủy phòng, không tính ELO
            if (session.Status == BattleStatus.MatchInit)
            {
                session.TransitionTo(BattleStatus.Abandoned, _timeProvider.UtcNow);
                await _db.SaveChangesAsync(ct);
                _logger.LogInformation("PvP room {S} cancelled by disconnect (was Waiting)", session.Id);
                return null; // Không cần báo OpponentForfeited vì chưa có opponent trong Hub
            }

            bool p1Forfeited = session.P1ConnectionId == connectionId;
            bool p1Won = !p1Forfeited; // người còn lại win

            session.ChallengerWon = p1Won;
            session.TransitionTo(p1Won ? BattleStatus.Victory : BattleStatus.Defeat, _timeProvider.UtcNow);

            var (eloP1, eloP2) = await ApplyEloAsync(session, p1Won, ct);

            await _db.SaveChangesAsync(ct);

            _logger.LogInformation("PvP session {S} forfeited by {Who} (conn {C}). Winner: P{W}",
                session.Id, p1Forfeited ? "P1(Challenger)" : "P2(Opponent)", connectionId, p1Won ? 1 : 2);

            return new BattleEndedDto
            {
                BattleSessionId = session.Id,
                P1Won = p1Won,
                RulesetVersion = session.RulesetVersion,
                RulesetDigest = session.RulesetDigest,
                P1TotalScore = session.ChallengerTotalScore,
                P2TotalScore = session.OpponentTotalScore,
                P1CorrectCount = session.ChallengerCorrect,
                P2CorrectCount = session.OpponentCorrect,
                TotalRounds = session.CurrentRound,
                XpEarned = 0,
                EloResult = eloP1,
                P2EloResult = eloP2
            };
        }

        // ═══════════════════════════════════════════════════════════
        // PVE – Forfeit (disconnect)
        // ═══════════════════════════════════════════════════════════

        public Task<MatchLifecycleDto?> PausePveBattleAsync(
            int sessionId, int userId, CancellationToken ct = default) =>
            ChangePveLifecycleAsync(sessionId, userId, BattleStatus.Paused, ct);

        public Task<MatchLifecycleDto?> ResumePveBattleAsync(
            int sessionId, int userId, CancellationToken ct = default) =>
            ChangePveLifecycleAsync(sessionId, userId, BattleStatus.InProgress, ct);

        private async Task<MatchLifecycleDto?> ChangePveLifecycleAsync(
            int sessionId,
            int userId,
            BattleStatus targetState,
            CancellationToken ct)
        {
            var session = await _db.BattleSessions
                .Include(s => s.Rounds)
                .FirstOrDefaultAsync(s =>
                    s.Id == sessionId &&
                    s.Type == BattleType.GymBattle &&
                    s.ChallengerUserId == userId, ct);

            if (session is null) return null;
            if (await ExpireAndPersistIfDueAsync(session, ct))
                throw Finalized(session);
            if (MatchLifecycleStateMachine.IsTerminal(session.Status))
                throw Finalized(session);

            if (!MatchLifecycleStateMachine.CanTransition(session.Status, targetState))
                throw new ConflictException(
                    $"Match {session.Id} cannot transition from {MatchVocabulary.ToLifecycleCode(session.Status)} " +
                    $"to {MatchVocabulary.ToLifecycleCode(targetState)}.");

            var changedAtUtc = _timeProvider.UtcNow;
            if (session.Status == BattleStatus.Paused && targetState == BattleStatus.InProgress)
                ResumeRoundClock(session, changedAtUtc);

            session.TransitionTo(targetState, changedAtUtc);
            await _db.SaveChangesAsync(ct);
            return MapLifecycle(session);
        }

        private static void ResumeRoundClock(BattleSession session, DateTime resumedAtUtc)
        {
            if (resumedAtUtc <= session.StateChangedAtUtc)
                return;

            var currentRound = session.Rounds.FirstOrDefault(round =>
                round.RoundIndex == session.CurrentRound &&
                !round.ResolvedAt.HasValue &&
                round.ActivatedAtUtc.HasValue);
            if (currentRound is null) return;

            var activatedAtUtc = currentRound.ActivatedAtUtc!.Value;
            currentRound.ActivatedAtUtc = activatedAtUtc.Add(resumedAtUtc - session.StateChangedAtUtc);
        }

        public async Task ForfeitPveBattleAsync(int userId, CancellationToken ct = default)
        {
            var sessions = await _db.BattleSessions
                .Where(s =>
                    s.Type == BattleType.GymBattle &&
                    (s.Status == BattleStatus.InProgress || s.Status == BattleStatus.Paused) &&
                    s.ChallengerUserId == userId)
                .ToListAsync(ct);

            if (sessions.Count == 0) return;

            foreach (var session in sessions)
            {
                var outcomeAtUtc = _timeProvider.UtcNow;
                session.TransitionTo(BattleStatus.Abandoned, outcomeAtUtc);
                var decision = session.RecordRetryOutcome(BattleRetryOutcomes.Abandoned, outcomeAtUtc);
                if (session.GymLeaderId is int gymId)
                {
                    var progress = await GetOrCreateGymProgressAsync(userId, gymId, ct);
                    progress.TotalAttempts++;
                    progress.RecordBattleOutcome(decision);
                }
            }

            await _db.SaveChangesAsync(ct);

            _logger.LogInformation(
                "PvE session(s) [{Ids}] marked Abandoned – user {U} disconnected",
                string.Join(",", sessions.Select(s => s.Id)), userId);
        }

        private async Task<bool> ExpireAndPersistIfDueAsync(BattleSession session, CancellationToken ct)
        {
            var nowUtc = _timeProvider.UtcNow;
            if (!session.ExpireIfDue(nowUtc)) return false;
            if (session.Type == BattleType.GymBattle && session.GymLeaderId is int gymId)
            {
                var progress = await GetOrCreateGymProgressAsync(
                    session.ChallengerUserId, gymId, ct);
                progress.TotalAttempts++;
                progress.RecordBattleOutcome(
                    BattleRetryPolicy.Decide(BattleRetryOutcomes.Expired, nowUtc));
            }
            await _db.SaveChangesAsync(ct);
            return true;
        }

        private async Task EnsurePveStartAllowedAsync(int userId, int roomId, CancellationToken ct)
        {
            var active = await FindActivePveMatchAsync(userId, ct);
            if (active is not null)
                throw new ActiveMatchExistsException(
                    active.Id, MatchVocabulary.ToLifecycleCode(active.Status));

            var progress = await _db.UserGymProgresses.AsNoTracking()
                .SingleOrDefaultAsync(item => item.UserId == userId && item.GymLeaderId == roomId, ct);
            var nowUtc = _timeProvider.UtcNow;
            if (progress?.RetryAvailableAtUtc is DateTime availableAtUtc && nowUtc < availableAtUtc)
                throw new RoomCooldownActiveException(
                    roomId, availableAtUtc, progress.LastBattleOutcomeCode);
        }

        private Task<BattleSession?> FindActivePveMatchAsync(int userId, CancellationToken ct) =>
            _db.BattleSessions.AsNoTracking()
                .Where(session =>
                    session.ChallengerUserId == userId &&
                    session.Type == BattleType.GymBattle &&
                    (session.Status == BattleStatus.MatchInit ||
                     session.Status == BattleStatus.InProgress ||
                     session.Status == BattleStatus.Paused))
                .OrderByDescending(session => session.StartedAt)
                .ThenByDescending(session => session.Id)
                .FirstOrDefaultAsync(ct);

        private async Task<UserGymProgress> GetOrCreateGymProgressAsync(
            int userId, int gymId, CancellationToken ct)
        {
            var progress = await _db.UserGymProgresses
                .SingleOrDefaultAsync(item => item.UserId == userId && item.GymLeaderId == gymId, ct);
            if (progress is not null) return progress;

            progress = new UserGymProgress
            {
                UserId = userId,
                GymLeaderId = gymId,
                Status = GymStatus.Unlocked
            };
            _db.UserGymProgresses.Add(progress);
            return progress;
        }

        private static MatchAlreadyFinalizedException Finalized(BattleSession session) =>
            new(session.Id, MatchVocabulary.ToLifecycleCode(session.Status));

        private static MatchLifecycleDto MapLifecycle(BattleSession session) => new()
        {
            BattleSessionId = session.Id,
            LifecycleState = MatchVocabulary.ToLifecycleCode(session.Status),
            StateChangedAtUtc = session.StateChangedAtUtc,
            ExpiresAtUtc = session.ExpiresAtUtc
        };

        // ═══════════════════════════════════════════════════════════
        // PVP – Get Rating
        // ═══════════════════════════════════════════════════════════

        public async Task<PvpRatingDto?> GetPvpRatingAsync(int userId, CancellationToken ct = default)
        {
            var user = await _db.Users.FindAsync([userId], ct);
            if (user == null) return null;
            return new PvpRatingDto
            {
                UserId = user.Id,
                Username = user.Username ?? user.Email,
                PvpRating = user.PvpRating,
                PvpWins = user.PvpWins,
                PvpLosses = user.PvpLosses,
                Tier = GetTier(user.PvpRating)
            };
        }

        // ═══════════════════════════════════════════════════════════
        // PVP Helpers
        // ═══════════════════════════════════════════════════════════

        private async Task<PetCombatAssetVerificationResult> ResolveOwnedFormationAsync(
            int userId,
            IReadOnlyList<int>? catalogPetIds,
            BattleType mode,
            CancellationToken ct)
        {
            var validation = BattleFormationPolicy.Validate(catalogPetIds);
            if (!validation.IsValid)
            {
                var (code, message) = validation.Failure switch
                {
                    BattleFormationFailure.SlotCount => (ErrorCodes.FormationSlotCountInvalid,
                        $"Formation must contain exactly {BattleFormationPolicy.RequiredPetCount} pets."),
                    BattleFormationFailure.DuplicatePet => (ErrorCodes.DuplicatePetInFormation,
                        "The same pet cannot occupy more than one formation slot."),
                    _ => (ErrorCodes.PetNotEligible, "Formation contains an invalid pet identifier.")
                };
                throw new BattleFormationException(code, message, mode, validation.InvalidCatalogPetIds);
            }

            var verification = await _petCombatAssetVerifier.VerifyAsync(new VerifyPetCombatAssetsRequest
            {
                UserId = userId,
                MatchMode = mode,
                OrderedCatalogPetIds = catalogPetIds!
            }, ct);
            var missingIds = verification.Failures
                .Where(failure => failure.ReasonCode == PetCombatAssetVerificationPolicy.NotOwned)
                .Select(failure => failure.CatalogPetId)
                .Distinct().OrderBy(id => id).ToArray();
            if (missingIds.Length > 0)
                throw new BattleFormationException(
                    ErrorCodes.PetNotOwned,
                    "One or more selected pets are not owned by the player.",
                    mode,
                    missingIds);

            if (!verification.AllAssetsVerified)
                throw new PetCombatAssetVerificationException(mode, verification.Failures);
            if (verification.EffectComposition is null || verification.ValidUntilUtc <= _timeProvider.UtcNow)
                throw new PetCombatAssetVerificationException(
                    mode,
                    catalogPetIds!.Select(id => new PetCombatAssetFailure(id, "VERIFICATION_EXPIRED")).ToArray());
            return verification;
        }

        private static string ComputeFormationDigest(BattleType mode, IReadOnlyList<VerifiedPetCombatUnit> ownedPets) =>
            BattleFormationPolicy.ComputeDigest(
                mode,
                ownedPets.Select(owned => new BattleFormationMember(
                    owned.OwnershipId,
                    owned.CatalogPetId,
                    owned.Level,
                    owned.StarLevel,
                    owned.AssetVersion)).ToArray());

        private static string GenerateRoomCode()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            return new string(Enumerable.Range(0, 6).Select(_ => chars[_rng.Next(chars.Length)]).ToArray());
        }

        private static string GetTier(int rating) => rating switch
        {
            < 800 => "Bronze",
            < 1000 => "Silver",
            < 1200 => "Gold",
            < 1400 => "Platinum",
            _ => "Diamond"
        };

        private async Task<(PvpEloResultDto P1, PvpEloResultDto P2)> ApplyEloAsync(
            BattleSession session, bool? challengerWon, CancellationToken ct)
        {
            const int K = 32;
            var p1 = await _db.Users.FindAsync([session.ChallengerUserId], ct);
            var p2 = await _db.Users.FindAsync([session.OpponentUserId!.Value], ct);

            var emptyElo = new PvpEloResultDto();
            if (p1 == null || p2 == null) return (emptyElo, emptyElo);

            int oldP1Rating = p1.PvpRating;
            int oldP2Rating = p2.PvpRating;
            string oldP1Tier = GetTier(oldP1Rating);
            string oldP2Tier = GetTier(oldP2Rating);

            double expected1 = 1.0 / (1.0 + Math.Pow(10, (oldP2Rating - oldP1Rating) / 400.0));
            double score1 = challengerWon switch
            {
                true => 1.0,
                false => 0.0,
                null => 0.5
            };
            double score2 = 1.0 - score1;
            double expected2 = 1.0 - expected1;

            int change1 = (int)Math.Round(K * (score1 - expected1));
            int change2 = (int)Math.Round(K * (score2 - expected2));

            p1.PvpRating = Math.Max(0, oldP1Rating + change1);
            p2.PvpRating = Math.Max(0, oldP2Rating + change2);

            if (challengerWon is true) { p1.PvpWins++; p2.PvpLosses++; }
            else if (challengerWon is false) { p2.PvpWins++; p1.PvpLosses++; }

            return (
                new PvpEloResultDto
                {
                    OldRating = oldP1Rating,
                    RatingChange = change1,
                    NewRating = p1.PvpRating,
                    OldTier = oldP1Tier,
                    NewTier = GetTier(p1.PvpRating)
                },
                new PvpEloResultDto
                {
                    OldRating = oldP2Rating,
                    RatingChange = change2,
                    NewRating = p2.PvpRating,
                    OldTier = oldP2Tier,
                    NewTier = GetTier(p2.PvpRating)
                }
            );
        }

        private async Task<List<Vocabulary>> SelectPvpVocabsAsync(
            int p1UserId, int p2UserId, int required, CancellationToken ct)
        {
            int p1Needed = (required + 1) / 2;
            int p2Needed = required - p1Needed;
            var states = new[] { "Learning", "Review", "Mastered" };

            var p1Vocabs = await _db.UserVocabularyProgresses
                .AsNoTracking()
                .Where(uvp => uvp.UserId == p1UserId && states.Contains(uvp.MemoryState))
                .Include(uvp => uvp.Vocabulary)
                .OrderBy(_ => Guid.NewGuid())
                .Take(p1Needed)
                .Select(uvp => uvp.Vocabulary!)
                .ToListAsync(ct);

            var p2Vocabs = await _db.UserVocabularyProgresses
                .AsNoTracking()
                .Where(uvp => uvp.UserId == p2UserId && states.Contains(uvp.MemoryState))
                .Include(uvp => uvp.Vocabulary)
                .OrderBy(_ => Guid.NewGuid())
                .Take(p2Needed)
                .Select(uvp => uvp.Vocabulary!)
                .ToListAsync(ct);

            // Fallback nếu thiếu
            var taken = p1Vocabs.Select(v => v.Id).ToHashSet();
            if (p1Vocabs.Count < p1Needed)
            {
                var fill = await _db.Vocabularies.AsNoTracking()
                    .Where(v => !taken.Contains(v.Id))
                    .OrderBy(_ => Guid.NewGuid()).Take(p1Needed - p1Vocabs.Count).ToListAsync(ct);
                p1Vocabs.AddRange(fill);
            }

            taken = p2Vocabs.Select(v => v.Id).Union(taken).ToHashSet();
            if (p2Vocabs.Count < p2Needed)
            {
                var fill = await _db.Vocabularies.AsNoTracking()
                    .Where(v => !taken.Contains(v.Id))
                    .OrderBy(_ => Guid.NewGuid()).Take(p2Needed - p2Vocabs.Count).ToListAsync(ct);
                p2Vocabs.AddRange(fill);
            }

            var combined = p1Vocabs.Concat(p2Vocabs)
                .DistinctBy(vocabulary => vocabulary.Id)
                .OrderBy(_ => Guid.NewGuid())
                .Take(required)
                .ToList();
            if (combined.Count < required)
            {
                var combinedIds = combined.Select(vocabulary => vocabulary.Id).ToHashSet();
                var fill = await _db.Vocabularies.AsNoTracking()
                    .Where(vocabulary => !combinedIds.Contains(vocabulary.Id))
                    .OrderBy(_ => Guid.NewGuid())
                    .Take(required - combined.Count)
                    .ToListAsync(ct);
                combined.AddRange(fill);
            }
            return combined;
        }

        // ═══════════════════════════════════════════════════════════
        // HISTORY & LOBBY QUERIES
        // ═══════════════════════════════════════════════════════════

        public async Task<BattleHistoryPageDto> GetBattleHistoryAsync(
            int userId, WordSoul.Domain.Enums.BattleType? type, int? gymLeaderId, int page = 1, int pageSize = 20, CancellationToken ct = default)
        {
            var query = _db.BattleSessions
                .Include(s => s.ChallengerUser)
                .Include(s => s.OpponentUser)
                .Include(s => s.GymLeader)
                .Where(s => s.ChallengerUserId == userId || s.OpponentUserId == userId)
                .AsQueryable();

            if (type.HasValue)
            {
                query = query.Where(s => s.Type == type.Value);
            }

            if (gymLeaderId.HasValue)
            {
                query = query.Where(s => s.GymLeaderId == gymLeaderId.Value);
            }

            var totalCount = await query.CountAsync(ct);

            var sessions = await query
                .OrderByDescending(s => s.StartedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            var result = new List<BattleHistoryEntryDto>();
            foreach (var s in sessions)
            {
                bool isP1 = s.ChallengerUserId == userId;
                string opponentName = "";
                if (s.Type == BattleType.GymBattle)
                {
                    opponentName = s.GymLeader?.Name ?? "Gym Leader";
                }
                else
                {
                    var opp = isP1 ? s.OpponentUser : s.ChallengerUser;
                    opponentName = opp?.Username ?? opp?.Email ?? "Opponent";
                }

                bool currentUserWon = false;
                if (s.Status is BattleStatus.Victory or BattleStatus.Defeat && s.ChallengerWon.HasValue)
                {
                    currentUserWon = isP1 ? s.ChallengerWon.Value : !s.ChallengerWon.Value;
                }

                result.Add(new BattleHistoryEntryDto
                {
                    SessionId = s.Id,
                    MatchMode = MatchVocabulary.ToModeCode(s.Type),
                    LifecycleState = MatchVocabulary.ToLifecycleCode(s.Status),
                    RulesetVersion = s.RulesetVersion,
                    RulesetDigest = s.RulesetDigest,
                    StartedAt = s.StartedAt,
                    CompletedAt = s.CompletedAt,
                    TotalQuestions = s.TotalQuestions,
                    CurrentRound = s.CurrentRound,
                    ChallengerUserId = s.ChallengerUserId,
                    ChallengerUsername = s.ChallengerUser?.Username ?? s.ChallengerUser?.Email ?? s.ChallengerUserId.ToString(),
                    ChallengerCorrect = s.ChallengerCorrect,
                    ChallengerTotalScore = s.ChallengerTotalScore,
                    OpponentUserId = s.OpponentUserId,
                    OpponentName = opponentName,
                    OpponentCorrect = s.OpponentCorrect,
                    OpponentTotalScore = s.OpponentTotalScore,
                    ChallengerWon = s.ChallengerWon,
                    IsCurrentUserP1 = isP1,
                    CurrentUserWon = currentUserWon
                });
            }

            return new BattleHistoryPageDto
            {
                Items = result,
                TotalCount = totalCount,
                PageNumber = page,
                PageSize = pageSize
            };
        }

        public async Task<BattleHistoryDetailDto?> GetBattleHistoryDetailAsync(
            int sessionId, int userId, CancellationToken ct = default)
        {
            var s = await _db.BattleSessions
                .Include(x => x.ChallengerUser)
                .Include(x => x.OpponentUser)
                .Include(x => x.GymLeader)
                .Include(x => x.Rounds).ThenInclude(r => r.Vocabulary)
                .Include(x => x.PetStates)
                .FirstOrDefaultAsync(x => x.Id == sessionId && (x.ChallengerUserId == userId || x.OpponentUserId == userId), ct);

            if (s == null) return null;

            bool isP1 = s.ChallengerUserId == userId;
            string opponentName = "";
            if (s.Type == BattleType.GymBattle)
            {
                opponentName = s.GymLeader?.Name ?? "Gym Leader";
            }
            else
            {
                var opp = isP1 ? s.OpponentUser : s.ChallengerUser;
                opponentName = opp?.Username ?? opp?.Email ?? "Opponent";
            }

            bool currentUserWon = false;
            if (s.Status is BattleStatus.Victory or BattleStatus.Defeat && s.ChallengerWon.HasValue)
            {
                currentUserWon = isP1 ? s.ChallengerWon.Value : !s.ChallengerWon.Value;
            }

            var p1Pets = s.PetStates.Where(p => p.PlayerIndex == 1).OrderBy(p => p.SlotIndex)
                .Select(p => new PetHistoryDto
                {
                    DisplayName = p.DisplayName,
                    ImageUrl = p.ImageUrl,
                    PetType = p.PetType.ToString(),
                    SecondaryPetType = p.SecondaryPetType?.ToString(),
                    MaxHp = p.MaxHp,
                    CurrentHp = p.CurrentHp,
                    IsFainted = p.IsFainted
                }).ToList();

            var p2Pets = s.PetStates.Where(p => p.PlayerIndex == 2).OrderBy(p => p.SlotIndex)
                .Select(p => new PetHistoryDto
                {
                    DisplayName = p.DisplayName,
                    ImageUrl = p.ImageUrl,
                    PetType = p.PetType.ToString(),
                    SecondaryPetType = p.SecondaryPetType?.ToString(),
                    MaxHp = p.MaxHp,
                    CurrentHp = p.CurrentHp,
                    IsFainted = p.IsFainted
                }).ToList();

            var detail = new BattleHistoryDetailDto
            {
                SessionId = s.Id,
                MatchMode = MatchVocabulary.ToModeCode(s.Type),
                LifecycleState = MatchVocabulary.ToLifecycleCode(s.Status),
                RulesetVersion = s.RulesetVersion,
                RulesetDigest = s.RulesetDigest,
                StartedAt = s.StartedAt,
                CompletedAt = s.CompletedAt,
                ChallengerWon = s.ChallengerWon,
                IsCurrentUserP1 = isP1,
                CurrentUserWon = currentUserWon,
                P1 = new PlayerHistoryDetailDto
                {
                    UserId = s.ChallengerUserId,
                    Name = s.ChallengerUser?.Username ?? s.ChallengerUser?.Email ?? s.ChallengerUserId.ToString(),
                    CorrectCount = s.ChallengerCorrect,
                    TotalScore = s.ChallengerTotalScore,
                    SelectedPets = p1Pets
                },
                P2 = new PlayerHistoryDetailDto
                {
                    UserId = s.OpponentUserId,
                    Name = opponentName,
                    CorrectCount = s.OpponentCorrect,
                    TotalScore = s.OpponentTotalScore,
                    SelectedPets = p2Pets
                },
                Rounds = s.Rounds.OrderBy(r => r.RoundIndex).Select(r => new RoundHistoryDetailDto
                {
                    RoundIndex = r.RoundIndex,
                    Word = r.Vocabulary?.Word ?? "",
                    Meaning = r.Vocabulary?.Meaning ?? "",
                    Pronunciation = r.Vocabulary?.Pronunciation,
                    P1Answer = r.P1Answer,
                    P1Correct = r.P1Correct,
                    P1AnswerMs = r.P1AnswerMs,
                    P1Score = r.P1Score,
                    P2Answer = r.P2Answer,
                    P2Correct = r.P2Correct,
                    P2AnswerMs = r.P2AnswerMs,
                    P2Score = r.P2Score,
                    DamageDealt = r.DamageDealt,
                    DamagedPlayer = r.DamagedPlayer,
                    TypeMultiplier = r.TypeMultiplier
                }).ToList()
            };

            return detail;
        }

        public async Task<List<PvpLobbyRoomDto>> GetWaitingPvpRoomsAsync(CancellationToken ct = default)
        {
            var nowUtc = _timeProvider.UtcNow;
            var sessions = await _db.BattleSessions
                .Include(s => s.ChallengerUser)
                .Where(s => s.Type == BattleType.PvP && s.Status == BattleStatus.MatchInit && s.ExpiresAtUtc > nowUtc)
                .OrderByDescending(s => s.StartedAt)
                .ToListAsync(ct);

            var result = new List<PvpLobbyRoomDto>();
            foreach (var s in sessions)
            {
                result.Add(new PvpLobbyRoomDto
                {
                    SessionId = s.Id,
                    RoomCode = s.RoomCode ?? "",
                    HostUserId = s.ChallengerUserId,
                    HostUsername = s.ChallengerUser?.Username ?? s.ChallengerUser?.Email ?? s.ChallengerUserId.ToString(),
                    HostRating = s.ChallengerUser?.PvpRating ?? 1000,
                    CreatedAt = s.StartedAt
                });
            }

            return result;
        }

        public async Task<List<PvpLeaderboardEntryDto>> GetPvpLeaderboardAsync(int top = 50, CancellationToken ct = default)
        {
            var entries = await _db.Users
                .OrderByDescending(u => u.PvpRating)
                .ThenByDescending(u => u.PvpWins)
                .Take(top)
                .Select(u => new PvpLeaderboardEntryDto
                {
                    UserId = u.Id,
                    UserName = u.Username ?? u.Email,
                    AvatarUrl = u.AvatarUrl,
                    PvpRating = u.PvpRating,
                    Wins = u.PvpWins,
                    Losses = u.PvpLosses
                })
                .ToListAsync(ct);

            for (int i = 0; i < entries.Count; i++)
            {
                entries[i].Rank = i + 1;
            }

            return entries;
        }
    }
}

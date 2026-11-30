import { useEffect, useRef, useState } from "react";
import { motion, AnimatePresence, easeInOut } from "framer-motion";
import { useTranslation } from "react-i18next";
import type {
  CompleteLearningSessionResponseDto,
  CompleteReviewSessionResponseDto,
} from "../../../types/LearningSessionDto";
import type { PetDuplicateResolutionResultDto } from "../../../types/PetDto";
import { resolvePetDuplicateClaim } from "../../../services/pet";
import { translatePetRarity, translatePetType } from "../../../shared/utils/i18nBridge";
import { resolvePetScreenOutcome } from "./petScreenSummary";

interface PetScreenProps {
  showRewardAnimation: boolean;
  captureComplete: boolean;
  setCaptureComplete: (value: boolean) => void;
  encounteredPet: { id: number; name: string; imageUrl: string } | null;
  userPet: { id: number; name: string; imageUrl: string } | null;
  sessionData: CompleteLearningSessionResponseDto | CompleteReviewSessionResponseDto | null;
  mode: "learning" | "review";
  handleCloseReward: () => void;
  catchRate: number;
  // kept for interface compatibility; no longer used for battle
  showBattleAnimation: boolean;
  isAnswerCorrect: boolean | null;
}

const PetScreen: React.FC<PetScreenProps> = ({
  showRewardAnimation,
  captureComplete,
  setCaptureComplete,
  encounteredPet,
  userPet,
  sessionData,
  mode,
  handleCloseReward,
}) => {
  const { t } = useTranslation("learning");

  const duplicateClaimId =
    mode === "learning" && sessionData && "petDuplicateClaimId" in sessionData
      ? sessionData.petDuplicateClaimId ?? null
      : null;
  const duplicateActions =
    mode === "learning" &&
    sessionData &&
    "petDuplicateActions" in sessionData &&
    Array.isArray(sessionData.petDuplicateActions) &&
    sessionData.petDuplicateActions.length > 0
      ? sessionData.petDuplicateActions
      : ["STAR_PROGRESS", "KEEP_VARIANT", "GROWTH_MATERIAL"];

  const [resolvingAction, setResolvingAction] = useState<string | null>(null);
  const [duplicateResult, setDuplicateResult] =
    useState<PetDuplicateResolutionResultDto | null>(null);
  const [duplicateError, setDuplicateError] = useState<string | null>(null);
  const operationIdsRef = useRef<Record<string, string>>({});

  useEffect(() => {
    setResolvingAction(null);
    setDuplicateResult(null);
    setDuplicateError(null);
    operationIdsRef.current = {};
  }, [duplicateClaimId]);

  const handleResolveDuplicate = async (action: string) => {
    if (!duplicateClaimId || resolvingAction || duplicateResult) return;
    setResolvingAction(action);
    setDuplicateError(null);
    try {
      const existingOpId = operationIdsRef.current[action];
      const operationId = existingOpId ?? crypto.randomUUID();
      operationIdsRef.current[action] = operationId;
      const res = await resolvePetDuplicateClaim(duplicateClaimId, action, operationId);
      setDuplicateResult(res);
    } catch {
      setDuplicateError(t("pet_screen.duplicate_resolve_error"));
    } finally {
      setResolvingAction(null);
    }
  };

  // Resolve which pet to show during end animation
  const getEndPet = () => {
    if (encounteredPet) return encounteredPet;
    if (mode === "review") {
      return userPet;
    }
    return null;
  };

  const endPet = getEndPet();

  if (!showRewardAnimation || !sessionData) return null;

  const outcome = resolvePetScreenOutcome(mode, sessionData);
  const outcomeText =
    outcome.key === null
      ? outcome.rawText
      : "params" in outcome
        ? t(outcome.key, outcome.params)
        : t(outcome.key);

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center p-4"
      style={{ backgroundColor: "rgba(10, 12, 18, 0.58)" }}
    >
      <AnimatePresence>
        <motion.div
          className="flex flex-col items-center justify-center text-center w-full h-full"
          initial={{ opacity: 0 }}
          animate={{ opacity: 1 }}
          exit={{ opacity: 0 }}
          transition={{ duration: 0.4 }}
        >
          {/* ── Catch animation (Pokeball) ── */}
          {mode === "learning" &&
            "isPetRewardGranted" in sessionData &&
            sessionData.petId &&
            sessionData.isPetRewardGranted &&
            !captureComplete ? (
            <motion.div
              className="double-ink rounded-lg px-8 py-7 flex flex-col items-center"
              initial={{ scale: 0 }}
              animate={{
                scale: 1,
                rotate: [0, -10, 10, -10, 0, 10, -10, 0],
              }}
              transition={{
                scale: { duration: 0.6 },
                rotate: {
                  times: [0, 0.2, 0.4, 0.6, 0.7, 0.8, 0.9, 1],
                  duration: 3.5,
                },
              }}
              onAnimationComplete={() => setCaptureComplete(true)}
            >
              <img
                src="https://res.cloudinary.com/dqpkxxzaf/image/upload/v1757509182/pokeball-sprite-png_4945371_nm8b89.png"
                alt={t("pet_screen.capturing_alt")}
                className="w-20 h-20 pixel-art mb-3"
              />
              <p className="text-sm font-pixel font-bold" style={{ color: "var(--ws-ink)" }}>
                {t("pet_screen.sealing", { name: sessionData.petName })}
              </p>
              <audio
                autoPlay
                src="https://res.cloudinary.com/dqpkxxzaf/video/upload/v1757509871/06-caught-a-pokemon_a3r9h1.mp3"
              />
            </motion.div>

          ) : mode === "learning" &&
            "isPetRewardGranted" in sessionData &&
            sessionData.petId &&
            !sessionData.isPetRewardGranted &&
            !sessionData.isPetAlreadyOwned &&
            !captureComplete ? (
            <motion.div
              className="double-ink rounded-lg px-8 py-6 flex flex-col items-center"
              initial={{ scale: 1, y: 0, opacity: 1 }}
              animate={{ scale: 0.5, y: -240, opacity: 0 }}
              transition={{ duration: 2, ease: easeInOut }}
              onAnimationComplete={() => setCaptureComplete(true)}
            >
              <img
                src={`https://img.pokemondb.net/sprites/black-white/anim/normal/${endPet?.name?.toLowerCase() ?? "pikachu"}.gif`}
                alt={endPet?.name ?? t("pet_screen.creature_fallback")}
                className="w-36 h-36 object-contain pixel-art mb-2"
                onError={(e) => {
                  e.currentTarget.src = endPet?.imageUrl ?? "";
                }}
              />
              <p className="text-sm font-pixel font-bold" style={{ color: "var(--ws-crimson)" }}>
                {t("pet_screen.left_area", { name: endPet?.name ?? t("pet_screen.creature_fallback") })}
              </p>
              <audio
                autoPlay
                src="https://res.cloudinary.com/dqpkxxzaf/video/upload/v1758225103/pokemon-red_blue_yellow-run-away-sound-effect-1_g4iona.mp3"
              />
            </motion.div>
          ) : mode === "review" && !captureComplete ? (
            <motion.div
              className="double-ink rounded-lg px-8 py-6 flex flex-col items-center"
              initial={{ scale: 0.8, opacity: 0 }}
              animate={{ scale: [1, 1.2, 1, 1.2, 1], y: [0, -15, 0, -15, 0], opacity: 1 }}
              transition={{ duration: 2 }}
              onAnimationComplete={() => setCaptureComplete(true)}
            >
              <img
                src={
                  endPet?.name
                    ? `https://img.pokemondb.net/sprites/black-white/anim/normal/${endPet.name.toLowerCase()}.gif`
                    : ""
                }
                alt={endPet?.name ?? t("pet_screen.creature_fallback")}
                className="w-36 h-36 object-contain pixel-art mb-2"
                onError={(e) => {
                  e.currentTarget.src = endPet?.imageUrl ?? "";
                }}
              />
              <p className="text-sm font-pixel font-bold" style={{ color: "var(--ws-emerald)" }}>
                {endPet ? t("pet_screen.full_pet", { name: endPet.name }) : t("pet_screen.full_generic")}
              </p>
              <audio
                autoPlay
                src="https://res.cloudinary.com/dqpkxxzaf/video/upload/v1757509871/06-caught-a-pokemon_a3r9h1.mp3"
              />
            </motion.div>
          ) : (
            /* ── Reward Summary ── */
            <motion.div
              className="double-ink flex flex-col items-center justify-center text-center p-7 sm:p-8 rounded-lg w-11/12 max-w-lg"
              initial={{ scale: 0.8, opacity: 0 }}
              animate={{ scale: 1, opacity: 1 }}
              transition={{ duration: 0.4, type: "spring" }}
            >
              {mode === "review" && endPet && (
                <motion.div
                  className="ledger-box flex flex-col items-center space-y-2 mb-5 p-4 rounded w-full border"
                  style={{ borderColor: "var(--ws-emerald)" }}
                  initial={{ scale: 0 }}
                  animate={{ scale: 1 }}
                  transition={{ delay: 0.4, type: "spring" }}
                >
                  <img
                    src={
                      endPet.name
                        ? `https://img.pokemondb.net/sprites/black-white/anim/normal/${endPet.name.toLowerCase()}.gif`
                        : ""
                    }
                    alt={endPet.name}
                    className="w-28 h-28 object-contain pixel-art rounded"
                    onError={(e) => {
                      e.currentTarget.src = endPet.imageUrl ?? "";
                    }}
                  />
                  <h3 className="font-pixel font-bold text-base" style={{ color: "var(--ws-emerald)" }}>
                    {endPet.name}
                  </h3>
                  <p className="text-xs text-center font-noto" style={{ color: "var(--ws-ink-muted)" }}>
                    {t("pet_screen.review_done_title")}
                  </p>
                </motion.div>
              )}

              <motion.h2
                className="text-xl sm:text-2xl font-pixel font-bold mb-4"
                style={{
                  color: outcome.tone === "crimson" ? "var(--ws-crimson)" : "var(--ws-ink)",
                }}
                initial={{ y: 20, opacity: 0 }}
                animate={{ y: 0, opacity: 1 }}
              >
                {outcomeText}
              </motion.h2>

              {/* Pet reward / duplicate display */}
              {mode === "learning" &&
                "isPetRewardGranted" in sessionData &&
                sessionData.petId &&
                (sessionData.isPetRewardGranted || sessionData.isPetAlreadyOwned) && (
                  <motion.div
                    className="ledger-box flex flex-col items-center space-y-2 mb-5 p-4 rounded border w-full"
                    style={{ borderColor: "var(--ws-brass)" }}
                    initial={{ scale: 0, rotate: 180 }}
                    animate={{ scale: 1, rotate: 0 }}
                    transition={{ delay: 0.4, type: "spring" }}
                  >
                    <img
                      src={`https://img.pokemondb.net/sprites/black-white/anim/normal/${endPet?.name?.toLowerCase()}.gif`}
                      alt={sessionData.petName}
                      className="w-28 h-28 object-contain pixel-art rounded border p-1 bg-[var(--ws-paper)]"
                      style={{ borderColor: "var(--ws-brass)" }}
                      onError={(e) => {
                        e.currentTarget.src = endPet?.imageUrl ?? "";
                      }}
                    />
                    <h3 className="font-pixel font-bold text-base" style={{ color: "var(--ws-brass)" }}>
                      {sessionData.petName}
                    </h3>
                    <div className="text-xs font-noto space-y-0.5 text-center" style={{ color: "var(--ws-ink-muted)" }}>
                      <p>{t("pet_screen.type_label")} {translatePetType(sessionData.petType)}</p>
                      <p>{t("pet_screen.rarity_label")} {translatePetRarity(sessionData.petRarity)}</p>
                    </div>
                  </motion.div>
                )}

              {/* Duplicate Pet Resolution Choices */}
              {mode === "learning" &&
                "isPetAlreadyOwned" in sessionData &&
                sessionData.isPetAlreadyOwned &&
                duplicateClaimId && (
                  <div
                    className="ledger-box w-full p-3.5 rounded border mb-5 text-left space-y-2.5"
                    style={{
                      borderColor: "var(--ws-brass)",
                      backgroundColor: "var(--ws-paper-alt)",
                    }}
                  >
                    {!duplicateResult ? (
                      <>
                        <p className="text-xs font-noto font-medium" style={{ color: "var(--ws-ink)" }}>
                          {t("pet_screen.duplicate_prompt")}
                        </p>
                        <div className="grid grid-cols-1 gap-2">
                          {duplicateActions.map((action) => (
                            <button
                              key={action}
                              type="button"
                              onClick={() => handleResolveDuplicate(action)}
                              disabled={resolvingAction !== null}
                              className="w-full px-3 py-2 rounded border text-left font-pixel text-xs font-bold transition-colors cursor-pointer disabled:opacity-50"
                              style={{
                                borderColor: "var(--ws-border)",
                                backgroundColor: "var(--ws-paper)",
                                color: "var(--ws-ink)",
                              }}
                            >
                              {resolvingAction === action
                                ? t("pet_screen.duplicate_resolving")
                                : t(`pet_screen.duplicate_actions.${action}`, { defaultValue: action })}
                            </button>
                          ))}
                        </div>
                        {duplicateError && (
                          <p className="text-xs font-noto" style={{ color: "var(--ws-crimson)" }}>
                            {duplicateError}
                          </p>
                        )}
                      </>
                    ) : (
                      <div className="text-center space-y-1">
                        <p className="font-pixel text-xs font-bold" style={{ color: "var(--ws-emerald)" }}>
                          {t("pet_screen.duplicate_resolved", {
                            label: t(`pet_screen.duplicate_actions.${duplicateResult.action}`, {
                              defaultValue: duplicateResult.action,
                            }),
                            amount: duplicateResult.amount,
                          })}
                        </p>
                        {duplicateResult.starLevelBefore != null &&
                          duplicateResult.starLevelAfter != null &&
                          duplicateResult.starLevelAfter > duplicateResult.starLevelBefore && (
                            <p className="text-xs font-noto font-semibold" style={{ color: "var(--ws-brass)" }}>
                              {t("pet_screen.duplicate_star_up", {
                                before: duplicateResult.starLevelBefore,
                                after: duplicateResult.starLevelAfter,
                              })}
                            </p>
                          )}
                      </div>
                    )}
                  </div>
                )}

              {/* Effort Compensation & Pity Catch notice when Pet fled */}
              {mode === "learning" &&
                "growthMaterialEarned" in sessionData &&
                (sessionData.growthMaterialEarned ?? 0) > 0 && (
                  <motion.div
                    className="ledger-box w-full p-3.5 rounded border mb-5 text-left space-y-1"
                    style={{
                      borderColor: "var(--ws-brass)",
                      backgroundColor: "var(--ws-paper-alt)",
                    }}
                    initial={{ opacity: 0, y: 10 }}
                    animate={{ opacity: 1, y: 0 }}
                    transition={{ delay: 0.35 }}
                  >
                    <p className="font-pixel text-xs font-bold" style={{ color: "var(--ws-brass)" }}>
                      {t("pet_screen.effort_compensation_title")}
                    </p>
                    <p className="font-noto text-xs font-medium" style={{ color: "var(--ws-ink)" }}>
                      {t("pet_screen.effort_compensation_material", {
                        amount: sessionData.growthMaterialEarned ?? 0,
                        balance: sessionData.currentGrowthMaterialBalance ?? 0,
                      })}
                    </p>
                    {(sessionData.nextPityCatchBonus ?? 0) > 0 && (
                      <p className="font-noto text-xs" style={{ color: "var(--ws-emerald)" }}>
                        {t("pet_screen.effort_compensation_pity", {
                          pityPercent: Math.round((sessionData.nextPityCatchBonus ?? 0) * 100),
                        })}
                      </p>
                    )}
                  </motion.div>
                )}

              {/* Rewards */}
              <div className="space-y-1 mb-5">
                <motion.p
                  className="font-pixel font-bold"
                  style={{ color: "var(--ws-emerald)" }}
                  initial={{ opacity: 0 }}
                  animate={{ opacity: 1 }}
                  transition={{ delay: 0.2 }}
                >
                  {t("pet_screen.xp_earned", { xp: sessionData.xpEarned })}
                </motion.p>
                {mode === "review" && "apEarned" in sessionData && (
                  <motion.p
                    className="font-pixel font-bold"
                    style={{ color: "var(--ws-soul)" }}
                    initial={{ opacity: 0 }}
                    animate={{ opacity: 1 }}
                    transition={{ delay: 0.3 }}
                  >
                    {t("pet_screen.ap_earned", { ap: sessionData.apEarned })}
                  </motion.p>
                )}
              </div>

              <motion.button
                onClick={handleCloseReward}
                className="px-8 py-2.5 rounded text-white font-pixel font-bold border-2 transition-opacity hover:opacity-90 custom-cursor"
                style={{
                  backgroundColor: "var(--ws-emerald)",
                  borderColor: "var(--ws-border)",
                }}
                whileHover={{ scale: 1.03 }}
                whileTap={{ scale: 0.96 }}
                initial={{ y: 20, opacity: 0 }}
                animate={{ y: 0, opacity: 1 }}
                transition={{ delay: 0.7 }}
              >
                {t("pet_screen.finish_btn")}
              </motion.button>
            </motion.div>
          )}
        </motion.div>
      </AnimatePresence>
    </div>
  );
};

export default PetScreen;
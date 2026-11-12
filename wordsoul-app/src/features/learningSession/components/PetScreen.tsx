import { motion, AnimatePresence, easeInOut } from "framer-motion";
import type {
  CompleteLearningSessionResponseDto,
  CompleteReviewSessionResponseDto,
} from "../../../types/LearningSessionDto";

interface PetScreenProps {
  showRewardAnimation: boolean;
  captureComplete: boolean;
  setCaptureComplete: (value: boolean) => void;
  encounteredPet: { id: number; name: string; imageUrl: string } | null;
  userPet: { id: number; name: string; imageUrl: string } | null;
  sessionData: CompleteLearningSessionResponseDto | CompleteReviewSessionResponseDto | null;
  mode: "learning" | "review";
  petId?: number;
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
  petId,
  handleCloseReward,
}) => {
  // Resolve which pet to show during end animation
  const getEndPet = () => {
    if (encounteredPet) return encounteredPet;
    if (mode === "review") {
      return userPet || {
        id: petId || 0,
        name: "Zapdos",
        imageUrl:
          "https://img.pokemondb.net/sprites/black-white/anim/normal/charizard.gif",
      };
    }
    return null;
  };

  const endPet = getEndPet();

  const getMessage = () => {
    if (mode === "learning" && sessionData && "isPetAlreadyOwned" in sessionData) {
      if (sessionData.isPetAlreadyOwned) return "Bạn đã sở hữu sinh vật này.";
      if (sessionData.isPetRewardGranted)
        return `Đã thu phục thành công ${sessionData.petName}.`;
      return `${sessionData.petName} đã rời khỏi vùng thực địa.`;
    }
    return sessionData?.message || "Hoàn thành phiên học.";
  };

  if (!showRewardAnimation || !sessionData) return null;

  return (
    <div
      className="fixed inset-0 z-40 flex items-center justify-center p-4"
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
                alt="Linh cầu thu phục"
                className="w-20 h-20 pixel-art mb-3"
              />
              <p className="text-sm font-pixel font-bold" style={{ color: "var(--ws-ink)" }}>
                Đang ghi ấn {sessionData.petName}...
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
                alt={endPet?.name ?? "Sinh vật"}
                className="w-36 h-36 object-contain pixel-art mb-2"
                onError={(e) => {
                  e.currentTarget.src = endPet?.imageUrl ?? "";
                }}
              />
              <p className="text-sm font-pixel font-bold" style={{ color: "var(--ws-crimson)" }}>
                {endPet?.name ?? "Sinh vật"} đã rời đi.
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
                alt={endPet?.name ?? "Sinh vật"}
                className="w-36 h-36 object-contain pixel-art mb-2"
                onError={(e) => {
                  e.currentTarget.src = endPet?.imageUrl ?? "";
                }}
              />
              <p className="text-sm font-pixel font-bold" style={{ color: "var(--ws-emerald)" }}>
                {endPet ? `${endPet.name} đã no nê.` : "Sinh vật đã no nê."}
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
              {mode === "learning" &&
                !("isPetRewardGranted" in sessionData && sessionData.isPetRewardGranted) && (
                  <motion.p
                    className="font-pixel font-bold mb-3 text-sm"
                    style={{ color: "var(--ws-crimson)" }}
                    initial={{ scale: 0.8, opacity: 0 }}
                    animate={{ scale: 1, opacity: 1 }}
                  >
                    {"petName" in sessionData && sessionData.petName
                      ? `${sessionData.petName} đã rời khỏi vùng thực địa.`
                      : "Chưa thu phục thêm sinh vật mới"}
                  </motion.p>
                )}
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
                    Hoàn tất đồng hành và bổ sung năng lượng
                  </p>
                </motion.div>
              )}

              <motion.h2
                className="text-xl sm:text-2xl font-pixel font-bold mb-4"
                style={{ color: "var(--ws-ink)" }}
                initial={{ y: 20, opacity: 0 }}
                animate={{ y: 0, opacity: 1 }}
              >
                {getMessage()}
              </motion.h2>

              {/* Pet reward display */}
              {mode === "learning" &&
                "isPetRewardGranted" in sessionData &&
                sessionData.petId &&
                sessionData.isPetRewardGranted && (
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
                      <p>Hệ: {sessionData.petType}</p>
                      <p>Độ hiếm: {sessionData.petRarity}</p>
                    </div>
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
                  Kinh nghiệm: +{sessionData.xpEarned}
                </motion.p>
                {mode === "review" && "apEarned" in sessionData && (
                  <motion.p
                    className="font-pixel font-bold"
                    style={{ color: "var(--ws-soul)" }}
                    initial={{ opacity: 0 }}
                    animate={{ opacity: 1 }}
                    transition={{ delay: 0.3 }}
                  >
                    Điểm nâng cấp: +{sessionData.apEarned}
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
                Kết thúc
              </motion.button>
            </motion.div>
          )}
        </motion.div>
      </AnimatePresence>
    </div>
  );
};

export default PetScreen;
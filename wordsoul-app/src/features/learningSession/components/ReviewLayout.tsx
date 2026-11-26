import React, { useState, useCallback, useRef, useEffect, useImperativeHandle, forwardRef } from "react";
import { motion, AnimatePresence } from "framer-motion";
import type { Variants } from "framer-motion";
import { useTranslation } from "react-i18next";
import type { TFunction } from "i18next";
import GameScreen from "./GameScreen";
import AnswerScreen from "./AnswerScreen";
import type { AnswerSubmissionResult, QuizQuestionDto } from "../../../types/LearningSessionDto";

// ─────────────────────────────────────────────────────────────────────────────
// Gen 5 sprite URL helpers
// pokemondb hosts: animated (front/back) + static (front/back)
// ─────────────────────────────────────────────────────────────────────────────
const SPRITE_BASE = "https://img.pokemondb.net/sprites/black-white";

/**
 * Build a Gen-5 sprite URL from a pokemon name.
 * @param name   e.g. "bulbasaur"
 * @param facing "front" | "back"
 * @param animated  true = animated GIF, false = static PNG
 */
function gen5Sprite(name: string, facing: "front" | "back" = "front", animated = true): string {
    const slug = name.toLowerCase().replace(/[^a-z0-9-]/g, "-");
    if (animated) {
        return `${SPRITE_BASE}/anim/${facing === "back" ? "back/normal" : "normal"}/${slug}.gif`;
    }
    return `${SPRITE_BASE}/${facing === "back" ? "back" : "normal"}/${slug}.png`;
}

// ─────────────────────────────────────────────────────────────────────────────
// Three berry SVG variants (Oran = blue, Sitrus = yellow, Pecha = pink)
// Swap src props to real image paths once assets are ready.
// ─────────────────────────────────────────────────────────────────────────────
type BerryType = "oran" | "sitrus" | "pecha";

const BERRY_SRCS: Record<BerryType, string> = {
    oran: "https://res.cloudinary.com/dqpkxxzaf/image/upload/v1773418354/Grid_Oran_Berry_sfv4dd.png",
    sitrus: "https://res.cloudinary.com/dqpkxxzaf/image/upload/v1773418324/Grid_Sitrus_Berry_hu699y.png",
    pecha: "https://res.cloudinary.com/dqpkxxzaf/image/upload/v1773418354/Grid_Occa_Berry_drgsnw.png",
};

const BERRY_TYPES: BerryType[] = ["oran", "sitrus", "pecha"];

function randomBerry(): BerryType {
    return BERRY_TYPES[Math.floor(Math.random() * BERRY_TYPES.length)];
}

const BerrySvg: React.FC<{ type: BerryType; size?: number }> = ({ type, size = 28 }) => {
    const cfg: Record<BerryType, { body: string; shine: string; leaf: string }> = {
        oran: { body: "#4a9edd", shine: "#93c7f4", leaf: "#3bb34a" },
        sitrus: { body: "#f5c518", shine: "#fae07a", leaf: "#5acc5a" },
        pecha: { body: "#e85d75", shine: "#f4a0b0", leaf: "#3bb34a" },
    };
    const { body, shine, leaf } = cfg[type];
    return (
        <svg width={size} height={size} viewBox="0 0 28 28" fill="none">
            <ellipse cx="14" cy="17" rx="9" ry="9" fill={body} />
            <ellipse cx="10.5" cy="13.5" rx="3" ry="2" fill={shine} opacity="0.7" />
            <ellipse cx="13" cy="8" rx="3.5" ry="5.5" fill={leaf} transform="rotate(-18 13 8)" />
            <ellipse cx="16" cy="7.5" rx="2.8" ry="5" fill="#5acc5a" transform="rotate(14 16 7.5)" />
            <line x1="14" y1="10.5" x2="14" y2="6.5" stroke="#5a3a1a" strokeWidth="1.5" strokeLinecap="round" />
        </svg>
    );
};

// ─────────────────────────────────────────────────────────────────────────────
// Types
// ─────────────────────────────────────────────────────────────────────────────
export type PetMood = "idle" | "happy" | "sad" | "excited" | "eating";

interface BerryParticle {
    id: number;
    x: number;       // % from left in drop-zone
    type: BerryType;
}

interface ReviewLayoutProps {
    question: QuizQuestionDto | null;
    loading: boolean;
    error: string | null;
    handleAnswer: (
        question: QuizQuestionDto,
        answer: string,
        onResult?: (isCorrect: boolean) => void,
        responseTimeSeconds?: number,
        usedHintCount?: number
    ) => Promise<boolean | AnswerSubmissionResult>;
    handleSpeakingAnswer?: (
        question: QuizQuestionDto,
        audioBlob: Blob,
        onResult?: (isCorrect: boolean) => void,
        responseTimeSeconds?: number,
        usedHintCount?: number
    ) => Promise<AnswerSubmissionResult>;
    /** Called when user explicitly confirms to go to next question */
    confirmAndNext: () => void;
    showPopup: (question: QuizQuestionDto) => void;
    hintBalance?: number;
    setHintBalance?: (value: number) => void;
    sessionId?: number;
    petHintShield?: boolean;
    petHintShieldConsumed?: boolean;
    petEffectValidUntilUtc?: string | null;
    onHintShieldConsumed?: () => void;
    userPet: { id: number; name: string; imageUrl: string } | null;
    comboCount?: number;
    isListeningMuted?: boolean;
    remainingListeningMuteMinutes?: number;
    isTogglingListeningMode?: boolean;
    onToggleListeningMode?: (muted: boolean) => Promise<void> | void;
    isSpeakingMuted?: boolean;
    remainingSpeakingMuteMinutes?: number;
    isTogglingSpeakingMode?: boolean;
    onToggleSpeakingMode?: (muted: boolean) => Promise<void> | void;
}

// ─────────────────────────────────────────────────────────────────────────────
// Reaction messages
// ─────────────────────────────────────────────────────────────────────────────
const REACTION_KEYS = {
    idle: "review.reactions.idle",
    happy: "review.reactions.happy",
    sad: "review.reactions.sad",
    excited: "review.reactions.excited",
    eating: "review.reactions.eating",
} as const;

function pickMsg(t: TFunction<"learning">, mood: PetMood): string {
    const arr = t(REACTION_KEYS[mood], { returnObjects: true });
    if (Array.isArray(arr) && arr.length > 0) {
        return String(arr[Math.floor(Math.random() * arr.length)]);
    }
    return String(t("review.initial_reaction"));
}

// ─────────────────────────────────────────────────────────────────────────────
// FallingBerry
// ─────────────────────────────────────────────────────────────────────────────
const FallingBerry: React.FC<{
    particle: BerryParticle;
    onDone: (id: number) => void;
}> = ({ particle, onDone }) => {
    const [imgErr, setImgErr] = useState(false);

    return (
        <motion.div
            className="absolute top-0 pointer-events-none z-20"
            style={{ left: `${particle.x}%` }}
            initial={{ y: -36, opacity: 1, rotate: -20, scale: 1.15 }}
            animate={{
                y: ["0px", "50%", "62%", "72%"],
                opacity: [1, 1, 0.7, 0],
                rotate: [-20, 8, -6, 4],
                scale: [1.15, 1, 0.8, 0.45],
            }}
            transition={{ duration: 1.05, ease: "easeIn", times: [0, 0.5, 0.78, 1] }}
            onAnimationComplete={() => onDone(particle.id)}
        >
            {imgErr ? (
                <BerrySvg type={particle.type} size={28} />
            ) : (
                <img
                    src={BERRY_SRCS[particle.type]}
                    alt={particle.type}
                    className="w-10 h-10 sm:w-12 sm:h-12 object-contain"
                    style={{ imageRendering: "pixelated" }}
                    onError={() => setImgErr(true)}
                />
            )}
        </motion.div>
    );
};

// ─────────────────────────────────────────────────────────────────────────────
// EatBurst
// ─────────────────────────────────────────────────────────────────────────────
const EatBurst: React.FC<{ active: boolean }> = ({ active }) => (
    <AnimatePresence>
        {active &&
            [...Array(8)].map((_, i) => {
                const rad = ((i / 8) * 360 * Math.PI) / 180;
                return (
                    <motion.div
                        key={i}
                        className="absolute w-2 h-2 rounded-full bg-pink-400 pointer-events-none z-30"
                        style={{ top: "50%", left: "50%", marginTop: -4, marginLeft: -4 }}
                        initial={{ x: 0, y: 0, opacity: 1, scale: 1 }}
                        animate={{ x: Math.cos(rad) * 36, y: Math.sin(rad) * 36, opacity: 0, scale: 0.15 }}
                        exit={{ opacity: 0 }}
                        transition={{ duration: 0.5, delay: i * 0.025, ease: "easeOut" }}
                    />
                );
            })}
    </AnimatePresence>
);

// ─────────────────────────────────────────────────────────────────────────────
// PetMoodPill
// ─────────────────────────────────────────────────────────────────────────────
const PetMoodPill: React.FC<{ mood: PetMood }> = ({ mood }) => {
    const { t } = useTranslation("learning");
    const accentCfg: Record<PetMood, string> = {
        idle: "var(--ws-ink-muted)",
        happy: "var(--ws-emerald)",
        sad: "var(--ws-crimson)",
        excited: "var(--ws-brass)",
        eating: "var(--ws-soul)",
    };
    const accent = accentCfg[mood];
    const label = t(`review.mood.${mood}`);
    return (
        <div
            className="flex items-center gap-1.5 px-2.5 py-0.5 rounded-full border font-pixel"
            style={{
                fontSize: "10px",
                backgroundColor: "var(--ws-paper)",
                borderColor: accent,
                color: accent,
            }}
        >
            <motion.div
                className="w-1.5 h-1.5 rounded-full"
                style={{ backgroundColor: accent }}
                animate={{ scale: [1, 1.5, 1] }}
                transition={{ duration: 1, repeat: Infinity }}
            />
            <span>{label}</span>
        </div>
    );
};

// ─────────────────────────────────────────────────────────────────────────────
// PetSprite — Gen5 animated front sprite, fallback → imageUrl from DB
// ─────────────────────────────────────────────────────────────────────────────
const PET_VARIANTS: Variants = {
    idle: {
        y: [0, -6, 0],
        transition: { duration: 2.4, repeat: Infinity, ease: "easeInOut" },
    },
    happy: {
        y: [0, -14, 0, -9, 0],
        rotate: [-4, 4, -4, 4, 0],
        transition: { duration: 0.55 },
    },
    sad: {
        rotate: [-3, 3, -3, 0],
        y: [0, 5, 0],
        transition: { duration: 0.5 },
    },
    excited: {
        y: [0, -20, 2, -13, 0, -7, 0],
        rotate: [-6, 6, -5, 5, 0],
        scale: [1, 1.14, 1, 1.08, 1],
        transition: { duration: 0.72 },
    },
    eating: {
        scaleX: [1, 1.13, 0.91, 1.05, 1],
        scaleY: [1, 0.87, 1.11, 0.96, 1],
        y: [0, -5, 4, -1, 0],
        transition: { duration: 0.42 },
    },
};

const PetSprite: React.FC<{
    petName: string;
    fallbackUrl: string;
    mood: PetMood;
}> = ({ petName, fallbackUrl, mood }) => {
    // Stage 0: animated GIF from pokemondb
    // Stage 1: fallback to DB imageUrl
    const [stage, setStage] = useState<0 | 1>(0);
    const animSrc = gen5Sprite(petName, "front", true);

    const handleError = () => {
        if (stage === 0) setStage(1);
    };

    const src = stage === 0 ? animSrc : fallbackUrl;

    return (
        <motion.img
            key={`${petName}-${stage}-${mood}`}
            src={src}
            alt={petName}
            className="w-24 h-24 sm:w-44 sm:h-44 object-contain"
            style={{ imageRendering: "pixelated" }}
            animate={mood}
            variants={PET_VARIANTS}
            onError={handleError}
        />
    );
};

// ─────────────────────────────────────────────────────────────────────────────
// ReviewLayout
// ─────────────────────────────────────────────────────────────────────────────
export interface ReviewLayoutHandle {
  triggerBerryDrop: () => void;
}

const ReviewLayout = forwardRef<ReviewLayoutHandle, ReviewLayoutProps>(({
    question,
    loading,
    error,
    handleAnswer,
    handleSpeakingAnswer,
    confirmAndNext,
    showPopup,
    hintBalance,
    setHintBalance,
    sessionId,
    petHintShield = false,
    petHintShieldConsumed = false,
    petEffectValidUntilUtc,
    onHintShieldConsumed,
    userPet,
    comboCount = 0,
    isListeningMuted = false,
    remainingListeningMuteMinutes = 0,
    isTogglingListeningMode = false,
    onToggleListeningMode,
    isSpeakingMuted = false,
    remainingSpeakingMuteMinutes = 0,
    isTogglingSpeakingMode = false,
    onToggleSpeakingMode,
}, ref) => {
    const { t } = useTranslation("learning");
    const [petMood, setPetMood] = useState<PetMood>("idle");
    const [reactionText, setReactionText] = useState(() => t("review.initial_reaction"));
    const [streak, setStreak] = useState(0);
    const [, setTotal] = useState(0);
    const [berries, setBerries] = useState<BerryParticle[]>([]);
    const [eatBurst, setEatBurst] = useState(false);
    const [, setIdleIdx] = useState(0);

    const berryIdRef = useRef(0);
    const pendingBerriesRef = useRef<number | null>(null);
    const petActionTimeoutRef = useRef<ReturnType<typeof setTimeout> | null>(null);

    const clearPetTimeouts = () => {
        if (petActionTimeoutRef.current) {
            clearTimeout(petActionTimeoutRef.current);
            petActionTimeoutRef.current = null;
        }
    };

    useEffect(() => {
        return () => {
            clearPetTimeouts();
        };
    }, []);

    const dropBerries = useCallback((count: number) => {
        const fresh: BerryParticle[] = Array.from({ length: count }, () => ({
            id: ++berryIdRef.current,
            x: 12 + Math.random() * 76,
            type: randomBerry(),
        }));
        setBerries((p) => [...p, ...fresh]);
    }, []);

    const removeBerry = useCallback((id: number) =>
        setBerries((p) => p.filter((b) => b.id !== id)), []);

    const handleAnswerResult = useCallback((isCorrect: boolean) => {
        setTotal((t) => t + 1);
        clearPetTimeouts();

        if (isCorrect) {
            const ns = streak + 1;
            setStreak(ns);
            const mood: PetMood = ns >= 3 ? "excited" : "happy";
            setPetMood(mood);
            setReactionText(pickMsg(t, mood));
            // Save the number of berries to drop later when user clicks "Next"
            pendingBerriesRef.current = ns >= 5 ? 3 : ns >= 3 ? 2 : 1;
        } else {
            setStreak(0);
            setPetMood("sad");
            setReactionText(pickMsg(t, "sad"));
            pendingBerriesRef.current = null;

            // Back to idle after 2.7s for incorrect answer
            petActionTimeoutRef.current = setTimeout(() => {
                setPetMood("idle");
                setIdleIdx((i) => {
                    const raw = t("review.reactions.idle", { returnObjects: true });
                    const msgs = Array.isArray(raw) && raw.length > 0 ? raw.map(String) : [t("review.initial_reaction")];
                    setReactionText(msgs[i % msgs.length]);
                    return i + 1;
                });
            }, 2700);
        }
    }, [streak, t]);

    const handleConfirmAndNext = useCallback(() => {
        if (pendingBerriesRef.current !== null) {
            const count = pendingBerriesRef.current;
            pendingBerriesRef.current = null; // Clear it

            // Start berry dropping animation
            dropBerries(count);

            clearPetTimeouts();

            // After berries land (920ms) -> eating animation
            petActionTimeoutRef.current = setTimeout(() => {
                setPetMood("eating");
                setReactionText(pickMsg(t, "eating"));
                setEatBurst(true);
                
                setTimeout(() => setEatBurst(false), 560);

                // Back to idle after eating finishes (1800ms)
                petActionTimeoutRef.current = setTimeout(() => {
                    setPetMood("idle");
                    setIdleIdx((i) => {
                        const raw = t("review.reactions.idle", { returnObjects: true });
                        const msgs = Array.isArray(raw) && raw.length > 0 ? raw.map(String) : [t("review.initial_reaction")];
                        setReactionText(msgs[i % msgs.length]);
                        return i + 1;
                    });
                }, 1800);
            }, 920);
        }

        // Call parent confirmAndNext
        confirmAndNext();
    }, [confirmAndNext, dropBerries, t]);

    useImperativeHandle(ref, () => ({
        triggerBerryDrop: () => {
            if (pendingBerriesRef.current !== null) {
                const count = pendingBerriesRef.current;
                pendingBerriesRef.current = null; // Clear it

                // Start berry dropping animation
                dropBerries(count);

                clearPetTimeouts();

                // After berries land (920ms) -> eating animation
                petActionTimeoutRef.current = setTimeout(() => {
                    setPetMood("eating");
                    setReactionText(pickMsg(t, "eating"));
                    setEatBurst(true);
                    
                    setTimeout(() => setEatBurst(false), 560);

                    // Back to idle after eating finishes (1800ms)
                    petActionTimeoutRef.current = setTimeout(() => {
                        setPetMood("idle");
                        setIdleIdx((i) => {
                            const raw = t("review.reactions.idle", { returnObjects: true });
                            const msgs = Array.isArray(raw) && raw.length > 0 ? raw.map(String) : [t("review.initial_reaction")];
                            setReactionText(msgs[i % msgs.length]);
                            return i + 1;
                        });
                    }, 1800);
                }, 920);
            }
        }
    }), [dropBerries, t]);

    // Mood → style tokens
    const moodAccent: Record<PetMood, string> = {
        idle: "var(--ws-border-soft)",
        happy: "var(--ws-emerald)",
        sad: "var(--ws-crimson)",
        excited: "var(--ws-brass)",
        eating: "var(--ws-soul)",
    };

    return (
        /**
         * RESPONSIVE:
         * - Mobile (<640 sm):  stacked — pet panel on TOP (compact), Q+A below
         * - Tablet+ (sm+):     side-by-side — pet 40% left, Q+A 60% right
         */
        <div className="w-full h-full flex flex-col sm:flex-row overflow-hidden">

            {/* ════════════════════════════════════════════════════════
          COMPANION SANCTUARY PANEL
          — mobile: horizontal strip at top (fixed height)
          — sm+:    left column (40% width, full height)
      ════════════════════════════════════════════════════════ */}
            <div
                className={[
                    "flex items-center transition-colors duration-500",
                    "flex-row gap-3 px-3 py-2 border-b-2",
                    "sm:flex-col sm:justify-between sm:py-4 sm:px-4 sm:border-b-0 sm:border-r-2",
                    "w-full sm:w-2/5",
                    "h-auto sm:h-full",
                ].join(" ")}
                style={{
                    backgroundColor: "var(--ws-paper-alt)",
                    borderColor: "var(--ws-border-soft)",
                }}
            >
                {/* ── TOP ROW (mood pill + streak) ── */}
                <div className="hidden sm:flex items-center justify-between w-full">
                    <PetMoodPill mood={petMood} />
                    <AnimatePresence>
                        {streak >= 2 && (
                            <motion.div
                                key={streak}
                                className="font-pixel font-bold px-2.5 py-0.5 rounded-full border"
                                style={{
                                    fontSize: "10px",
                                    backgroundColor: "var(--ws-paper)",
                                    borderColor: "var(--ws-brass)",
                                    color: "var(--ws-brass)",
                                }}
                                initial={{ scale: 0, opacity: 0 }}
                                animate={{ scale: 1, opacity: 1 }}
                                exit={{ scale: 0, opacity: 0 }}
                            >
                                {t("review.streak", { count: streak })}
                            </motion.div>
                        )}
                    </AnimatePresence>
                </div>

                {/* ── COMPANION SPRITE (center) ── */}
                <div className="relative flex justify-center items-center flex-shrink-0">
                    {/* Berry drop zone */}
                    <div className="absolute inset-0 overflow-hidden pointer-events-none z-10">
                        <AnimatePresence>
                            {berries.map((b) => (
                                <FallingBerry key={b.id} particle={b} onDone={removeBerry} />
                            ))}
                        </AnimatePresence>
                    </div>

                    {userPet ? (
                        <div
                            className="relative rounded-lg border-2 transition-colors duration-400 p-2 sm:p-4"
                            style={{
                                backgroundColor: "var(--ws-paper)",
                                borderColor: moodAccent[petMood],
                            }}
                        >
                            <EatBurst active={eatBurst} />

                            {/* Excited sparkles */}
                            <AnimatePresence>
                                {petMood === "excited" &&
                                    [...Array(5)].map((_, i) => (
                                        <motion.div
                                            key={i}
                                            className="absolute w-1.5 h-1.5 rounded-full pointer-events-none"
                                            style={{ top: "50%", left: "50%", backgroundColor: "var(--ws-amber)" }}
                                            initial={{ x: 0, y: 0, opacity: 1, scale: 1 }}
                                            animate={{
                                                x: (i % 2 === 0 ? 1 : -1) * (22 + i * 9),
                                                y: -(20 + i * 7),
                                                opacity: 0,
                                                scale: 0.3,
                                            }}
                                            exit={{ opacity: 0 }}
                                            transition={{ duration: 0.55, delay: i * 0.07 }}
                                        />
                                    ))}
                            </AnimatePresence>

                            {/* Sprite */}
                            <PetSprite
                                petName={userPet.name}
                                fallbackUrl={userPet.imageUrl}
                                mood={petMood}
                            />
                        </div>
                    ) : (
                        <div
                            className="w-24 h-24 sm:w-36 sm:h-36 rounded-lg border-2 flex items-center justify-center"
                            style={{
                                backgroundColor: "var(--ws-paper)",
                                borderColor: "var(--ws-border-soft)",
                                color: "var(--ws-ink-muted)",
                            }}
                        >
                            <span className="font-pixel text-xs">{t("review.no_companion")}</span>
                        </div>
                    )}
                </div>

                {/* ── COMPANION NAME + REACTION (right of sprite on mobile, below on sm+) ── */}
                <div className="flex flex-col gap-2 flex-1 sm:items-center sm:w-full min-w-0">
                    {/* Name */}
                    {userPet && (
                        <div className="flex items-center gap-2 flex-wrap">
                            <p className="font-pixel text-sm font-bold" style={{ color: "var(--ws-ink)" }}>
                                {userPet.name}
                            </p>
                            {/* Mobile: mood pill inline */}
                            <div className="sm:hidden">
                                <PetMoodPill mood={petMood} />
                            </div>
                            {/* Mobile: streak badge */}
                            {streak >= 2 && (
                                <span
                                    className="font-pixel font-bold px-2 py-0.5 rounded-full border sm:hidden"
                                    style={{
                                        fontSize: "10px",
                                        backgroundColor: "var(--ws-paper)",
                                        borderColor: "var(--ws-brass)",
                                        color: "var(--ws-brass)",
                                    }}
                                >
                                    {t("review.streak", { count: streak })}
                                </span>
                            )}
                        </div>
                    )}

                    {/* Reaction bubble */}
                    <AnimatePresence mode="wait">
                        <motion.div
                            key={reactionText}
                            className="font-pixel text-xs sm:text-sm px-3 py-1 rounded-full border text-center w-fit max-w-full"
                            style={{
                                backgroundColor: "var(--ws-paper)",
                                borderColor: moodAccent[petMood],
                                color: moodAccent[petMood] === "var(--ws-border-soft)" ? "var(--ws-ink-muted)" : moodAccent[petMood],
                            }}
                            initial={{ opacity: 0, y: 4, scale: 0.88 }}
                            animate={{ opacity: 1, y: 0, scale: 1 }}
                            exit={{ opacity: 0, y: -4, scale: 0.88 }}
                            transition={{ duration: 0.2 }}
                        >
                            {reactionText}
                        </motion.div>
                    </AnimatePresence>

                    {/* In-flight berry hint */}
                    <AnimatePresence>
                        {berries.length > 0 && (
                            <motion.div
                                className="flex items-center gap-1 font-pixel"
                                style={{ fontSize: "10px", color: "var(--ws-soul)" }}
                                initial={{ opacity: 0 }}
                                animate={{ opacity: 0.85 }}
                                exit={{ opacity: 0 }}
                            >
                                <BerrySvg type="pecha" size={11} />
                                <span>{t("review.berry")}</span>
                            </motion.div>
                        )}
                    </AnimatePresence>
                </div>
            </div>

            {/* ════════════════════════════════════════════════════════
          QUESTION + ANSWER PANEL
          — mobile: fills remaining height below companion strip
          — sm+:    60% right column
      ════════════════════════════════════════════════════════ */}
            <div className="flex-1 flex flex-col overflow-hidden min-h-0" style={{ backgroundColor: "var(--ws-paper)" }}>
                {/* Question zone */}
                <div
                    className="flex-1 border-b-2 p-2 sm:p-3 min-h-0"
                    style={{ borderColor: "var(--ws-border-soft)" }}
                >
                    <div className="h-full ledger-box rounded flex items-center justify-center">
                        <GameScreen
                            question={question}
                            loading={loading}
                            error={error}
                            mode="review"
                        />
                    </div>
                </div>

                {/* Answer zone */}
                <div className="flex-1 p-2 sm:p-3 min-h-0">
                    <div
                        className="h-full rounded border overflow-hidden"
                        style={{
                            backgroundColor: "var(--ws-paper)",
                            borderColor: "var(--ws-border-soft)",
                        }}
                    >
                        <AnswerScreen
                            question={question}
                            loading={loading}
                            error={error}
                            handleAnswer={handleAnswer}
                            handleSpeakingAnswer={handleSpeakingAnswer}
                            confirmAndNext={handleConfirmAndNext}
                            showPopup={showPopup}
                            hintBalance={hintBalance}
                            setHintBalance={setHintBalance}
                            sessionId={sessionId}
                            petHintShield={petHintShield}
                            petHintShieldConsumed={petHintShieldConsumed}
                            petEffectValidUntilUtc={petEffectValidUntilUtc}
                            onHintShieldConsumed={onHintShieldConsumed}
                            onAnswerResult={handleAnswerResult}
                            comboCount={comboCount}
                            isListeningMuted={isListeningMuted}
                            remainingListeningMuteMinutes={remainingListeningMuteMinutes}
                            isTogglingListeningMode={isTogglingListeningMode}
                            onToggleListeningMode={onToggleListeningMode}
                            isSpeakingMuted={isSpeakingMuted}
                            remainingSpeakingMuteMinutes={remainingSpeakingMuteMinutes}
                            isTogglingSpeakingMode={isTogglingSpeakingMode}
                            onToggleSpeakingMode={onToggleSpeakingMode}
                        />
                    </div>
                </div>
            </div>
        </div>
    );
});

export default ReviewLayout;
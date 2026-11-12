import { useEffect, useState } from "react";
import { motion, AnimatePresence } from "framer-motion";
import { useTranslation } from "react-i18next";

interface PokemonEncounterIntroProps {
    encounteredPet: { id: number; name: string; imageUrl: string } | null;
    onComplete: () => void;
}

const PokemonEncounterIntro: React.FC<PokemonEncounterIntroProps> = ({
    encounteredPet,
    onComplete,
}) => {
    const { t } = useTranslation("learning");
    const [phase, setPhase] = useState<"enter" | "show" | "exit">("enter");
    const [displayedText, setDisplayedText] = useState("");
    const fullText = t("encounter.wild_appeared", {
        name: encounteredPet?.name ?? t("encounter.default_creature"),
    });

    // Typewriter effect
    useEffect(() => {
        let index = 0;
        const interval = setInterval(() => {
            setDisplayedText(fullText.slice(0, index + 1));
            index++;
            if (index >= fullText.length) {
                clearInterval(interval);
            }
        }, 45);
        return () => clearInterval(interval);
    }, [fullText]);

    // Phase transitions
    useEffect(() => {
        const enterTimer = setTimeout(() => setPhase("show"), 400);
        const exitTimer = setTimeout(() => setPhase("exit"), 2800);
        const doneTimer = setTimeout(() => onComplete(), 3400);
        return () => {
            clearTimeout(enterTimer);
            clearTimeout(exitTimer);
            clearTimeout(doneTimer);
        };
    }, [onComplete]);

    const petImageUrl = encounteredPet
        ? `https://img.pokemondb.net/sprites/black-white/anim/normal/${encounteredPet.name.toLowerCase()}.gif`
        : null;

    return (
        <AnimatePresence>
            {phase !== "exit" && (
                <motion.div
                    className="fixed inset-0 z-50 desk-bg flex flex-col items-center justify-center p-4"
                    initial={{ opacity: 0 }}
                    animate={{ opacity: 1 }}
                    exit={{ opacity: 0 }}
                    transition={{ duration: 0.5 }}
                >
                    <div className="double-ink rounded-lg p-8 sm:p-10 max-w-md w-full flex flex-col items-center text-center">
                        {/* Grass / wild area flavor text */}
                        <motion.p
                            className="font-pixel text-xs mb-6 tracking-widest uppercase px-3 py-1 rounded border"
                            style={{
                                color: "var(--ws-emerald)",
                                borderColor: "var(--ws-emerald)",
                                backgroundColor: "var(--ws-paper-alt)",
                            }}
                            initial={{ opacity: 0, y: -10 }}
                            animate={{ opacity: phase === "show" ? 1 : 0, y: 0 }}
                            transition={{ delay: 0.2, duration: 0.4 }}
                        >
                            {t("encounter.field_zone")}
                        </motion.p>

                        {/* Creature sprite on field habitat oval */}
                        {petImageUrl && (
                            <motion.div
                                className="relative mb-7 flex items-center justify-center"
                                initial={{ x: 160, opacity: 0 }}
                                animate={
                                    phase === "show"
                                        ? { x: 0, opacity: 1 }
                                        : { x: 0, opacity: 0 }
                                }
                                transition={{
                                    type: "spring",
                                    stiffness: 180,
                                    damping: 18,
                                    delay: 0.1,
                                }}
                            >
                                {/* Field halo */}
                                <motion.div
                                    className="absolute inset-0 rounded-full"
                                    style={{
                                        background:
                                            "radial-gradient(circle, rgba(245, 158, 11, 0.28) 0%, transparent 70%)",
                                        filter: "blur(8px)",
                                    }}
                                    animate={{ scale: [1, 1.1, 1] }}
                                    transition={{ duration: 1.8, repeat: Infinity, ease: "easeInOut" }}
                                />
                                <motion.img
                                    src={petImageUrl}
                                    alt={encounteredPet?.name}
                                    className="w-36 h-36 object-contain pixel-art relative z-10"
                                    onError={(e) => {
                                        e.currentTarget.src = encounteredPet?.imageUrl ?? "";
                                    }}
                                    animate={{ y: [0, -6, 0] }}
                                    transition={{ duration: 1.6, repeat: Infinity, ease: "easeInOut" }}
                                />
                            </motion.div>
                        )}

                        {/* Typewriter text */}
                        <motion.div
                            className="ledger-box rounded px-6 py-4 w-full"
                            initial={{ opacity: 0, scaleX: 0 }}
                            animate={
                                phase === "show"
                                    ? { opacity: 1, scaleX: 1 }
                                    : { opacity: 0, scaleX: 0.9 }
                            }
                            transition={{ delay: 0.15, duration: 0.35 }}
                        >
                            <p
                                className="font-pixel text-base sm:text-lg text-center leading-relaxed min-h-[2rem]"
                                style={{ color: "var(--ws-ink)" }}
                            >
                                {displayedText}
                                <motion.span
                                    className="inline-block ml-1"
                                    style={{ color: "var(--ws-amber)" }}
                                    animate={{ opacity: [1, 0, 1] }}
                                    transition={{ duration: 0.8, repeat: Infinity }}
                                >
                                    |
                                </motion.span>
                            </p>
                        </motion.div>

                        {/* Catch rate hint */}
                        <motion.p
                            className="font-noto text-xs mt-5"
                            style={{ color: "var(--ws-ink-muted)" }}
                            initial={{ opacity: 0 }}
                            animate={{ opacity: phase === "show" ? 1 : 0 }}
                            transition={{ delay: 0.8 }}
                        >
                            {t("encounter.hint")}
                        </motion.p>
                    </div>

                    {/* Audio: Creature battle cry */}
                    {phase === "show" && (
                        <audio
                            autoPlay
                            src="https://res.cloudinary.com/dqpkxxzaf/video/upload/v1758225103/pokemon-red_blue_yellow-battle-sound-effect-1_jw1t0t.mp3"
                        />
                    )}
                </motion.div>
            )}
        </AnimatePresence>
    );
};

export default PokemonEncounterIntro;

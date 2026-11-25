import { motion } from "framer-motion";
import { useTranslation } from "react-i18next";

interface PokemonProgressBarProps {
    currentCorrectAnswered?: number;
    maxQuestions?: number;
    progressPercent?: number;
    completedVocabularies?: number;
    totalVocabularies?: number;
    catchRate: number;
    encounteredPet: { id: number; name: string; imageUrl: string } | null;
}

const MILESTONES = [25, 50, 75];

const PokemonProgressBar: React.FC<PokemonProgressBarProps> = ({
    currentCorrectAnswered,
    maxQuestions,
    progressPercent: serverProgressPercent,
    completedVocabularies,
    totalVocabularies,
    catchRate,
    encounteredPet,
}) => {
    const { t } = useTranslation("learning");
    const hasServerProgress =
        typeof serverProgressPercent === "number" &&
        typeof totalVocabularies === "number" &&
        totalVocabularies > 0;

    const rawPercent = hasServerProgress
        ? serverProgressPercent
        : maxQuestions && maxQuestions > 0
            ? ((currentCorrectAnswered ?? 0) / maxQuestions) * 100
            : 0;
    const progressPercent = Math.min(Math.max(rawPercent, 0), 100);

    const petImageUrl = encounteredPet
        ? `https://img.pokemondb.net/sprites/black-white/anim/normal/${encounteredPet.name.toLowerCase()}.gif`
        : null;

    const catchRatePercent = Math.round(catchRate * 100);
    const catchRateColor =
        catchRatePercent >= 70
            ? "var(--ws-emerald)"
            : catchRatePercent >= 40
                ? "var(--ws-brass)"
                : "var(--ws-crimson)";

    return (
        <div
            className="w-full px-4 pt-3 pb-5 border-b-2"
            style={{ backgroundColor: "var(--ws-paper-alt)", borderColor: "var(--ws-border-soft)" }}
        >
            {/* Header row: label + catch rate */}
            <div className="flex items-center justify-between mb-1.5">
                <p className="font-pixel text-xs font-bold" style={{ color: "var(--ws-ink)" }}>
                    {hasServerProgress
                        ? t("progress.session_label", {
                            completed: completedVocabularies ?? 0,
                            total: totalVocabularies ?? 0,
                            percent: Math.round(progressPercent),
                        })
                        : t("progress.label", {
                            current: currentCorrectAnswered ?? 0,
                            max: maxQuestions ?? 0,
                        })}
                </p>
                {encounteredPet && (
                    <div className="flex items-center gap-1.5">
                        <span className="font-pixel text-xs" style={{ color: "var(--ws-ink-muted)" }}>
                            {t("progress.catch_rate")}
                        </span>
                        <motion.span
                            key={catchRatePercent}
                            className="font-pixel text-xs font-bold"
                            style={{ color: catchRateColor }}
                            initial={{ scale: 1.4, opacity: 0.6 }}
                            animate={{ scale: 1, opacity: 1 }}
                            transition={{ duration: 0.3 }}
                        >
                            {catchRatePercent}%
                        </motion.span>
                    </div>
                )}
            </div>

            {/* Progress bar */}
            <div
                className="relative w-full rounded-full h-4 border-2 overflow-visible"
                style={{ backgroundColor: "var(--ws-paper-back)", borderColor: "var(--ws-border)" }}
            >
                {/* Filled bar */}
                <motion.div
                    className="absolute top-0 left-0 h-full rounded-full"
                    style={{ backgroundColor: "var(--ws-emerald)" }}
                    initial={{ width: "0%" }}
                    animate={{ width: `${progressPercent}%` }}
                    transition={{ duration: 0.5, ease: "easeInOut" }}
                />

                {/* Milestone markers */}
                {MILESTONES.map((pct) => {
                    const reached = progressPercent >= pct;
                    return (
                        <div
                            key={pct}
                            className="absolute top-0 h-full flex flex-col items-center"
                            style={{ left: `${pct}%`, transform: "translateX(-50%)" }}
                        >
                            <div
                                className="w-0.5 h-full"
                                style={{ backgroundColor: reached ? "var(--ws-paper)" : "var(--ws-border-soft)" }}
                            />
                        </div>
                    );
                })}

                {/* Companion / Encountered sprite riding the bar */}
                {petImageUrl && (
                    <motion.div
                        className="absolute top-1/2 -translate-y-1/2 pointer-events-none"
                        animate={{ left: `${Math.max(progressPercent - 2, 0)}%` }}
                        transition={{ duration: 0.5, ease: "easeInOut" }}
                    >
                        <motion.img
                            src={petImageUrl}
                            alt={encounteredPet?.name}
                            className="w-8 h-8 object-contain pixel-art"
                            style={{ marginTop: "-18px" }}
                            onError={(e) => {
                                e.currentTarget.src = encounteredPet?.imageUrl ?? "";
                            }}
                            animate={{ y: [0, -3, 0] }}
                            transition={{ duration: 1.2, repeat: Infinity, ease: "easeInOut" }}
                        />
                    </motion.div>
                )}
            </div>

            {/* Milestone labels */}
            <div className="relative w-full mt-1">
                {MILESTONES.map((pct) => {
                    const reached = progressPercent >= pct;
                    return (
                        <span
                            key={pct}
                            className="absolute font-pixel text-xs font-bold -translate-x-1/2"
                            style={{
                                left: `${pct}%`,
                                color: reached ? "var(--ws-emerald)" : "var(--ws-ink-muted)",
                            }}
                        >
                            {reached ? "✓" : `${pct}%`}
                        </span>
                    );
                })}
            </div>
        </div>
    );
};

export default PokemonProgressBar;

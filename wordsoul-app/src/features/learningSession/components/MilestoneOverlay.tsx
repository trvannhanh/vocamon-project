import { useEffect } from "react";
import { motion, AnimatePresence } from "framer-motion";

interface MilestoneOverlayProps {
    milestone: 25 | 50 | 75;
    encounteredPet: { id: number; name: string; imageUrl: string } | null;
    onClose: () => void;
}

const milestoneConfig = {
    25: {
        label: "25%",
        tag: "Chặng I",
        text: "Khởi đầu vững vàng",
        subText: "Đã hoàn thành 1/4 lộ trình ghi chép.",
        accentColor: "var(--ws-emerald)",
    },
    50: {
        label: "50%",
        tag: "Chặng II",
        text: "Đi qua nửa chặng",
        subText: "Nhịp độ ổn định, tiếp tục giữ vững.",
        accentColor: "var(--ws-soul)",
    },
    75: {
        label: "75%",
        tag: "Chặng III",
        text: "Sắp hoàn tất phiên học",
        subText: "Chỉ còn vài mục nữa để khép lại trang này.",
        accentColor: "var(--ws-brass)",
    },
};

const MilestoneOverlay: React.FC<MilestoneOverlayProps> = ({
    milestone,
    encounteredPet,
    onClose,
}) => {
    const config = milestoneConfig[milestone];

    useEffect(() => {
        const timer = setTimeout(onClose, 2500);
        return () => clearTimeout(timer);
    }, [onClose]);

    const petImageUrl = encounteredPet
        ? `https://img.pokemondb.net/sprites/black-white/anim/normal/${encounteredPet.name.toLowerCase()}.gif`
        : null;

    return (
        <AnimatePresence>
            <motion.div
                className="fixed inset-0 z-[70] flex items-center justify-center p-4"
                style={{ backdropFilter: "blur(3px)", backgroundColor: "rgba(10, 12, 18, 0.55)" }}
                initial={{ opacity: 0 }}
                animate={{ opacity: 1 }}
                exit={{ opacity: 0 }}
                transition={{ duration: 0.3 }}
            >
                <motion.div
                    className="double-ink rounded-lg px-8 py-7 flex flex-col items-center text-center max-w-xs w-full shadow-2xl"
                    initial={{ scale: 0.5, y: 40, opacity: 0 }}
                    animate={{ scale: 1, y: 0, opacity: 1 }}
                    exit={{ scale: 0.8, y: -20, opacity: 0 }}
                    transition={{ type: "spring", stiffness: 260, damping: 22 }}
                >
                    <span
                        className="font-pixel text-[11px] uppercase tracking-widest px-2.5 py-0.5 rounded border mb-2"
                        style={{
                            borderColor: config.accentColor,
                            color: config.accentColor,
                            backgroundColor: "var(--ws-paper-alt)",
                        }}
                    >
                        {config.tag}
                    </span>

                    {/* Milestone badge */}
                    <motion.div
                        className="font-press text-3xl font-bold mb-2"
                        style={{ color: config.accentColor }}
                        initial={{ scale: 0 }}
                        animate={{ scale: [0, 1.25, 1] }}
                        transition={{ delay: 0.15, duration: 0.5 }}
                    >
                        {config.label}
                    </motion.div>

                    {/* Creature sprite */}
                    {petImageUrl && (
                        <motion.img
                            src={petImageUrl}
                            alt={encounteredPet?.name}
                            className="w-24 h-24 object-contain pixel-art my-3"
                            onError={(e) => {
                                e.currentTarget.src = encounteredPet?.imageUrl ?? "";
                            }}
                            initial={{ x: -60, opacity: 0 }}
                            animate={{
                                x: 0,
                                opacity: 1,
                                rotate: [0, -8, 8, -5, 5, 0],
                            }}
                            transition={{
                                x: { delay: 0.2, duration: 0.4, type: "spring" },
                                opacity: { delay: 0.2, duration: 0.3 },
                                rotate: { delay: 0.55, duration: 0.7 },
                            }}
                        />
                    )}

                    {/* Message */}
                    <motion.p
                        className="font-pixel text-base font-bold mb-1"
                        style={{ color: "var(--ws-ink)" }}
                        initial={{ opacity: 0, y: 10 }}
                        animate={{ opacity: 1, y: 0 }}
                        transition={{ delay: 0.3 }}
                    >
                        {config.text}
                    </motion.p>
                    <motion.p
                        className="font-noto text-xs"
                        style={{ color: "var(--ws-ink-muted)" }}
                        initial={{ opacity: 0 }}
                        animate={{ opacity: 1 }}
                        transition={{ delay: 0.45 }}
                    >
                        {config.subText}
                    </motion.p>

                    {/* Auto-close progress bar */}
                    <div
                        className="w-full rounded-full h-1.5 mt-5 overflow-hidden border"
                        style={{ backgroundColor: "var(--ws-paper-back)", borderColor: "var(--ws-border-soft)" }}
                    >
                        <motion.div
                            className="h-full rounded-full"
                            style={{ backgroundColor: config.accentColor }}
                            initial={{ width: "100%" }}
                            animate={{ width: "0%" }}
                            transition={{ duration: 2.5, ease: "linear" }}
                        />
                    </div>
                </motion.div>
            </motion.div>
        </AnimatePresence>
    );
};

export default MilestoneOverlay;

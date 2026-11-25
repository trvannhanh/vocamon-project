import { useCallback, useEffect, useState } from "react";
import { AnimatePresence, motion } from "framer-motion";
import { useTranslation } from "react-i18next";
import {
  createLearningSession,
  fetchLearningSessionPreview,
  swapPreviewVocabulary,
} from "../../../services/learningSession";
import type {
  LearningSessionDto,
  LearningSessionPreviewDto,
  PreviewVocabularyItemDto,
} from "../../../types/LearningSessionDto";
import { extractApiError } from "../../../shared/errors";
import { playWordOrSpeech } from "../../../shared/utils/speechAudio";
import {
  PixelAlertIcon,
  PixelArrowIcon,
  PixelCloseIcon,
  PixelRefreshIcon,
  PixelScrollIcon,
} from "../../../shared/components/pixel-icons/PixelIcons";

interface LearningSessionPreviewModalProps {
  isOpen: boolean;
  setId: number;
  setTitle: string;
  onClose: () => void;
  onSessionStarted: (session: LearningSessionDto) => void;
}

const LearningSessionPreviewModal: React.FC<LearningSessionPreviewModalProps> = ({
  isOpen,
  setId,
  setTitle,
  onClose,
  onSessionStarted,
}) => {
  const { t } = useTranslation("vocabulary");
  const [preview, setPreview] = useState<LearningSessionPreviewDto | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [swappingVocabId, setSwappingVocabId] = useState<number | null>(null);
  const [skippedIds, setSkippedIds] = useState<number[]>([]);
  const [starting, setStarting] = useState(false);
  const [playingVocabId, setPlayingVocabId] = useState<number | null>(null);

  const loadPreview = useCallback(async () => {
    setLoading(true);
    setError(null);
    setSkippedIds([]);
    try {
      const data = await fetchLearningSessionPreview(setId);
      setPreview(data);
    } catch (err: unknown) {
      setPreview(null);
      setError(extractApiError(err).message);
    } finally {
      setLoading(false);
    }
  }, [setId]);

  useEffect(() => {
    if (isOpen) {
      void loadPreview();
    }
  }, [isOpen, loadPreview]);

  useEffect(() => {
    if (!isOpen) return;
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape" && !starting) {
        onClose();
      }
    };
    window.addEventListener("keydown", handleKeyDown);
    return () => window.removeEventListener("keydown", handleKeyDown);
  }, [isOpen, starting, onClose]);

  useEffect(() => {
    return () => {
      if (typeof window !== "undefined" && "speechSynthesis" in window) {
        window.speechSynthesis.cancel();
      }
    };
  }, []);

  if (!isOpen) return null;

  const handlePlayWordAudio = (vocab: PreviewVocabularyItemDto) => {
    setPlayingVocabId(vocab.id);
    playWordOrSpeech({
      text: vocab.word,
      audioUrl: vocab.pronunciationUrl,
      onEnd: () => setPlayingVocabId(null),
    });
  };

  const handleSwapWord = async (vocabId: number) => {
    if (!preview || preview.hasActiveSession || !preview.canSwap || swappingVocabId !== null) {
      return;
    }

    const excludeIds = Array.from(
      new Set([...preview.vocabularies.map((v) => v.id), ...skippedIds])
    );

    setSwappingVocabId(vocabId);
    setError(null);
    try {
      const res = await swapPreviewVocabulary(setId, excludeIds);
      setPreview((prev) => {
        if (!prev) return prev;
        const nextVocabs = prev.vocabularies.map((item) =>
          item.id === vocabId ? res.replacementVocabulary : item
        );
        return {
          ...prev,
          vocabularies: nextVocabs,
          canSwap: res.canSwap,
        };
      });
      setSkippedIds((prev) => (prev.includes(vocabId) ? prev : [...prev, vocabId]));
    } catch (err: unknown) {
      setError(extractApiError(err).message);
    } finally {
      setSwappingVocabId(null);
    }
  };

  const handleConfirmStart = async () => {
    if (!preview || starting) return;
    setError(null);
    setStarting(true);
    try {
      const selectedIds = preview.hasActiveSession
        ? undefined
        : preview.vocabularies.map((v) => v.id);
      const session = await createLearningSession(setId, selectedIds);
      onClose();
      onSessionStarted(session);
    } catch (err: unknown) {
      setError(extractApiError(err).message);
    } finally {
      setStarting(false);
    }
  };

  const wordCount = preview?.vocabularies.length ?? 0;
  const canConfirm =
    !!preview && !loading && (preview.hasActiveSession || wordCount > 0);

  return (
    <div
      className="fixed inset-0 bg-black/75 flex justify-center items-center z-50 p-3 sm:p-4 font-noto"
      role="dialog"
      aria-modal="true"
      aria-labelledby="session-preview-title"
      onClick={() => {
        if (!starting) onClose();
      }}
    >
      <motion.div
        initial={{ opacity: 0, scale: 0.96, y: 12 }}
        animate={{ opacity: 1, scale: 1, y: 0 }}
        exit={{ opacity: 0, scale: 0.96, y: 12 }}
        transition={{ duration: 0.18 }}
        className="double-ink w-full max-w-2xl max-h-[88vh] flex flex-col overflow-hidden"
        style={{ background: "var(--ws-paper)", color: "var(--ws-ink)" }}
        onClick={(e) => e.stopPropagation()}
      >
        {/* Header */}
        <div
          className="flex items-start justify-between gap-3 px-4 sm:px-5 py-3.5 border-b"
          style={{
            background: "var(--ws-paper-alt)",
            borderColor: "var(--ws-border-soft)",
          }}
        >
          <div className="min-w-0">
            <div className="flex items-center gap-2 flex-wrap">
              <PixelScrollIcon size={16} style={{ color: "var(--ws-brass)" }} />
              <h2
                id="session-preview-title"
                className="font-display-serif text-lg sm:text-xl font-bold"
                style={{ color: "var(--ws-ink)" }}
              >
                {t("session_preview.title")}
              </h2>
              {setTitle && (
                <span
                  className="text-xs font-pixel px-2 py-0.5 border truncate max-w-[220px]"
                  style={{
                    background: "var(--ws-paper)",
                    borderColor: "var(--ws-border-soft)",
                    color: "var(--ws-ink-muted)",
                  }}
                >
                  {setTitle}
                </span>
              )}
            </div>
            <p className="text-xs mt-1 leading-relaxed" style={{ color: "var(--ws-ink-muted)" }}>
              {t("session_preview.subtitle")}
            </p>
          </div>
          <button
            type="button"
            disabled={starting}
            onClick={onClose}
            className="p-1.5 border font-pixel text-xs disabled:opacity-50 shrink-0"
            style={{
              background: "var(--ws-paper)",
              borderColor: "var(--ws-border-soft)",
              color: "var(--ws-ink)",
            }}
            aria-label={t("session_preview.cancel_btn")}
          >
            <PixelCloseIcon size={14} />
          </button>
        </div>

        {/* Body */}
        <div className="p-4 sm:p-5 flex-1 overflow-y-auto flex flex-col gap-3">
          {loading ? (
            <div
              className="ledger-box p-8 text-center font-pixel text-xs animate-pulse"
              style={{ background: "var(--ws-paper-alt)", color: "var(--ws-ink-muted)" }}
            >
              {t("session_preview.loading_preview")}
            </div>
          ) : error && !preview ? (
            <div
              className="ledger-box p-5 flex flex-col items-center gap-3 text-center"
              style={{ background: "var(--ws-paper-alt)", borderColor: "var(--ws-crimson)" }}
            >
              <PixelAlertIcon size={20} style={{ color: "var(--ws-crimson)" }} />
              <p className="text-sm font-medium" style={{ color: "var(--ws-crimson)" }}>
                {error}
              </p>
              <button
                type="button"
                onClick={() => void loadPreview()}
                className="pixel-btn-base pixel-btn-ghost !min-h-[36px] !py-1.5 !px-4 text-xs"
              >
                <PixelRefreshIcon size={13} />
                <span>{t("session_preview.retry_btn")}</span>
              </button>
            </div>
          ) : preview ? (
            <>
              {error && (
                <div
                  className="text-xs px-3 py-2 border flex items-center gap-2"
                  style={{
                    background: "var(--ws-paper-alt)",
                    borderColor: "var(--ws-crimson)",
                    color: "var(--ws-crimson)",
                  }}
                >
                  <PixelAlertIcon size={14} className="shrink-0" />
                  <span>{error}</span>
                </div>
              )}

              {preview.hasActiveSession ? (
                <div
                  className="ledger-box p-3 flex items-start gap-2.5 text-xs border-l-4"
                  style={{
                    background: "var(--ws-paper-alt)",
                    borderColor: "var(--ws-border-soft)",
                    borderLeftColor: "var(--ws-amber)",
                    color: "var(--ws-ink)",
                  }}
                >
                  <PixelAlertIcon
                    size={15}
                    className="shrink-0 mt-0.5"
                    style={{ color: "var(--ws-brass)" }}
                  />
                  <span>
                    {t("session_preview.active_session_banner", { count: wordCount })}
                  </span>
                </div>
              ) : (
                <div className="flex flex-wrap items-center justify-between gap-2 text-xs">
                  <div className="flex items-center gap-2 flex-wrap">
                    <span
                      className="font-pixel px-2.5 py-1 border"
                      style={{
                        background: "var(--ws-paper-alt)",
                        borderColor: "var(--ws-border-soft)",
                        color: "var(--ws-ink)",
                      }}
                    >
                      {t("session_preview.word_count_badge", { count: wordCount })}
                    </span>
                    <span
                      className="font-pixel px-2.5 py-1 border"
                      style={{
                        background: "var(--ws-paper-alt)",
                        borderColor: preview.canSwap
                          ? "var(--ws-soul)"
                          : "var(--ws-border-soft)",
                        color: preview.canSwap
                          ? "var(--ws-soul)"
                          : "var(--ws-ink-muted)",
                      }}
                    >
                      {preview.canSwap
                        ? t("session_preview.swap_available")
                        : t("session_preview.no_swap_left")}
                    </span>
                  </div>

                  {skippedIds.length > 0 && (
                    <button
                      type="button"
                      disabled={starting || swappingVocabId !== null}
                      onClick={() => void loadPreview()}
                      className="text-xs font-pixel underline cursor-pointer disabled:opacity-50"
                      style={{ color: "var(--ws-brass)" }}
                    >
                      {t("session_preview.reset_btn")}
                    </button>
                  )}
                </div>
              )}

              {/* Preview Word Cards */}
              <div className="flex flex-col gap-2.5">
                <AnimatePresence mode="popLayout" initial={false}>
                  {preview.vocabularies.map((vocab, index) => {
                    const isSwappingThis = swappingVocabId === vocab.id;
                    const disableSwap =
                      preview.hasActiveSession ||
                      !preview.canSwap ||
                      swappingVocabId !== null ||
                      starting;

                    return (
                      <motion.div
                        key={vocab.id}
                        layout
                        initial={{ opacity: 0, x: 16 }}
                        animate={{ opacity: 1, x: 0 }}
                        exit={{ opacity: 0, x: -16 }}
                        transition={{ duration: 0.18 }}
                        className="ledger-box p-3 sm:p-3.5 flex items-center justify-between gap-3"
                        style={{ background: "var(--ws-paper-alt)" }}
                      >
                        <div className="flex items-start gap-3 min-w-0 flex-1">
                          <span
                            className="font-pixel text-xs font-bold px-2 py-1 border shrink-0 mt-0.5"
                            style={{
                              background: "var(--ws-paper)",
                              borderColor: "var(--ws-border-soft)",
                              color: "var(--ws-ink-muted)",
                            }}
                          >
                            #{index + 1}
                          </span>

                          <div className="min-w-0 flex-1">
                            <div className="flex items-center gap-2 flex-wrap">
                              <span
                                className="font-display-serif text-base sm:text-lg font-bold break-words"
                                style={{ color: "var(--ws-ink)" }}
                              >
                                {vocab.word}
                              </span>
                              {vocab.partOfSpeech && (
                                <span
                                  className="text-xs italic"
                                  style={{ color: "var(--ws-ink-muted)" }}
                                >
                                  ({vocab.partOfSpeech})
                                </span>
                              )}
                              {vocab.cefrLevel && (
                                <span
                                  className="text-[11px] font-pixel px-1.5 py-0.5 border uppercase"
                                  style={{
                                    background: "var(--ws-paper)",
                                    borderColor: "var(--ws-soul)",
                                    color: "var(--ws-soul)",
                                  }}
                                >
                                  {vocab.cefrLevel}
                                </span>
                              )}
                              <button
                                type="button"
                                onClick={() => handlePlayWordAudio(vocab)}
                                disabled={playingVocabId === vocab.id}
                                className="p-1 border transition-opacity disabled:opacity-50"
                                style={{
                                  background: "var(--ws-paper)",
                                  borderColor: "var(--ws-border-soft)",
                                  color: "var(--ws-soul)",
                                }}
                                title={t("session_preview.play_audio")}
                                aria-label={t("session_preview.play_audio")}
                              >
                                <svg
                                  className={`w-3.5 h-3.5 ${
                                    playingVocabId === vocab.id ? "animate-pulse" : ""
                                  }`}
                                  fill="currentColor"
                                  viewBox="0 0 20 20"
                                >
                                  <path
                                    fillRule="evenodd"
                                    d="M9.383 3.076A1 1 0 0110 4v12a1 1 0 01-1.617.784L4.586 13H2a1 1 0 01-1-1V8a1 1 0 011-1h2.586l3.797-3.784a1 1 0 011 .076z"
                                    clipRule="evenodd"
                                  />
                                </svg>
                              </button>
                            </div>

                            {vocab.pronunciation && (
                              <div
                                className="font-mono text-xs mt-0.5"
                                style={{ color: "var(--ws-soul)" }}
                              >
                                {vocab.pronunciation}
                              </div>
                            )}

                            <div
                              className="text-sm font-medium mt-1 break-words"
                              style={{ color: "var(--ws-ink)" }}
                            >
                              {vocab.meaning}
                            </div>

                            {vocab.exampleSentence && (
                              <p
                                className="text-xs italic mt-1 line-clamp-1"
                                style={{ color: "var(--ws-ink-muted)" }}
                              >
                                &ldquo;{vocab.exampleSentence}&rdquo;
                              </p>
                            )}
                          </div>
                        </div>

                        {!preview.hasActiveSession && (
                          <button
                            type="button"
                            disabled={disableSwap}
                            onClick={() => void handleSwapWord(vocab.id)}
                            className="pixel-btn-base pixel-btn-ghost !min-h-[36px] !py-1.5 !px-3 text-xs shrink-0"
                            title={
                              preview.canSwap
                                ? t("session_preview.swap_btn")
                                : t("session_preview.no_swap_left")
                            }
                          >
                            <PixelRefreshIcon
                              size={13}
                              className={isSwappingThis ? "animate-spin" : ""}
                            />
                            <span>
                              {isSwappingThis
                                ? t("session_preview.swapping_btn")
                                : t("session_preview.swap_btn")}
                            </span>
                          </button>
                        )}
                      </motion.div>
                    );
                  })}
                </AnimatePresence>
              </div>
            </>
          ) : null}
        </div>

        {/* Footer */}
        <div
          className="flex flex-wrap items-center justify-end gap-2.5 px-4 sm:px-5 py-3.5 border-t"
          style={{
            background: "var(--ws-paper-alt)",
            borderColor: "var(--ws-border-soft)",
          }}
        >
          <button
            type="button"
            disabled={starting}
            onClick={onClose}
            className="pixel-btn-base pixel-btn-ghost !min-h-[40px] !py-1.5 !px-4 text-xs"
          >
            {t("session_preview.cancel_btn")}
          </button>

          {canConfirm && (
            <button
              type="button"
              disabled={starting || swappingVocabId !== null}
              onClick={() => void handleConfirmStart()}
              className="pixel-btn-base pixel-btn-amber !min-h-[40px] !py-1.5 !px-5 text-xs sm:text-sm"
            >
              <span>
                {starting
                  ? t("session_preview.starting_btn")
                  : preview.hasActiveSession
                  ? t("session_preview.resume_btn")
                  : t("session_preview.start_btn", { count: wordCount })}
              </span>
              <PixelArrowIcon size={13} />
            </button>
          )}
        </div>
      </motion.div>
    </div>
  );
};

export default LearningSessionPreviewModal;

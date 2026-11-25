/* eslint-disable @typescript-eslint/no-explicit-any */
import { useState, useEffect } from "react";
import { useParams, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import rootI18n from "../../i18n";
import VocabSetHeroSection from "./components/VocabSetHeroSection";
import { fetchVocabularySetDetail, updateVocabularySet, publishVocabularySet, fetchMySetProgress, unregisterVocabularySet, updateVocabCore } from "../../services/vocabularySet";
import { createLearningSession, fetchLearningSessionPreview, swapPreviewVocabulary } from "../../services/learningSession";
import { AppendixPageFrame } from "../../shared/components/book-shell";
import VocabularyList from "./components/VocabularyList";
import LearningSessionPreviewModal from "./components/LearningSessionPreviewModal";
import { getUserVocabularySets, registerVocabularySet } from "../../services/user";
import { fetchPets } from "../../services/pet";
import PetCard from "../../shared/components/PetCard/PetCard";
import type { UserVocabularySetDto } from "../../types/UserDto";
import type { LearningSessionPreviewDto } from "../../types/LearningSessionDto";
import { extractApiError } from "../../shared/errors";
import type { PetDto } from "../../types/PetDto";
import type { VocabularySetProgressDto, VocabularyDetailDto, UpdateVocabularyCoreDto } from "../../types/VocabularySetDto";
import { useAuth } from "../../hooks/Auth/useAuth";

interface VocabularySetMeta {
  id: number;
  title: string;
  description: string | null;
  theme: string;
  difficultyLevel: string;
  imageUrl?: string;
  isPublic: boolean;
  createdById?: number;
}

const VocabularySetDetail: React.FC = () => {
  const { t } = useTranslation('vocabulary');
  const { id } = useParams<{ id: string }>();
  const [meta, setMeta] = useState<VocabularySetMeta | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [isLoading, setIsLoading] = useState(false);
  const [userSetInfo, setUserSetInfo] = useState<UserVocabularySetDto | null>(null);
  const [pets, setPets] = useState<PetDto[]>([]);
  const [showPetsModal, setShowPetsModal] = useState<boolean>(false);
  const [petsLoading, setPetsLoading] = useState<boolean>(false);
  const [petsError, setPetsError] = useState<string | null>(null);
  const navigate = useNavigate();
  const { user } = useAuth();

  // ── Unregister ─────────────────────────────────────────────────────────────
  const [unregistering, setUnregistering] = useState(false);

  // ── Edit set modal ─────────────────────────────────────────────────────────
  const [showEditModal, setShowEditModal] = useState(false);
  const [editTitle, setEditTitle] = useState('');
  const [editDescription, setEditDescription] = useState('');
  const [editSaving, setEditSaving] = useState(false);
  const [editError, setEditError] = useState('');

  // ── Publish ────────────────────────────────────────────────────────────────
  const [publishing, setPublishing] = useState(false);

  // ── Vocab detail popup ─────────────────────────────────────────────────────
  const [detailVocab, setDetailVocab] = useState<VocabularyDetailDto | null>(null);
  const [isPlayingAudio, setIsPlayingAudio] = useState(false);
  const [isPlayingExample, setIsPlayingExample] = useState(false);

  // ── Edit core vocab (inside detail popup) ─────────────────────────────────
  const [isEditingDetail, setIsEditingDetail] = useState(false);
  const [editCoreWord, setEditCoreWord] = useState('');
  const [editCoreMeaning, setEditCoreMeaning] = useState('');
  const [editCorePronunciation, setEditCorePronunciation] = useState('');
  const [editCoreExample, setEditCoreExample] = useState('');
  const [editCoreDesc, setEditCoreDesc] = useState('');
  const [editCoreSaving, setEditCoreSaving] = useState(false);
  const [editCoreError, setEditCoreError] = useState('');
  const [vocabListKey, setVocabListKey] = useState(0);

  // ── Progress ───────────────────────────────────────────────────────────────
  const [progress, setProgress] = useState<VocabularySetProgressDto | null>(null);
  const [showProgress, setShowProgress] = useState(true);

  // ── Session preview modal ──────────────────────────────────────────────────
  const [showPreviewModal, setShowPreviewModal] = useState(false);
  const [previewData, setPreviewData] = useState<LearningSessionPreviewDto | null>(null);
  const [previewLoading, setPreviewLoading] = useState(false);
  const [previewError, setPreviewError] = useState<string | null>(null);
  const [swappingVocabId, setSwappingVocabId] = useState<number | null>(null);
  const [skippedVocabIds, setSkippedVocabIds] = useState<number[]>([]);
  const [lastSwapNote, setLastSwapNote] = useState<string | null>(null);

  const isOwner = !!user && !!meta?.createdById && user.id === meta.createdById;

  const loadSessionPreview = async () => {
    setPreviewLoading(true);
    setPreviewError(null);
    setSkippedVocabIds([]);
    setLastSwapNote(null);
    try {
      const data = await fetchLearningSessionPreview(Number(id));
      setPreviewData(data);
    } catch (err: unknown) {
      setPreviewError(extractApiError(err).message);
    } finally {
      setPreviewLoading(false);
    }
  };

  const handleOpenSessionPreview = () => {
    setError(null);
    setShowPreviewModal(true);
    void loadSessionPreview();
  };

  const handleSwapPreviewWord = async (vocabId: number) => {
    if (!previewData || previewData.hasActiveSession || !previewData.canSwap || swappingVocabId !== null) {
      return;
    }
    const targetIndex = previewData.vocabularies.findIndex(v => v.id === vocabId);
    if (targetIndex < 0) return;

    const oldWord = previewData.vocabularies[targetIndex].word;
    const excludeIds = Array.from(
      new Set([...previewData.vocabularies.map(v => v.id), ...skippedVocabIds])
    );

    setSwappingVocabId(vocabId);
    setPreviewError(null);
    try {
      const res = await swapPreviewVocabulary(Number(id), excludeIds);
      setPreviewData(prev => {
        if (!prev) return prev;
        const nextVocabs = [...prev.vocabularies];
        const idx = nextVocabs.findIndex(v => v.id === vocabId);
        if (idx >= 0) {
          nextVocabs[idx] = res.replacementVocabulary;
        }
        return {
          ...prev,
          vocabularies: nextVocabs,
          remainingSwapCandidates: res.remainingSwapCandidates,
          canSwap: res.canSwap,
        };
      });
      setSkippedVocabIds(prev => (prev.includes(vocabId) ? prev : [...prev, vocabId]));
      setLastSwapNote(
        t('session_preview.swapped_note', {
          oldWord,
          newWord: res.replacementVocabulary.word,
        })
      );
    } catch (err: unknown) {
      setPreviewError(extractApiError(err).message);
    } finally {
      setSwappingVocabId(null);
    }
  };

  const handleConfirmStartSession = async () => {
    if (!previewData) return;
    setError(null);
    setPreviewError(null);
    setIsLoading(true);
    try {
      const selectedIds = previewData.hasActiveSession
        ? undefined
        : previewData.vocabularies.map(v => v.id);
      const session = await createLearningSession(Number(id), selectedIds);
      setShowPreviewModal(false);
      navigate(`/learningSession/${session.id}?mode=learning`, {
        state: {
          petId: session.petId,
          catchRate: session.catchRate,
          currentCorrectAnswered: session.currentCorrectAnswered,
          buffPetId: session.buffPetId,
          buffName: session.buffName,
          buffDescription: session.buffDescription,
          buffIcon: session.buffIcon,
          petXpMultiplier: session.petXpMultiplier,
          petCatchBonus: session.petCatchBonus,
          petHintShield: session.petHintShield,
          petReducePenalty: session.petReducePenalty,
        },
      });
    } catch (err: unknown) {
      setPreviewError(extractApiError(err).message);
    } finally {
      setIsLoading(false);
    }
  };

  const handleRegisterSet = async () => {
    setError(null);
    setIsLoading(true);
    try {
      const userVocabSet = await registerVocabularySet(Number(id));
      if (userVocabSet) setUserSetInfo(userVocabSet);
    } catch (err: unknown) {
      setError(extractApiError(err).message);
    } finally {
      setIsLoading(false);
    }
  };

  // Only open pets modal when logged in
  const handleShowPets = async () => {
    if (!user) return;
    setPetsLoading(true);
    setPetsError(null);
    setShowPetsModal(true);
    try {
      const filters = { vocabularySetId: Number(id), pageSize: 20 };
      const data = await fetchPets(filters);
      setPets(data);
    } catch {
      setPetsError(t('set_detail.pets_load_error'));
    } finally {
      setPetsLoading(false);
    }
  };

  // ── Unregister handler ────────────────────────────────────────────────────
  const handleUnregister = async () => {
    if (!window.confirm(t('set_detail.unregister_confirm'))) return;
    setUnregistering(true);
    try {
      await unregisterVocabularySet(Number(id));
      setUserSetInfo(null);
      setProgress(null);
    } catch {
      // ignore
    } finally {
      setUnregistering(false);
    }
  };

  // ── Edit set handlers ──────────────────────────────────────────────────────
  const openEditModal = () => {
    if (!meta) return;
    setEditTitle(meta.title);
    setEditDescription(meta.description || '');
    setEditError('');
    setShowEditModal(true);
  };

  const handleSaveEdit = async () => {
    if (!meta) return;
    if (!editTitle.trim()) { setEditError(t('set_detail.err_title_empty')); return; }
    if (editDescription.length > 300) { setEditError(t('set_detail.err_desc_max')); return; }
    setEditError('');
    setEditSaving(true);
    try {
      await updateVocabularySet(meta.id, {
        ...meta,
        title: editTitle.trim(),
        description: editDescription || null,
        isActive: true,
        vocabularyIds: [],
      } as any);
      setMeta(prev => prev ? { ...prev, title: editTitle.trim(), description: editDescription || null } : prev);
      setShowEditModal(false);
    } catch {
      // ignore — keep modal open
    } finally {
      setEditSaving(false);
    }
  };

  // ── Publish handler ────────────────────────────────────────────────────────
  const handlePublish = async () => {
    if (!meta) return;
    setPublishing(true);
    try {
      await publishVocabularySet(meta.id);
      setMeta(prev => prev ? { ...prev, isPublic: true } : prev);
    } catch {
      // ignore
    } finally {
      setPublishing(false);
    }
  };

  // ── Vocab detail popup ─────────────────────────────────────────────────────
  const [editCoreImageFile, setEditCoreImageFile] = useState<File | null>(null);
  const [editCoreImagePreview, setEditCoreImagePreview] = useState<string | null>(null);

  const openDetailEdit = (vocab: VocabularyDetailDto) => {
    setEditCoreWord(vocab.word ?? '');
    setEditCoreMeaning(vocab.meaning ?? '');
    setEditCorePronunciation(vocab.pronunciation ?? '');
    setEditCoreExample(vocab.exampleSentence ?? '');
    setEditCoreDesc(vocab.description ?? '');
    setEditCoreImageFile(null);
    setEditCoreImagePreview(null);
    setEditCoreError('');
    setIsEditingDetail(true);
  };

  const handleSaveCoreEdit = async () => {
    if (!detailVocab || !meta) return;
    if (!editCoreWord.trim()) { setEditCoreError(t('set_detail.err_word_empty')); return; }
    setEditCoreSaving(true);
    setEditCoreError('');
    try {
      const dto: UpdateVocabularyCoreDto = {
        word: editCoreWord.trim(),
        meaning: editCoreMeaning,
        pronunciation: editCorePronunciation,
        exampleSentence: editCoreExample,
        description: editCoreDesc,
      };
      const updated = await updateVocabCore(meta.id, detailVocab.id, dto, editCoreImageFile);
      // Merge updated fields back into detailVocab for immediate display
      setDetailVocab(prev => prev ? {
        ...prev,
        word: (updated as unknown as Record<string, string>).word ?? prev.word,
        meaning: (updated as unknown as Record<string, string>).meaning ?? prev.meaning,
        pronunciation: (updated as unknown as Record<string, string>).pronunciation ?? prev.pronunciation,
        exampleSentence: (updated as unknown as Record<string, string>).exampleSentence ?? prev.exampleSentence,
        description: (updated as unknown as Record<string, string>).description ?? prev.description,
        imageUrl: (updated as unknown as Record<string, string>).imageUrl ?? prev.imageUrl,
      } : prev);
      setEditCoreImageFile(null);
      setEditCoreImagePreview(null);
      setIsEditingDetail(false);
      setVocabListKey(k => k + 1); // force VocabularyList remount + re-fetch
    } catch (err: unknown) {
      const e = err as Record<string, unknown>;
      const data = (e?.response as Record<string, unknown> | undefined)?.data;
      setEditCoreError((typeof data === 'string' ? data : (data as Record<string, unknown> | undefined)?.message as string) || (e?.message as string) || t('set_detail.err_save'));
    } finally {
      setEditCoreSaving(false);
    }
  };

  const handlePlayAudio = (vocab: VocabularyDetailDto) => {
    if (vocab.pronunciationUrl) {
      setIsPlayingAudio(true);
      const audio = new Audio(vocab.pronunciationUrl);
      audio.onended = () => setIsPlayingAudio(false);
      audio.onerror = () => {
        // fallback to speechSynthesis
        const utterance = new SpeechSynthesisUtterance(vocab.word ?? '');
        utterance.lang = 'en-US';
        utterance.onend = () => setIsPlayingAudio(false);
        window.speechSynthesis.speak(utterance);
      };
      audio.play().catch(() => {
        const utterance = new SpeechSynthesisUtterance(vocab.word ?? '');
        utterance.lang = 'en-US';
        utterance.onend = () => setIsPlayingAudio(false);
        window.speechSynthesis.speak(utterance);
      });
    } else {
      setIsPlayingAudio(true);
      const utterance = new SpeechSynthesisUtterance(vocab.word ?? '');
      utterance.lang = 'en-US';
      utterance.onend = () => setIsPlayingAudio(false);
      window.speechSynthesis.speak(utterance);
    }
  };

  useEffect(() => {
    const fetchMeta = async () => {
      try {
        const data = await fetchVocabularySetDetail(Number(id), 1, 1);
        setMeta({
          id: data.id,
          title: data.title,
          description: data.description,
          theme: data.theme,
          difficultyLevel: data.difficultyLevel,
          imageUrl: data.imageUrl,
          isPublic: data.isPublic,
          createdById: data.createdById,
        });
      } catch {
        setError(rootI18n.t('vocabulary:set_detail.err_load_meta'));
      } finally {
        setLoading(false);
      }
    };
    if (id) fetchMeta();
  }, [id]);

  useEffect(() => {
    const fetchUserSetInfo = async () => {
      const userSets = await getUserVocabularySets(Number(id));
      setUserSetInfo(userSets);
    };
    if (id && user) fetchUserSetInfo();
  }, [user, id]);

  useEffect(() => {
    const fetchProgress = async () => {
      try {
        const data = await fetchMySetProgress(Number(id));
        setProgress(data);
      } catch { /* not registered or error — ignore */ }
    };
    if (id && user && userSetInfo) fetchProgress();
  }, [id, user, userSetInfo]);

  if (loading) {
    return (
      <AppendixPageFrame title={t('title')} backPath="/vocabularySet">
        <div className="ledger-box p-8 text-center font-pixel text-xs" style={{ background: 'var(--ws-paper-alt)', color: 'var(--ws-ink-muted)' }}>
          {t('set_detail.loading_meta')}
        </div>
      </AppendixPageFrame>
    );
  }
  if (error) {
    return (
      <AppendixPageFrame title={t('title')} backPath="/vocabularySet">
        <div className="ledger-box p-8 text-center font-pixel text-xs" style={{ background: 'var(--ws-paper-alt)', color: 'var(--ws-crimson)' }}>
          {error}
        </div>
      </AppendixPageFrame>
    );
  }
  if (!meta) {
    return (
      <AppendixPageFrame title={t('title')} backPath="/vocabularySet">
        <div className="ledger-box p-8 text-center font-pixel text-xs" style={{ background: 'var(--ws-paper-alt)', color: 'var(--ws-ink-muted)' }}>
          {t('set_detail.not_found')}
        </div>
      </AppendixPageFrame>
    );
  }

  const masteredPct = progress ? Math.round((progress.masteredCount / Math.max(progress.totalVocabularies, 1)) * 100) : 0;
  const actualNewCount = progress ? Math.max(0, progress.totalVocabularies - (progress.masteredCount + progress.reviewCount + progress.learningCount)) : 0;

  return (
    <AppendixPageFrame
      title={meta.title}
      subtitle={`${t(`themes.${meta.theme}`, { defaultValue: meta.theme })} · ${t(`difficulties.${meta.difficultyLevel}`, { defaultValue: meta.difficultyLevel })}`}
      backPath="/vocabularySet"
    >
      <div className="max-w-[1600px] mx-auto flex flex-col gap-5 font-noto">
        <VocabSetHeroSection
          title={meta.title}
          description={meta.description}
          isPublic={meta.isPublic}
          isLoggedIn={!!user}
          userSetInfo={userSetInfo}
          isLoading={isLoading}
          onLearnOrRegister={userSetInfo ? handleOpenSessionPreview : handleRegisterSet}
          onNavigateToLogin={() => navigate('/login')}
          petsLoading={petsLoading}
          onShowPets={handleShowPets}
          isOwner={isOwner}
          unregistering={unregistering}
          onUnregister={handleUnregister}
          publishing={publishing}
          onPublish={handlePublish}
          onEdit={openEditModal}
          progress={progress}
          showProgress={showProgress}
          onToggleProgress={() => setShowProgress(p => !p)}
        />

        {/* Progress section */}
        {user && userSetInfo && progress && showProgress && (
          <div className="ledger-box p-4 flex flex-col gap-4" style={{ background: 'var(--ws-paper-alt)' }}>
            <div className="flex items-center justify-between border-b pb-2" style={{ borderColor: 'var(--ws-border-soft)' }}>
              <span className="font-display-serif text-base font-bold" style={{ color: 'var(--ws-ink)' }}>
                {t('set_detail.progress_title')}
              </span>
              <span className="font-pixel text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                {t('set_detail.vocab_count', { count: progress.totalVocabularies })}
              </span>
            </div>

            <div className="flex flex-col sm:flex-row gap-5 items-center sm:items-start">
              {/* Donut chart */}
              {(() => {
                const total = progress.totalVocabularies;
                const r = 40; const cx = 50; const cy = 50;
                const circ = 2 * Math.PI * r;
                const segs = [
                  { v: progress.masteredCount, color: 'var(--ws-emerald)' },
                  { v: progress.reviewCount,   color: 'var(--ws-amber)' },
                  { v: progress.learningCount, color: 'var(--ws-soul)' },
                  { v: actualNewCount,         color: 'var(--ws-border-soft)' },
                ];
                let cum = 0;
                const arcs = segs.map(s => {
                  const arc = total > 0 ? (s.v / total) * circ : 0;
                  const offset = -cum;
                  cum += arc;
                  return { ...s, arc, offset };
                });
                return (
                  <svg viewBox="0 0 100 100" className="w-28 h-28 flex-shrink-0">
                    {total === 0 && <circle cx={cx} cy={cy} r={r} fill="none" stroke="var(--ws-border-soft)" strokeWidth="16" />}
                    {arcs.map((a, i) => a.arc > 0 && (
                      <circle key={i} cx={cx} cy={cy} r={r} fill="none" stroke={a.color}
                        strokeWidth="16" strokeDasharray={`${a.arc} ${circ}`}
                        strokeDashoffset={a.offset} transform="rotate(-90 50 50)" />
                    ))}
                    <text x="50" y="47" textAnchor="middle" fill="var(--ws-ink)" fontSize="14" fontWeight="bold">{masteredPct}%</text>
                    <text x="50" y="60" textAnchor="middle" fill="var(--ws-ink-muted)" fontSize="8">{t('set_detail.mastered_suffix')}</text>
                  </svg>
                );
              })()}

              {/* Breakdown bars */}
              <div className="flex-1 flex flex-col gap-2 w-full">
                {[
                  { key: 'mastered', label: t('set_detail.states.mastered'), count: progress.masteredCount, color: 'var(--ws-emerald)' },
                  { key: 'review',   label: t('set_detail.states.review'),   count: progress.reviewCount,   color: 'var(--ws-amber)' },
                  { key: 'learning', label: t('set_detail.states.learning'), count: progress.learningCount, color: 'var(--ws-soul)' },
                  { key: 'new',      label: t('set_detail.states.new'),      count: actualNewCount,         color: 'var(--ws-ink-muted)' },
                ].map(s => (
                  <div key={s.key} className="flex items-center gap-2 text-xs">
                    <span className="w-16 font-semibold" style={{ color: s.color }}>{s.label}</span>
                    <div className="flex-1 h-2 border overflow-hidden" style={{ background: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}>
                      <div
                        className="h-full transition-all"
                        style={{
                          width: progress.totalVocabularies > 0 ? `${(s.count / progress.totalVocabularies) * 100}%` : '0%',
                          backgroundColor: s.color,
                        }}
                      />
                    </div>
                    <span className="w-7 text-right font-mono" style={{ color: 'var(--ws-ink)' }}>{s.count}</span>
                  </div>
                ))}

                <div className="flex gap-4 mt-1 flex-wrap text-xs">
                  <span style={{ color: 'var(--ws-soul)' }}>{t('set_detail.accuracy')} <b>{progress.correctRate.toFixed(1)}%</b></span>
                  <span style={{ color: 'var(--ws-emerald)' }}>{t('set_detail.retention')} <b>{progress.overallRetentionScore.toFixed(1)}</b></span>
                </div>
              </div>
            </div>

            <div className="flex flex-col sm:flex-row gap-4 pt-2 border-t" style={{ borderColor: 'var(--ws-border-soft)' }}>
              {progress.activityHeatmap.length > 0 && (
                <div className="flex-1">
                  <div className="text-xs mb-1.5" style={{ color: 'var(--ws-ink-muted)' }}>{t('set_detail.activity_30d')}</div>
                  <div className="flex flex-wrap gap-0.5">
                    {progress.activityHeatmap.map((day) => {
                      const intensity = Math.min(day.reviewCount / 10, 1);
                      const alpha = 0.18 + intensity * 0.82;
                      return (
                        <div
                          key={day.date}
                          className="w-3 h-3 border"
                          style={{ backgroundColor: `rgba(47,125,90,${alpha})`, borderColor: 'var(--ws-border-soft)' }}
                          title={`${day.date}: ${day.reviewCount}`}
                        />
                      );
                    })}
                  </div>
                </div>
              )}
              {progress.weakVocabularies.length > 0 && (
                <div className="min-w-[180px]">
                  <div className="text-xs mb-1.5" style={{ color: 'var(--ws-ink-muted)' }}>{t('set_detail.weak_words')}</div>
                  {progress.weakVocabularies.map(w => (
                    <div
                      key={w.id}
                      className="text-xs flex justify-between border-b py-0.5 gap-2"
                      style={{ borderColor: 'var(--ws-border-soft)' }}
                    >
                      <span className="truncate font-semibold" style={{ color: 'var(--ws-crimson)' }}>{w.word}</span>
                      <span className="flex-shrink-0 font-mono" style={{ color: 'var(--ws-ink-muted)' }}>{Number(w.retentionScore).toFixed(0)}%</span>
                    </div>
                  ))}
                </div>
              )}
            </div>
          </div>
        )}

        {/* Vocabulary list */}
        <VocabularyList
          key={vocabListKey}
          setId={meta.id}
          pageSize={6}
          isOwner={isOwner}
          vocabMemoryStates={progress?.vocabMemoryStates}
          onClickVocab={(v) => setDetailVocab(v as unknown as VocabularyDetailDto)}
        />
      </div>

      {/* ── Pets modal ─────────────────────────────────────────────────────── */}
      {showPetsModal && (
        <div className="fixed inset-0 bg-black/75 flex justify-center items-center z-50 p-4 font-noto">
          <div className="double-ink p-5 w-full max-w-4xl max-h-[82vh] overflow-auto" style={{ background: 'var(--ws-paper)', color: 'var(--ws-ink)' }}>
            <div className="flex justify-between items-center mb-4 border-b pb-2.5" style={{ borderColor: 'var(--ws-border-soft)' }}>
              <h2 className="font-display-serif text-lg font-bold" style={{ color: 'var(--ws-ink)' }}>{t('set_detail.pets_modal_title')}</h2>
              <button
                type="button"
                className="px-2 py-0.5 border font-pixel text-sm"
                style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                onClick={() => setShowPetsModal(false)}
              >
                ✕
              </button>
            </div>
            {petsError && <div className="mb-3 text-sm" style={{ color: 'var(--ws-crimson)' }}>{petsError}</div>}
            {pets.length === 0 && !petsLoading && !petsError && (
              <div className="text-center py-6 text-sm" style={{ color: 'var(--ws-ink-muted)' }}>{t('set_detail.pets_empty')}</div>
            )}
            <div className="grid grid-cols-2 sm:grid-cols-4 md:grid-cols-5 gap-3">
              {pets.map(pet => <PetCard key={pet.id} pet={pet} />)}
            </div>
            {petsLoading && (
              <div className="text-center py-6 font-pixel text-xs" style={{ color: 'var(--ws-ink-muted)' }}>{t('set_detail.pets_loading')}</div>
            )}
          </div>
        </div>
      )}

      {/* ── Edit set modal ──────────────────────────────────────────────────── */}
      {showEditModal && (
        <div className="fixed inset-0 bg-black/75 flex justify-center items-center z-50 p-4 font-noto">
          <div className="double-ink p-5 w-full max-w-md" style={{ background: 'var(--ws-paper)', color: 'var(--ws-ink)' }}>
            <h2 className="font-display-serif text-lg font-bold mb-4" style={{ color: 'var(--ws-ink)' }}>{t('set_detail.edit_set_modal_title')}</h2>
            <div className="flex flex-col gap-3">
              <div>
                <label className="text-xs font-semibold mb-1 block" style={{ color: 'var(--ws-ink-muted)' }}>{t('set_detail.field_title')}</label>
                <input
                  value={editTitle}
                  onChange={e => { setEditTitle(e.target.value); if (e.target.value.trim()) setEditError(''); }}
                  className="w-full border px-3 py-2 text-sm focus:outline-none"
                  style={{
                    background: 'var(--ws-paper-alt)',
                    borderColor: editError && !editTitle.trim() ? 'var(--ws-crimson)' : 'var(--ws-border-soft)',
                    color: 'var(--ws-ink)',
                  }}
                />
                {editError && <p className="text-xs mt-1" style={{ color: 'var(--ws-crimson)' }}>{editError}</p>}
              </div>
              <div>
                <label className="text-xs font-semibold mb-1 block" style={{ color: 'var(--ws-ink-muted)' }}>
                  {t('set_detail.field_desc')} <span>({editDescription.length}/300)</span>
                </label>
                <textarea
                  value={editDescription}
                  onChange={e => setEditDescription(e.target.value)}
                  maxLength={300}
                  rows={3}
                  className="w-full border px-3 py-2 text-sm focus:outline-none"
                  style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                />
              </div>
            </div>
            <div className="flex justify-end gap-2.5 mt-5">
              <button
                type="button"
                onClick={() => setShowEditModal(false)}
                className="px-4 py-1.5 border font-pixel text-xs"
                style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
              >
                {t('set_detail.cancel')}
              </button>
              <button
                type="button"
                onClick={handleSaveEdit}
                disabled={editSaving}
                className="px-4 py-1.5 border font-pixel text-xs font-bold disabled:opacity-50"
                style={{ background: 'var(--ws-amber)', borderColor: 'var(--ws-border)', color: '#ffffff' }}
              >
                {editSaving ? t('set_detail.saving') : t('set_detail.save')}
              </button>
            </div>
          </div>
        </div>
      )}

      {/* ── Vocab detail popup ──────────────────────────────────────────────── */}
      {detailVocab && (
        <div
          className="fixed inset-0 bg-black/75 flex justify-center items-center z-50 p-4 font-noto"
          onClick={() => { setDetailVocab(null); setIsEditingDetail(false); }}
        >
          <div
            className="double-ink p-5 w-full max-w-md"
            style={{ background: 'var(--ws-paper)', color: 'var(--ws-ink)' }}
            onClick={e => e.stopPropagation()}
          >
            {!isEditingDetail ? (
              <>
                <div className="flex items-start justify-between mb-1">
                  <div className="flex items-center gap-2 flex-wrap">
                    <h2 className="font-display-serif text-2xl font-bold" style={{ color: 'var(--ws-ink)' }}>
                      {detailVocab.word}
                    </h2>
                    <button
                      type="button"
                      onClick={() => handlePlayAudio(detailVocab)}
                      disabled={isPlayingAudio}
                      className="disabled:opacity-50 transition-colors"
                      style={{ color: 'var(--ws-soul)' }}
                      title={t('set_detail.play_word')}
                    >
                      <svg className={`w-5 h-5 ${isPlayingAudio ? 'animate-pulse' : ''}`} fill="currentColor" viewBox="0 0 20 20">
                        <path fillRule="evenodd" d="M9.383 3.076A1 1 0 0110 4v12a1 1 0 01-1.617.784L4.586 13H2a1 1 0 01-1-1V8a1 1 0 011-1h2.586l3.797-3.784a1 1 0 011 .076z" clipRule="evenodd" />
                      </svg>
                    </button>
                  </div>
                  <div className="flex items-center gap-2 ml-4 flex-shrink-0">
                    {isOwner && (
                      <button
                        type="button"
                        onClick={() => openDetailEdit(detailVocab)}
                        className="transition-colors"
                        style={{ color: 'var(--ws-amber)' }}
                        title={t('set_detail.edit_vocab')}
                      >
                        <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15.232 5.232l3.536 3.536M9 13l6.293-6.293a1 1 0 011.414 0l1.586 1.586a1 1 0 010 1.414L12 16H9v-3z"/>
                        </svg>
                      </button>
                    )}
                    <button
                      type="button"
                      onClick={() => { setDetailVocab(null); setIsEditingDetail(false); }}
                      className="px-2 py-0.5 border font-pixel text-xs"
                      style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                    >
                      ✕
                    </button>
                  </div>
                </div>

                <span className="text-xs italic mb-2 block" style={{ color: 'var(--ws-ink-muted)' }}>
                  {detailVocab.partOfSpeech}
                </span>
                {detailVocab.pronunciation && (
                  <p className="font-mono text-sm mb-2.5" style={{ color: 'var(--ws-soul)' }}>
                    {detailVocab.pronunciation}
                  </p>
                )}
                <div className="text-lg font-semibold mb-2" style={{ color: 'var(--ws-ink)' }}>
                  {detailVocab.meaning}
                  {detailVocab.isCustomEdited && (
                    <span
                      className="ml-2 text-xs font-pixel px-1.5 py-0.5 border"
                      style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-amber)', color: 'var(--ws-amber)' }}
                    >
                      {t('set_detail.edited_badge')}
                    </span>
                  )}
                </div>
                {detailVocab.originalMeaning && (
                  <p className="text-xs line-through mb-2" style={{ color: 'var(--ws-ink-muted)' }}>
                    {detailVocab.originalMeaning}
                  </p>
                )}
                {detailVocab.exampleSentence && (
                  <div className="flex items-start gap-2 border-l-2 pl-3 mb-3" style={{ borderColor: 'var(--ws-soul)' }}>
                    <p className="text-sm italic flex-1" style={{ color: 'var(--ws-ink)' }}>"{detailVocab.exampleSentence}"</p>
                    <button
                      type="button"
                      onClick={() => {
                        if (!detailVocab.exampleSentence) return;
                        setIsPlayingExample(true);
                        if (detailVocab.exampleSentenceAudioUrl) {
                          const audio = new Audio(detailVocab.exampleSentenceAudioUrl);
                          audio.onended = () => setIsPlayingExample(false);
                          audio.onerror = () => {
                            const utt = new SpeechSynthesisUtterance(detailVocab.exampleSentence!);
                            utt.lang = 'en-US'; utt.onend = () => setIsPlayingExample(false);
                            window.speechSynthesis.speak(utt);
                          };
                          audio.play().catch(() => {
                            const utt = new SpeechSynthesisUtterance(detailVocab.exampleSentence!);
                            utt.lang = 'en-US'; utt.onend = () => setIsPlayingExample(false);
                            window.speechSynthesis.speak(utt);
                          });
                        } else {
                          const utterance = new SpeechSynthesisUtterance(detailVocab.exampleSentence);
                          utterance.lang = 'en-US'; utterance.onend = () => setIsPlayingExample(false);
                          window.speechSynthesis.speak(utterance);
                        }
                      }}
                      disabled={isPlayingExample}
                      className="disabled:opacity-50 flex-shrink-0 mt-0.5 transition-colors"
                      style={{ color: 'var(--ws-emerald)' }}
                      title={t('set_detail.play_example')}
                    >
                      <svg className={`w-4 h-4 ${isPlayingExample ? 'animate-pulse' : ''}`} fill="currentColor" viewBox="0 0 20 20">
                        <path fillRule="evenodd" d="M9.383 3.076A1 1 0 0110 4v12a1 1 0 01-1.617.784L4.586 13H2a1 1 0 01-1-1V8a1 1 0 011-1h2.586l3.797-3.784a1 1 0 011 .076z" clipRule="evenodd" />
                      </svg>
                    </button>
                  </div>
                )}
                {detailVocab.description && (
                  <p className="text-xs mb-3" style={{ color: 'var(--ws-ink-muted)' }}>{detailVocab.description}</p>
                )}
                {detailVocab.imageUrl && (
                  <img
                    src={detailVocab.imageUrl}
                    alt={detailVocab.word ?? ''}
                    className="w-full max-h-40 object-contain border mt-2"
                    style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)' }}
                  />
                )}
                <button
                  type="button"
                  onClick={() => { setDetailVocab(null); setIsEditingDetail(false); }}
                  className="mt-4 w-full py-2 border font-pixel text-xs"
                  style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                >
                  {t('set_detail.close')}
                </button>
              </>
            ) : (
              <>
                <div className="flex items-center justify-between mb-3">
                  <h3 className="font-display-serif text-base font-bold" style={{ color: 'var(--ws-ink)' }}>{t('set_detail.edit_vocab_title')}</h3>
                  <button
                    type="button"
                    onClick={() => setIsEditingDetail(false)}
                    className="px-2 py-0.5 border font-pixel text-xs"
                    style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                  >
                    ✕
                  </button>
                </div>

                <div className="flex flex-col gap-2">
                  {[
                    { key: 'word', label: t('set_detail.fields.word'), value: editCoreWord, set: setEditCoreWord, required: true },
                    { key: 'meaning', label: t('set_detail.fields.meaning'), value: editCoreMeaning, set: setEditCoreMeaning },
                    { key: 'pronunciation', label: t('set_detail.fields.pronunciation'), value: editCorePronunciation, set: setEditCorePronunciation },
                    { key: 'example', label: t('set_detail.fields.example'), value: editCoreExample, set: setEditCoreExample },
                    { key: 'description', label: t('set_detail.fields.description'), value: editCoreDesc, set: setEditCoreDesc },
                  ].map(f => (
                    <div key={f.key}>
                      <label className="text-xs mb-0.5 block" style={{ color: 'var(--ws-ink-muted)' }}>
                        {f.label}{f.required && <span style={{ color: 'var(--ws-crimson)' }} className="ml-0.5">*</span>}
                      </label>
                      <input
                        value={f.value}
                        onChange={e => { f.set(e.target.value); setEditCoreError(''); }}
                        className="w-full border px-3 py-1.5 text-sm focus:outline-none"
                        style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                      />
                    </div>
                  ))}
                </div>

                <div className="mt-3">
                  <label className="text-xs mb-1 block" style={{ color: 'var(--ws-ink-muted)' }}>{t('set_detail.image_label')}</label>
                  <div className="flex items-center gap-3">
                    {(editCoreImagePreview || detailVocab.imageUrl) && (
                      <img
                        src={editCoreImagePreview ?? detailVocab.imageUrl ?? ''}
                        alt=""
                        className="w-16 h-16 object-cover border flex-shrink-0"
                        style={{ borderColor: 'var(--ws-border-soft)' }}
                      />
                    )}
                    <label
                      className="cursor-pointer font-pixel text-xs px-3 py-1.5 border flex items-center gap-1.5"
                      style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                    >
                      {editCoreImageFile ? editCoreImageFile.name : t('set_detail.choose_image')}
                      <input
                        type="file"
                        accept="image/*"
                        className="hidden"
                        onChange={e => {
                          const f = e.target.files?.[0] ?? null;
                          setEditCoreImageFile(f);
                          setEditCoreImagePreview(f ? URL.createObjectURL(f) : null);
                        }}
                      />
                    </label>
                    {editCoreImageFile && (
                      <button
                        type="button"
                        onClick={() => { setEditCoreImageFile(null); setEditCoreImagePreview(null); }}
                        className="text-xs font-pixel"
                        style={{ color: 'var(--ws-crimson)' }}
                      >
                        {t('set_detail.clear_image')}
                      </button>
                    )}
                  </div>
                </div>

                {editCoreError && <p className="text-xs mt-2" style={{ color: 'var(--ws-crimson)' }}>{editCoreError}</p>}

                <div className="flex justify-end gap-2 mt-4">
                  <button
                    type="button"
                    onClick={() => setIsEditingDetail(false)}
                    disabled={editCoreSaving}
                    className="px-3 py-1.5 border font-pixel text-xs disabled:opacity-50"
                    style={{ background: 'var(--ws-paper-alt)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}
                  >
                    {t('set_detail.cancel')}
                  </button>
                  <button
                    type="button"
                    onClick={handleSaveCoreEdit}
                    disabled={editCoreSaving}
                    className="px-4 py-1.5 border font-pixel text-xs font-bold disabled:opacity-50"
                    style={{ background: 'var(--ws-amber)', borderColor: 'var(--ws-border)', color: '#ffffff' }}
                  >
                    {editCoreSaving ? t('set_detail.saving') : t('set_detail.save')}
                  </button>
                </div>
              </>
            )}
          </div>
        </div>
      )}
      <LearningSessionPreviewModal
        isOpen={showPreviewModal}
        setTitle={meta.title}
        preview={previewData}
        loading={previewLoading}
        error={previewError}
        swappingVocabId={swappingVocabId}
        starting={isLoading}
        skippedCount={skippedVocabIds.length}
        lastSwapNote={lastSwapNote}
        onSwapWord={handleSwapPreviewWord}
        onResetPreview={() => void loadSessionPreview()}
        onRetryLoad={() => void loadSessionPreview()}
        onConfirmStart={() => void handleConfirmStartSession()}
        onClose={() => {
          if (!isLoading) {
            setShowPreviewModal(false);
          }
        }}
      />
    </AppendixPageFrame>
  );
};

export default VocabularySetDetail;

import { useCallback, useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import rootI18n from '../../i18n';
import { useAudioRecorder } from '../../hooks/useAudioRecorder';
import { extractApiError } from '../../shared/errors';
import {
  assessPronunciation, fetchPronunciationWords, fetchVoiceConsent, grantVoiceConsent,
  recordPronunciationModelPlayback, validateAudioQuality, withdrawVoiceConsent, type PronunciationAssessResponse, type PronunciationWordDto,
  type ActionPromptDto,
} from '../../services/pronunciation';
import { ModelAudioPlayback, type ModelPlaybackRate } from './modelAudioPlayback';

const RECORDER_ERROR_KEYS = {
  'permission-denied': 'pronunciation.recorder_errors.permission-denied',
  'permission-blocked': 'pronunciation.recorder_errors.permission-blocked',
  'missing-device': 'pronunciation.recorder_errors.missing-device',
  'recording-failed': 'pronunciation.recorder_errors.recording-failed',
} as const;

export default function PronunciationSession() {
  const { t, i18n } = useTranslation('learning');
  const navigate = useNavigate();
  const [words, setWords] = useState<PronunciationWordDto[]>([]);
  const [index, setIndex] = useState(0);
  const [nextCursor, setNextCursor] = useState<string | null>(null);
  const [hasMore, setHasMore] = useState(false);
  const [emptyMessage, setEmptyMessage] = useState<string | null>(null);
  const [sessionComplete, setSessionComplete] = useState(false);
  const [loadingMore, setLoadingMore] = useState(false);
  const [loadMoreError, setLoadMoreError] = useState<string | null>(null);
  const [consent, setConsent] = useState(false);
  const [policyVersion, setPolicyVersion] = useState('voice-v1');
  const [loading, setLoading] = useState(true);
  const [assessment, setAssessment] = useState<PronunciationAssessResponse | null>(null);
  const [technicalError, setTechnicalError] = useState<string | null>(null);
  const [retryNetwork, setRetryNetwork] = useState(false);
  const [quotaRetryAt, setQuotaRetryAt] = useState<string | null>(null);
  const [quotaScope, setQuotaScope] = useState<string | null>(null);
  const [quotaVocabularyId, setQuotaVocabularyId] = useState<number | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [audioUrl, setAudioUrl] = useState<string | null>(null);
  const [modelPlaybackState, setModelPlaybackState] = useState<'loading' | 'ready' | 'playing' | 'error'>('loading');
  const [modelPlaybackRate, setModelPlaybackRate] = useState<ModelPlaybackRate>(1);
  const [targetAccent, setTargetAccent] = useState<'en-US' | 'en-GB'>('en-US');
  const [modelPlayer] = useState(() => new ModelAudioPlayback());
  const attemptIdRef = useRef<string | null>(null);
  const playbackResetTimerRef = useRef<number | null>(null);
  const recorder = useAudioRecorder(6000);
  const word = words[index];
  const accentVariants = word?.accentVariants?.length
    ? word.accentVariants
    : word?.audioModelSample ? [word.audioModelSample] : [];
  const selectedVariant = accentVariants.find(variant => variant.accentCode === targetAccent)
    ?? accentVariants[0];
  const modelAudioUrl = selectedVariant?.audioUrl ?? word?.pronunciationUrl;
  const quotaLocked = quotaRetryAt !== null && Date.parse(quotaRetryAt) > Date.now()
    && (quotaScope === 'USER_DAILY' || quotaVocabularyId === word?.vocabularyId);

  useEffect(() => {
    if (!quotaRetryAt) return;
    const delay = Date.parse(quotaRetryAt) - Date.now();
    if (delay <= 0) {
      setQuotaRetryAt(null); setQuotaScope(null); setQuotaVocabularyId(null); return;
    }
    const timer = window.setTimeout(() => {
      setQuotaRetryAt(null); setQuotaScope(null); setQuotaVocabularyId(null);
    }, Math.min(delay, 2_147_483_647));
    return () => window.clearTimeout(timer);
  }, [quotaRetryAt]);

  useEffect(() => {
    const variants = word?.accentVariants?.length
      ? word.accentVariants
      : word?.audioModelSample ? [word.audioModelSample] : [];
    setTargetAccent(word?.defaultAccentCode ?? variants[0]?.accentCode ?? 'en-US');
  }, [word]);

  useEffect(() => {
    if (!recorder.audioBlob) { setAudioUrl(null); return; }
    const url = URL.createObjectURL(recorder.audioBlob); setAudioUrl(url);
    return () => URL.revokeObjectURL(url);
  }, [recorder.audioBlob]);

  useEffect(() => {
    Promise.all([fetchPronunciationWords(), fetchVoiceConsent()])
      .then(([page, currentConsent]) => {
        setWords(page.items); setNextCursor(page.nextCursor); setHasMore(page.hasMore);
        setEmptyMessage(page.emptyMessage); setConsent(currentConsent.granted);
        setPolicyVersion(currentConsent.policyVersion);
      })
      .catch(() => setTechnicalError(rootI18n.t('learning:pronunciation.errors.load_session')))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => () => {
    if (playbackResetTimerRef.current !== null) window.clearTimeout(playbackResetTimerRef.current);
    modelPlayer.dispose();
  }, [modelPlayer]);

  useEffect(() => {
    modelPlayer.stop();
    if (playbackResetTimerRef.current !== null) window.clearTimeout(playbackResetTimerRef.current);
    if (!modelAudioUrl) { setModelPlaybackState('error'); return; }
    let active = true;
    setModelPlaybackState('loading');
    modelPlayer.preload(modelAudioUrl)
      .then(() => { if (active) setModelPlaybackState('ready'); })
      .catch(() => { if (active) setModelPlaybackState('error'); });
    const nextWord = words[index + 1];
    const nextUrl = nextWord?.audioModelSample?.audioUrl ?? nextWord?.pronunciationUrl;
    if (nextUrl) void modelPlayer.preload(nextUrl).catch(() => undefined);
    return () => { active = false; };
  }, [index, modelAudioUrl, modelPlayer, words]);

  const submit = useCallback(async () => {
    if (!consent || !word || !recorder.audioBlob || submitting || quotaLocked) return;
    setSubmitting(true); setTechnicalError(null); setRetryNetwork(false);
    try {
      await validateAudioQuality(recorder.audioBlob);
      const id = attemptIdRef.current ?? crypto.randomUUID();
      attemptIdRef.current = id;
      const result = await assessPronunciation(
        recorder.audioBlob, word.vocabularyId, id, recorder.durationMs, targetAccent);
      if (result.status !== 'Completed') setTechnicalError(t('pronunciation.errors.service_unavailable'));
      else setAssessment(result);
    } catch (error) {
      const appError = extractApiError(error);
      if (appError.code === 'PRONUNCIATION_QUOTA_EXCEEDED') {
        const retryAt = appError.retryAtUtc
          ?? new Date(Date.now() + (appError.retryAfterSeconds ?? 60) * 1000).toISOString();
        setQuotaRetryAt(retryAt);
        setQuotaScope(appError.scope ?? 'USER_DAILY');
        setQuotaVocabularyId(word.vocabularyId);
        setRetryNetwork(false);
        return;
      }
      if (appError.code === 'PRONUNCIATION_ACCENT_VARIANT_NOT_AVAILABLE') {
        setRetryNetwork(false);
        setTechnicalError(t('pronunciation.errors.variant_unavailable'));
        return;
      }
      const code = error instanceof Error ? error.message : '';
      const localAudioError = code.startsWith('AUDIO_') && code !== 'AUDIO_TOO_LARGE';
      setRetryNetwork(!localAudioError && code !== 'AUDIO_TOO_LARGE');
      setTechnicalError(code === 'AUDIO_TOO_LARGE' ? t('pronunciation.errors.audio_too_large')
        : code === 'AUDIO_SILENT' ? t('pronunciation.errors.audio_silent')
        : code === 'AUDIO_CLIPPED' ? t('pronunciation.errors.audio_clipped')
        : code === 'AUDIO_NOISY' ? t('pronunciation.errors.audio_noisy')
        : code === 'AUDIO_DECODE_FAILED' ? t('pronunciation.errors.audio_decode_failed')
        : t('pronunciation.errors.submit_failed'));
    } finally { setSubmitting(false); }
  }, [consent, quotaLocked, recorder.audioBlob, recorder.durationMs, submitting, t, targetAccent, word]);

  const resetAttempt = () => { attemptIdRef.current = null; setAssessment(null); setTechnicalError(null); setRetryNetwork(false); setLoadMoreError(null); recorder.reset(); };
  const changeAccent = (accent: 'en-US' | 'en-GB') => {
    if (accent === targetAccent) return;
    modelPlayer.stop();
    resetAttempt();
    setTargetAccent(accent);
  };
  const next = async () => {
    if (index + 1 < words.length) { resetAttempt(); setIndex(current => current + 1); return; }
    if (!hasMore || !nextCursor) { resetAttempt(); setSessionComplete(true); return; }
    setLoadingMore(true); setLoadMoreError(null);
    try {
      const page = await fetchPronunciationWords(10, nextCursor);
      if (page.items.length === 0) { resetAttempt(); setEmptyMessage(page.emptyMessage); setSessionComplete(true); return; }
      resetAttempt();
      setWords(current => [...current, ...page.items]);
      setIndex(current => current + 1);
      setNextCursor(page.nextCursor); setHasMore(page.hasMore);
    } catch {
      setLoadMoreError(t('pronunciation.errors.load_more_failed'));
    } finally { setLoadingMore(false); }
  };
  const withdraw = async () => { recorder.stopAll(); await withdrawVoiceConsent(); setConsent(false); resetAttempt(); };
  const playModel = async (rate: ModelPlaybackRate) => {
    if (!modelAudioUrl || modelPlaybackState === 'loading') return;
    setModelPlaybackRate(rate); setModelPlaybackState('playing');
    try {
      const playback = await modelPlayer.play(modelAudioUrl, rate);
      void recordPronunciationModelPlayback({
        playbackEventId: crypto.randomUUID(), vocabularyId: word.vocabularyId, playbackRate: rate,
        cacheHit: playback.cacheHit, startLatencyMs: Math.min(playback.startLatencyMs, 60_000),
      }).catch(() => undefined);
      if (playbackResetTimerRef.current !== null) window.clearTimeout(playbackResetTimerRef.current);
      const durationMs = selectedVariant?.durationMs ?? 1500;
      playbackResetTimerRef.current = window.setTimeout(() => setModelPlaybackState('ready'),
        Math.ceil(durationMs / rate));
    } catch { setModelPlaybackState('error'); }
  };
  const runSuggestedAction = (action: ActionPromptDto) => {
    if (action.actionType === 'NEXT_WORD') void next();
    else if (action.actionType === 'RETRY') resetAttempt();
    else if (action.actionType === 'SLOW_PLAYBACK') void playModel(.75);
    else void playModel(1);
  };

  if (loading) {
    return (
      <main className="min-h-screen desk-bg grid place-items-center p-4">
        <div className="double-ink rounded-lg px-8 py-6 font-pixel text-base" style={{ color: 'var(--ws-ink)' }}>
          {t('pronunciation.loading')}
        </div>
      </main>
    );
  }
  if (sessionComplete) {
    return (
      <main className="min-h-screen desk-bg grid place-items-center p-4">
        <section className="double-ink rounded-lg p-7 sm:p-8 max-w-md w-full text-center space-y-4">
          <h1 className="font-pixel text-2xl font-bold" style={{ color: 'var(--ws-emerald)' }}>
            {t('pronunciation.session_complete')}
          </h1>
          <p className="font-noto text-sm" style={{ color: 'var(--ws-ink-muted)' }}>
            {emptyMessage ?? t('pronunciation.complete_desc')}
          </p>
          <button
            className="desk-tool px-5 py-2 rounded font-pixel text-sm font-bold cursor-pointer"
            onClick={() => navigate(-1)}
          >
            {t('pronunciation.back')}
          </button>
        </section>
      </main>
    );
  }
  if (!word) {
    return (
      <main className="min-h-screen desk-bg grid place-items-center p-4">
        <div className="double-ink rounded-lg p-7 max-w-md w-full text-center space-y-4">
          <p className="font-noto text-sm" style={{ color: 'var(--ws-ink)' }}>
            {emptyMessage ?? t('pronunciation.empty_desc')}
          </p>
          <button
            className="desk-tool px-5 py-2 rounded font-pixel text-sm font-bold cursor-pointer"
            onClick={() => navigate(-1)}
          >
            {t('pronunciation.back')}
          </button>
        </div>
      </main>
    );
  }

  return (
    <main className="min-h-screen desk-bg p-3 sm:p-5 flex items-center justify-center">
      <div className="double-ink rounded-lg max-w-4xl w-full p-5 sm:p-8 space-y-5">
        <header
          className="flex justify-between items-center pb-3 border-b-2"
          style={{ borderColor: 'var(--ws-border-soft)' }}
        >
          <button
            onClick={() => navigate(-1)}
            className="desk-tool px-3.5 py-1.5 rounded font-pixel text-sm font-bold cursor-pointer"
          >
            {t('pronunciation.exit')}
          </button>
          <span
            className="font-pixel text-sm font-bold uppercase tracking-widest"
            style={{ color: 'var(--ws-soul)' }}
          >
            {t('pronunciation.title')}
          </span>
          <span className="font-pixel text-sm font-bold" style={{ color: 'var(--ws-ink-muted)' }}>
            {index + 1} / {words.length}
          </span>
        </header>

        <section className="ledger-box rounded p-5 text-center space-y-4">
          {!consent && (
            <div>
              <h1 className="text-3xl sm:text-4xl font-pixel font-bold" style={{ color: 'var(--ws-ink)' }}>
                {word.word}
              </h1>
              {(selectedVariant?.ipaTranscript ?? word.ipaTranscription) && (
                <p className="font-mono text-base mt-2" style={{ color: 'var(--ws-soul)' }}>
                  {selectedVariant?.ipaTranscript ?? word.ipaTranscription}
                </p>
              )}
              <p className="font-noto text-base mt-1" style={{ color: 'var(--ws-ink-muted)' }}>
                {word.meaning}
              </p>
            </div>
          )}
          {accentVariants.length > 1 && (
            <div className="flex justify-center gap-2" role="group" aria-label={t('pronunciation.accent_group_aria')}>
              {accentVariants.map(variant => {
                const isSelected = variant.accentCode === targetAccent;
                return (
                  <button
                    key={variant.accentCode}
                    type="button"
                    aria-pressed={isSelected}
                    className="rounded-full border-2 px-4 py-1 text-xs font-pixel font-bold cursor-pointer transition-colors"
                    style={
                      isSelected
                        ? {
                            borderColor: 'var(--ws-soul)',
                            backgroundColor: 'var(--ws-soul-soft)',
                            color: 'var(--ws-soul)',
                          }
                        : {
                            borderColor: 'var(--ws-border-soft)',
                            backgroundColor: 'var(--ws-paper)',
                            color: 'var(--ws-ink-muted)',
                          }
                    }
                    onClick={() => changeAccent(variant.accentCode)}
                  >
                    {variant.accentCode === 'en-GB' ? t('pronunciation.accent_uk') : t('pronunciation.accent_us')}
                  </button>
                );
              })}
            </div>
          )}
          <div className="grid grid-cols-2 gap-3">
            <button
              type="button"
              disabled={!modelAudioUrl || modelPlaybackState === 'loading'}
              className="desk-tool rounded py-2.5 px-3 font-pixel text-sm font-bold disabled:opacity-40 cursor-pointer"
              onClick={() => void playModel(1)}
            >
              {modelPlaybackState === 'playing' && modelPlaybackRate === 1 ? t('pronunciation.playing_model') : t('pronunciation.play_model')}
            </button>
            <button
              type="button"
              disabled={!modelAudioUrl || modelPlaybackState === 'loading'}
              className="desk-tool rounded py-2.5 px-3 font-pixel text-sm font-bold disabled:opacity-40 cursor-pointer"
              onClick={() => void playModel(.75)}
            >
              {modelPlaybackState === 'playing' && modelPlaybackRate === .75 ? t('pronunciation.playing_slow') : t('pronunciation.play_slow')}
            </button>
          </div>
          {modelPlaybackState === 'loading' && (
            <p className="text-xs font-noto" style={{ color: 'var(--ws-ink-muted)' }}>
              {t('pronunciation.preloading_model')}
            </p>
          )}
          {modelPlaybackState === 'error' && (
            <p className="text-sm font-noto" style={{ color: 'var(--ws-brass)' }}>
              {t('pronunciation.model_error')}
            </p>
          )}
          <p className="text-xs font-noto" style={{ color: 'var(--ws-ink-muted)' }}>
            {t('pronunciation.replay_note')}
          </p>
          {(selectedVariant?.provenance ?? word.audioAttribution) && (
            <p className="text-xs font-noto" style={{ color: 'var(--ws-ink-muted)' }}>
              {t('pronunciation.audio_credit')}{' '}
              <a
                className="underline"
                href={selectedVariant?.provenance.sourceUrl ?? word.audioAttribution?.sourceUrl}
                target="_blank"
                rel="noreferrer"
              >
                {selectedVariant?.provenance.creator ?? word.audioAttribution?.creator}
              </a>
              {' · '}
              <a
                className="underline"
                href={selectedVariant?.provenance.licenseUrl ?? word.audioAttribution?.licenseUrl}
                target="_blank"
                rel="noreferrer"
              >
                {selectedVariant?.provenance.license ?? word.audioAttribution?.license}
              </a>
            </p>
          )}
        </section>

        {!consent ? (
          <section className="ledger-box rounded p-6 space-y-4 border-2" style={{ borderColor: 'var(--ws-soul)' }}>
            <h1 className="font-pixel text-xl font-bold" style={{ color: 'var(--ws-ink)' }}>
              {t('pronunciation.consent_title')}
            </h1>
            <p className="font-noto text-sm leading-relaxed" style={{ color: 'var(--ws-ink-muted)' }}>
              {t('pronunciation.consent_desc', { policyVersion })}
            </p>
            <button
              className="w-full rounded py-3 font-pixel font-bold text-sm border-2 cursor-pointer transition-opacity hover:opacity-90"
              style={{
                backgroundColor: 'var(--ws-soul)',
                borderColor: 'var(--ws-border)',
                color: 'var(--ws-text-on-soul)',
              }}
              onClick={async () => {
                const result = await grantVoiceConsent();
                setConsent(result.granted);
              }}
            >
              {t('pronunciation.consent_accept')}
            </button>
          </section>
        ) : (
          <>
            <section className="ledger-box rounded p-6 text-center">
              <h1 className="text-3xl sm:text-4xl font-pixel font-bold" style={{ color: 'var(--ws-ink)' }}>
                {word.word}
              </h1>
              {(selectedVariant?.ipaTranscript ?? word.ipaTranscription) && (
                <p className="font-mono text-sm mt-2" style={{ color: 'var(--ws-soul)' }}>
                  {selectedVariant?.ipaTranscript ?? word.ipaTranscription}
                </p>
              )}
              <p className="font-noto text-base mt-1.5" style={{ color: 'var(--ws-ink-muted)' }}>
                {word.meaning}
              </p>
              {(selectedVariant?.provenance ?? word.audioAttribution) && (
                <p className="mt-3 text-xs font-noto" style={{ color: 'var(--ws-ink-muted)' }}>
                  {t('pronunciation.audio_credit')}{' '}
                  <a
                    className="underline"
                    href={selectedVariant?.provenance.sourceUrl ?? word.audioAttribution?.sourceUrl}
                    target="_blank"
                    rel="noreferrer"
                  >
                    {selectedVariant?.provenance.creator ?? word.audioAttribution?.creator}
                  </a>
                  {' · '}
                  <a
                    className="underline"
                    href={selectedVariant?.provenance.licenseUrl ?? word.audioAttribution?.licenseUrl}
                    target="_blank"
                    rel="noreferrer"
                  >
                    {selectedVariant?.provenance.license ?? word.audioAttribution?.license}
                  </a>
                </p>
              )}
            </section>

            {assessment?.status === 'Completed' && assessment.pronunciationScore !== null ? (
              <section
                className="ledger-box rounded p-6 text-center space-y-4 border-2"
                style={{ borderColor: 'var(--ws-emerald)' }}
              >
                <p className="text-xs font-pixel font-bold uppercase tracking-wider" style={{ color: 'var(--ws-emerald)' }}>
                  {t('pronunciation.scored_accent', { accent: assessment.targetAccent })}
                </p>
                <div
                  className="text-5xl font-pixel font-bold"
                  style={{ color: assessment.friendlyFeedback?.accentHighlightColor ?? 'var(--ws-emerald)' }}
                >
                  {Math.round(assessment.pronunciationScore)}
                </div>
                <div>
                  <h2 className="text-xl font-pixel font-bold" style={{ color: 'var(--ws-ink)' }}>
                    {assessment.friendlyFeedback?.headline ?? assessment.classification}
                  </h2>
                  {assessment.friendlyFeedback && (
                    <p className="mt-1 text-sm font-noto" style={{ color: 'var(--ws-ink-muted)' }}>
                      {assessment.friendlyFeedback.encouragementMessage}
                    </p>
                  )}
                  {assessment.consecutiveMasteredCount !== null && assessment.consecutiveMasteredCount > 0 && (
                    <p className="mt-2 text-xs font-pixel font-bold" style={{ color: 'var(--ws-brass)' }}>
                      {t('pronunciation.mastered_streak', { count: assessment.consecutiveMasteredCount })}
                    </p>
                  )}
                </div>
                <div className="grid grid-cols-3 gap-2 text-xs font-pixel">
                  <div className="rounded border py-2 px-1" style={{ backgroundColor: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}>
                    {t('pronunciation.score_accuracy', { score: Math.round(assessment.accuracyScore ?? 0) })}
                  </div>
                  <div className="rounded border py-2 px-1" style={{ backgroundColor: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}>
                    {t('pronunciation.score_fluency', { score: Math.round(assessment.fluencyScore ?? 0) })}
                  </div>
                  <div className="rounded border py-2 px-1" style={{ backgroundColor: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)', color: 'var(--ws-ink)' }}>
                    {t('pronunciation.score_completeness', { score: Math.round(assessment.completenessScore ?? 0) })}
                  </div>
                </div>
                {assessment.scoreCapReason && (
                  <p className="text-xs font-noto" style={{ color: 'var(--ws-brass)' }}>
                    {t('pronunciation.score_cap_note')}
                  </p>
                )}
                {!!assessment.priorityPhonemeFeedback?.priorityWeakPhonemes.length && (
                  <div className="space-y-2 text-left">
                    <h3 className="text-sm font-pixel font-bold" style={{ color: 'var(--ws-ink)' }}>
                      {t('pronunciation.priority_phonemes')}
                    </h3>
                    {assessment.priorityPhonemeFeedback.priorityWeakPhonemes.map(phoneme => (
                      <div
                        key={`${phoneme.phonemeIpa}-${phoneme.charStartIndex}`}
                        className="rounded border p-3 text-sm"
                        style={{ backgroundColor: 'var(--ws-paper)', borderColor: 'var(--ws-border-soft)' }}
                      >
                        <span className="font-mono font-bold" style={{ color: 'var(--ws-brass)' }}>
                          /{phoneme.phonemeIpa}/ · {Math.round(phoneme.score)}
                        </span>
                        <p className="mt-1 font-noto text-xs" style={{ color: 'var(--ws-ink-muted)' }}>
                          {phoneme.articulationTipVi}
                        </p>
                      </div>
                    ))}
                  </div>
                )}
                <div className="grid grid-cols-2 gap-3">
                  {(assessment.friendlyFeedback?.suggestedActions ?? []).map(action => (
                    <button
                      key={action.actionType}
                      disabled={action.actionType === 'NEXT_WORD' && loadingMore ||
                        (action.actionType === 'LISTEN_MODEL' || action.actionType === 'SLOW_PLAYBACK') && !modelAudioUrl}
                      className={`rounded py-2.5 px-3 font-pixel text-sm font-bold disabled:opacity-40 cursor-pointer ${action.isPrimary ? 'border-2' : 'desk-tool'}`}
                      style={
                        action.isPrimary
                          ? {
                              backgroundColor: 'var(--ws-soul)',
                              borderColor: 'var(--ws-border)',
                              color: 'var(--ws-text-on-soul)',
                            }
                          : undefined
                      }
                      onClick={() => runSuggestedAction(action)}
                    >
                      {action.actionType === 'NEXT_WORD' && loadingMore ? t('pronunciation.loading_more') : action.buttonLabel}
                    </button>
                  ))}
                </div>
                {loadMoreError && (
                  <p className="text-sm font-noto" style={{ color: 'var(--ws-brass)' }}>
                    {loadMoreError}
                  </p>
                )}
              </section>
            ) : (
              <section className="text-center space-y-4">
                {quotaLocked && quotaRetryAt && (
                  <div
                    className="ledger-box rounded border p-3 text-sm font-noto"
                    style={{ borderColor: 'var(--ws-soul)', color: 'var(--ws-ink)' }}
                  >
                    {quotaScope === 'VOCABULARY_DAILY' ? t('pronunciation.quota_word_daily') : t('pronunciation.quota_user_daily')}
                    {' '}{t('pronunciation.quota_reopen_note', { time: new Date(quotaRetryAt).toLocaleString(i18n.language?.startsWith('en') ? 'en-US' : 'vi-VN') })}
                  </div>
                )}
                {technicalError && (
                  <div
                    className="ledger-box rounded border p-3 text-sm font-noto"
                    style={{ borderColor: 'var(--ws-brass)', color: 'var(--ws-brass)' }}
                  >
                    {technicalError}
                  </div>
                )}
                {recorder.error && (
                  <p className="text-sm font-noto" style={{ color: 'var(--ws-crimson)' }}>
                    {t(RECORDER_ERROR_KEYS[recorder.error])}
                  </p>
                )}
                {!selectedVariant && (
                  <p className="text-sm font-noto" style={{ color: 'var(--ws-brass)' }}>
                    {t('pronunciation.no_verified_variant')}
                  </p>
                )}
                <button
                  disabled={submitting || !selectedVariant}
                  onClick={recorder.state === 'recording' ? recorder.stopRecording : recorder.startRecording}
                  className="w-20 h-20 rounded-full border-2 font-pixel text-2xl disabled:opacity-50 cursor-pointer shadow-md transition-transform hover:scale-105"
                  style={{
                    backgroundColor: recorder.state === 'recording' ? 'var(--ws-crimson)' : 'var(--ws-soul)',
                    borderColor: 'var(--ws-border)',
                    color: recorder.state === 'recording' ? '#ffffff' : 'var(--ws-text-on-soul)',
                  }}
                >
                  {submitting ? '…' : recorder.state === 'recording' ? '■' : '🎙️'}
                </button>
                <p className="text-xs font-noto" style={{ color: 'var(--ws-ink-muted)' }}>
                  {t('pronunciation.record_limits')}
                </p>
                {recorder.state === 'done' && recorder.audioBlob && !technicalError && (
                  <div className="space-y-3">
                    {audioUrl && <audio controls src={audioUrl} className="mx-auto" />}
                    <div className="flex gap-3 justify-center">
                      <button
                        className="desk-tool rounded px-5 py-2 font-pixel text-sm font-bold cursor-pointer"
                        onClick={resetAttempt}
                      >
                        {t('pronunciation.re_record')}
                      </button>
                      <button
                        disabled={quotaLocked}
                        className="rounded px-5 py-2 font-pixel text-sm font-bold border-2 disabled:opacity-40 cursor-pointer"
                        style={{
                          backgroundColor: 'var(--ws-soul)',
                          borderColor: 'var(--ws-border)',
                          color: 'var(--ws-text-on-soul)',
                        }}
                        onClick={() => void submit()}
                      >
                        {quotaLocked ? t('pronunciation.quota_locked_btn') : t('pronunciation.submit_score')}
                      </button>
                    </div>
                  </div>
                )}
                {technicalError && recorder.audioBlob && (retryNetwork
                  ? (
                    <button
                      className="desk-tool rounded px-5 py-2 font-pixel text-sm font-bold cursor-pointer"
                      onClick={() => void submit()}
                    >
                      {t('pronunciation.retry_submit')}
                    </button>
                  ) : (
                    <button
                      className="desk-tool rounded px-5 py-2 font-pixel text-sm font-bold cursor-pointer"
                      onClick={resetAttempt}
                    >
                      {t('pronunciation.re_record')}
                    </button>
                  ))}
                {quotaLocked && quotaScope === 'VOCABULARY_DAILY' && words.length > 1 && (
                  <button
                    className="desk-tool rounded px-5 py-2 font-pixel text-sm font-bold cursor-pointer"
                    onClick={() => void next()}
                  >
                    {t('pronunciation.next_word')}
                  </button>
                )}
              </section>
            )}
            <button
              className="w-full text-xs font-noto underline cursor-pointer pt-1"
              style={{ color: 'var(--ws-ink-muted)' }}
              onClick={() => void withdraw()}
            >
              {t('pronunciation.withdraw_consent')}
            </button>
          </>
        )}
      </div>
    </main>
  );
}

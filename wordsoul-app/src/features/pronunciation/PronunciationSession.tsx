import { useCallback, useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAudioRecorder } from '../../hooks/useAudioRecorder';
import { extractApiError } from '../../shared/errors';
import {
  assessPronunciation, fetchPronunciationWords, fetchVoiceConsent, grantVoiceConsent,
  recordPronunciationModelPlayback, validateAudioQuality, withdrawVoiceConsent, type PronunciationAssessResponse, type PronunciationWordDto,
  type ActionPromptDto,
} from '../../services/pronunciation';
import { ModelAudioPlayback, type ModelPlaybackRate } from './modelAudioPlayback';

const ACCENT = '#a78bfa';
const recorderErrors = {
  'permission-denied': 'Bạn đã từ chối quyền microphone. Hãy cấp quyền trong trình duyệt rồi thử lại.',
  'permission-blocked': 'Microphone đang bị chặn hoặc đang được ứng dụng khác sử dụng.',
  'missing-device': 'Không tìm thấy microphone trên thiết bị.',
  'recording-failed': 'Không thể ghi âm. Vui lòng thử lại.',
} as const;

export default function PronunciationSession() {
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
      .catch(() => setTechnicalError('Không thể tải phiên luyện phát âm.'))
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
      if (result.status !== 'Completed') setTechnicalError('Hệ thống chấm phát âm đang tạm thời không khả dụng. Vui lòng ghi lại để tạo lượt thử mới.');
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
        setTechnicalError('Biến thể phát âm đã chọn không còn khả dụng. Hãy tải lại danh sách luyện.');
        return;
      }
      const code = error instanceof Error ? error.message : '';
      const localAudioError = code.startsWith('AUDIO_') && code !== 'AUDIO_TOO_LARGE';
      setRetryNetwork(!localAudioError && code !== 'AUDIO_TOO_LARGE');
      setTechnicalError(code === 'AUDIO_TOO_LARGE' ? 'Bản ghi vượt quá 2 MB. Vui lòng ghi lại ngắn hơn.'
        : code === 'AUDIO_SILENT' ? 'Bản ghi quá nhỏ hoặc im lặng. Hãy nói gần microphone hơn.'
        : code === 'AUDIO_CLIPPED' ? 'Âm thanh bị vỡ. Hãy giảm âm lượng và ghi lại.'
        : code === 'AUDIO_NOISY' ? 'Môi trường quá nhiễu. Hãy chuyển đến nơi yên tĩnh hơn.'
        : code === 'AUDIO_DECODE_FAILED' ? 'Bản ghi bị hỏng hoặc không đọc được. Hãy ghi lại.'
        : 'Không thể gửi bản ghi. Bạn có thể thử lại mà không cần ghi âm lại.');
    } finally { setSubmitting(false); }
  }, [consent, quotaLocked, recorder.audioBlob, recorder.durationMs, submitting, targetAccent, word]);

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
      setLoadMoreError('Không thể tải trang tiếp theo. Hãy thử lại; nếu phiên đã hết hạn, hãy quay lại và mở phiên mới.');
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

  if (loading) return <main className="min-h-screen grid place-items-center bg-slate-950 text-white">Đang tải…</main>;
  if (sessionComplete) return <main className="min-h-screen grid place-items-center bg-slate-950 text-white p-6"><section className="text-center space-y-3"><h1 className="text-2xl font-semibold">Hoàn thành phiên luyện!</h1><p className="text-gray-300">{emptyMessage ?? 'Bạn đã hoàn thành danh sách luyện phát âm hiện tại.'}</p><button className="underline" onClick={() => navigate(-1)}>Quay lại</button></section></main>;
  if (!word) return <main className="min-h-screen grid place-items-center bg-slate-950 text-white">{emptyMessage ?? 'Chưa có từ đủ điều kiện để luyện.'}</main>;

  return (
    <main className="min-h-screen bg-slate-950 text-white p-5">
      <div className="max-w-lg mx-auto space-y-6">
        <header className="flex justify-between items-center">
          <button onClick={() => navigate(-1)} className="text-gray-400">← Thoát</button>
          <span className="font-pixel text-xs" style={{ color: ACCENT }}>PRONUNCIATION</span>
          <span className="text-xs text-gray-500">{index + 1}/{words.length}</span>
        </header>

        <section className="rounded-3xl border border-violet-400/30 p-5 text-center space-y-4">
          {!consent && (
            <div>
              <h1 className="text-3xl font-bold">{word.word}</h1>
              {(selectedVariant?.ipaTranscript ?? word.ipaTranscription) && <p className="text-gray-400 mt-2">{selectedVariant?.ipaTranscript ?? word.ipaTranscription}</p>}
              <p className="text-gray-500 mt-1">{word.meaning}</p>
            </div>
          )}
          {accentVariants.length > 1 && (
            <div className="flex justify-center gap-2" role="group" aria-label="Giọng phát âm">
              {accentVariants.map(variant => (
                <button key={variant.accentCode} type="button"
                  aria-pressed={variant.accentCode === targetAccent}
                  className={`rounded-full border px-4 py-1 text-sm ${variant.accentCode === targetAccent ? 'border-violet-300 bg-violet-400/20' : 'border-slate-600'}`}
                  onClick={() => changeAccent(variant.accentCode)}>
                  {variant.accentCode === 'en-GB' ? 'Anh-Anh' : 'Anh-Mỹ'}
                </button>
              ))}
            </div>
          )}
          <div className="grid grid-cols-2 gap-3">
            <button type="button" disabled={!modelAudioUrl || modelPlaybackState === 'loading'}
              className="rounded-xl border border-violet-300/40 py-2 disabled:opacity-40"
              onClick={() => void playModel(1)}>
              {modelPlaybackState === 'playing' && modelPlaybackRate === 1 ? 'Đang phát…' : '▶ Nghe mẫu'}
            </button>
            <button type="button" disabled={!modelAudioUrl || modelPlaybackState === 'loading'}
              className="rounded-xl border border-violet-300/40 py-2 disabled:opacity-40"
              onClick={() => void playModel(.75)}>
              {modelPlaybackState === 'playing' && modelPlaybackRate === .75 ? 'Đang phát chậm…' : '0.75x Nghe chậm'}
            </button>
          </div>
          {modelPlaybackState === 'loading' && <p className="text-xs text-gray-400">Đang tải trước audio mẫu…</p>}
          {modelPlaybackState === 'error' && (
            <p className="text-sm text-amber-300">Không tải được audio mẫu. Kiểm tra kết nối rồi bấm lại để thử lại.</p>
          )}
          <p className="text-xs text-gray-500">Nghe lại không giới hạn và không ảnh hưởng điểm hoặc lượt chấm.</p>
          {(selectedVariant?.provenance ?? word.audioAttribution) && (
            <p className="text-[11px] text-gray-500">
              Audio: <a className="underline" href={selectedVariant?.provenance.sourceUrl ?? word.audioAttribution?.sourceUrl} target="_blank" rel="noreferrer">{selectedVariant?.provenance.creator ?? word.audioAttribution?.creator}</a>
              {' · '}<a className="underline" href={selectedVariant?.provenance.licenseUrl ?? word.audioAttribution?.licenseUrl} target="_blank" rel="noreferrer">{selectedVariant?.provenance.license ?? word.audioAttribution?.license}</a>
            </p>
          )}
        </section>

        {!consent ? (
          <section className="rounded-3xl border border-violet-400/30 p-6 space-y-4">
            <h1 className="text-xl font-semibold">Cho phép xử lý giọng nói</h1>
            <p className="text-sm text-gray-300">WordSoul sẽ gửi bản ghi ngắn để chấm phát âm theo chính sách {policyVersion}. Bản ghi thô không được lưu. Bạn có thể rút lại đồng ý bất cứ lúc nào.</p>
            <button className="w-full rounded-xl py-3 text-black" style={{ background: ACCENT }} onClick={async () => { const result = await grantVoiceConsent(); setConsent(result.granted); }}>Đồng ý và tiếp tục</button>
          </section>
        ) : (
          <>
            <section className="rounded-3xl border border-violet-400/30 p-7 text-center">
              <h1 className="text-3xl font-bold">{word.word}</h1>
              {(selectedVariant?.ipaTranscript ?? word.ipaTranscription) && <p className="text-gray-400 mt-2">{selectedVariant?.ipaTranscript ?? word.ipaTranscription}</p>}
              <p className="text-gray-500 mt-1">{word.meaning}</p>
              {(selectedVariant?.provenance ?? word.audioAttribution) && (
                <p className="mt-3 text-[11px] text-gray-500">
                  Audio: <a className="underline" href={selectedVariant?.provenance.sourceUrl ?? word.audioAttribution?.sourceUrl} target="_blank" rel="noreferrer">{selectedVariant?.provenance.creator ?? word.audioAttribution?.creator}</a>
                  {' · '}<a className="underline" href={selectedVariant?.provenance.licenseUrl ?? word.audioAttribution?.licenseUrl} target="_blank" rel="noreferrer">{selectedVariant?.provenance.license ?? word.audioAttribution?.license}</a>
                </p>
              )}
            </section>

            {assessment?.status === 'Completed' && assessment.pronunciationScore !== null ? (
              <section className="rounded-3xl border border-emerald-400/30 p-6 text-center space-y-4">
                <p className="text-xs text-emerald-300">Đã chấm theo {assessment.targetAccent}</p>
                <div className="text-5xl font-bold" style={{ color: assessment.friendlyFeedback?.accentHighlightColor ?? '#10B981' }}>{Math.round(assessment.pronunciationScore)}</div>
                <div>
                  <h2 className="text-xl font-semibold">{assessment.friendlyFeedback?.headline ?? assessment.classification}</h2>
                  {assessment.friendlyFeedback && <p className="mt-1 text-sm text-gray-300">{assessment.friendlyFeedback.encouragementMessage}</p>}
                  {assessment.consecutiveMasteredCount !== null && assessment.consecutiveMasteredCount > 0 && (
                    <p className="mt-2 text-sm text-violet-200">Chuỗi MASTERED hiện tại: {assessment.consecutiveMasteredCount}</p>
                  )}
                </div>
                <div className="grid grid-cols-3 text-sm text-gray-300">
                  <span>Chính xác {Math.round(assessment.accuracyScore ?? 0)}</span>
                  <span>Lưu loát {Math.round(assessment.fluencyScore ?? 0)}</span>
                  <span>Đầy đủ {Math.round(assessment.completenessScore ?? 0)}</span>
                </div>
                {assessment.scoreCapReason && <p className="text-xs text-amber-300">Kết quả ưu tiên độ chính xác và độ đầy đủ thay vì chỉ dựa vào độ lưu loát.</p>}
                {!!assessment.priorityPhonemeFeedback?.priorityWeakPhonemes.length && (
                  <div className="space-y-2 text-left">
                    <h3 className="text-sm font-semibold">Hai âm nên luyện trước</h3>
                    {assessment.priorityPhonemeFeedback.priorityWeakPhonemes.map(phoneme => (
                      <div key={`${phoneme.phonemeIpa}-${phoneme.charStartIndex}`} className="rounded-xl bg-slate-900 p-3 text-sm">
                        <span className="font-semibold text-amber-300">/{phoneme.phonemeIpa}/ · {Math.round(phoneme.score)}</span>
                        <p className="mt-1 text-gray-300">{phoneme.articulationTipVi}</p>
                      </div>
                    ))}
                  </div>
                )}
                <div className="grid grid-cols-2 gap-3">
                  {(assessment.friendlyFeedback?.suggestedActions ?? []).map(action => (
                    <button key={action.actionType}
                      disabled={action.actionType === 'NEXT_WORD' && loadingMore ||
                        (action.actionType === 'LISTEN_MODEL' || action.actionType === 'SLOW_PLAYBACK') && !modelAudioUrl}
                      className={`${action.isPrimary ? 'text-black' : 'border'} rounded-xl py-2 disabled:opacity-40`}
                      style={action.isPrimary ? { background: ACCENT } : undefined}
                      onClick={() => runSuggestedAction(action)}>{action.actionType === 'NEXT_WORD' && loadingMore ? 'Đang tải…' : action.buttonLabel}</button>
                  ))}
                </div>
                {loadMoreError && <p className="text-sm text-amber-300">{loadMoreError}</p>}
              </section>
            ) : (
              <section className="text-center space-y-4">
                {quotaLocked && quotaRetryAt && (
                  <div className="rounded-xl bg-violet-950/40 border border-violet-400/30 p-3 text-violet-100 text-sm">
                    {quotaScope === 'VOCABULARY_DAILY' ? 'Đã hết lượt chấm điểm cho từ này.' : 'Đã hết lượt chấm điểm hôm nay.'}
                    {' '}Bạn vẫn có thể nghe và tự luyện; hạn mức mở lại lúc {new Date(quotaRetryAt).toLocaleString()}.
                  </div>
                )}
                {technicalError && <div className="rounded-xl bg-amber-950/40 border border-amber-400/30 p-3 text-amber-200 text-sm">{technicalError}</div>}
                {recorder.error && <p className="text-red-400 text-sm">{recorderErrors[recorder.error]}</p>}
                {!selectedVariant && <p className="text-amber-300 text-sm">Từ này chưa có biến thể phát âm đã được xác minh để chấm điểm.</p>}
                <button disabled={submitting || !selectedVariant} onClick={recorder.state === 'recording' ? recorder.stopRecording : recorder.startRecording}
                  className="w-20 h-20 rounded-full disabled:opacity-50" style={{ background: recorder.state === 'recording' ? '#ef4444' : ACCENT }}>
                  {submitting ? '…' : recorder.state === 'recording' ? '■' : '🎙️'}
                </button>
                <p className="text-xs text-gray-500">Tự dừng sau 6 giây · tối đa 2 MB</p>
                {recorder.state === 'done' && recorder.audioBlob && !technicalError && (
                  <div className="space-y-3">
                    {audioUrl && <audio controls src={audioUrl} className="mx-auto" />}
                    <div className="flex gap-3 justify-center">
                      <button className="border rounded-xl px-5 py-2" onClick={resetAttempt}>Ghi lại</button>
                      <button disabled={quotaLocked} className="rounded-xl px-5 py-2 text-black disabled:opacity-40" style={{ background: ACCENT }} onClick={() => void submit()}>
                        {quotaLocked ? 'Chưa thể chấm điểm' : 'Gửi chấm điểm'}
                      </button>
                    </div>
                  </div>
                )}
                {technicalError && recorder.audioBlob && (retryNetwork
                  ? <button className="border rounded-xl px-5 py-2" onClick={() => void submit()}>Thử gửi lại</button>
                  : <button className="border rounded-xl px-5 py-2" onClick={resetAttempt}>Ghi lại</button>)}
                {quotaLocked && quotaScope === 'VOCABULARY_DAILY' && words.length > 1 && (
                  <button className="border rounded-xl px-5 py-2" onClick={() => void next()}>Chuyển sang từ tiếp theo</button>
                )}
              </section>
            )}
            <button className="w-full text-xs text-gray-500 underline" onClick={() => void withdraw()}>Rút lại đồng ý xử lý giọng nói</button>
          </>
        )}
      </div>
    </main>
  );
}

import { authApi, endpoints } from './api';

export interface PhonemeTimingDto { phonemeSymbol: string; startTimeMs: number; endTimeMs: number; }
export interface AudioModelSampleDto {
  vocabularyId: number; headword: string; meaning: string; accentCode: 'en-US' | 'en-GB';
  ipaTranscript: string; primaryStressIndex: number; durationMs: number; audioUrl: string;
  mimeType: string; waveformPeaks: number[]; phonemes: PhonemeTimingDto[];
  provenance: { dataVersion: string; sourceUrl: string; sourceSha1: string; accentEvidenceUrl: string; derivedDataAlgorithmVersion: string; creator: string; license: string; licenseUrl: string; };
}
export interface PronunciationWordDto { vocabularyId: number; word: string; meaning: string; ipaTranscription?: string; pronunciationUrl?: string; exampleSentence?: string; memoryState: string; pronunciationWrongCount: number; lastPronunciationAt?: string; eligibilityStatus: string; eligibilityPolicyVersion: string; practicePriorityScore: number; practiceQueueMode: 'STARTER' | 'ADAPTIVE_STARTER' | 'ADAPTIVE'; starterCatalogVersion?: string; starterPosition?: number; audioModelSample?: AudioModelSampleDto; defaultAccentCode?: 'en-US' | 'en-GB'; accentVariants?: AudioModelSampleDto[]; audioAttribution?: { creator: string; sourceUrl: string; license: string; licenseUrl: string; }; priorityExplanation: { policyVersion: string; errorScore: number; srsRecencyScore: number; hardPhonemeScore: number; cefrScore: number; cooldownApplied: boolean; }; }
export type PracticeWordsEmptyState = 'NO_ELIGIBLE_WORDS' | 'ALL_PRACTICE_COMPLETED_TODAY' | 'NO_MORE_WORDS_AVAILABLE';
export interface PracticeWordsPagedResponseDto {
  contractVersion: string; pageSize: number; items: PronunciationWordDto[];
  nextCursor: string | null; hasMore: boolean;
  emptyState: PracticeWordsEmptyState | null; emptyMessage: string | null;
}
export interface PhonemeResultDto { phoneme: string; accuracyScore: number; resultLabel: string; highlightColor: string; charStartIndex: number | null; charLength: number | null; }
export interface ActionPromptDto { actionType: 'LISTEN_MODEL' | 'RETRY' | 'NEXT_WORD' | 'SLOW_PLAYBACK'; buttonLabel: string; isPrimary: boolean; }
export interface FriendlyFeedbackDto { headline: string; encouragementMessage: string; accentHighlightColor: string; suggestedActions: ActionPromptDto[]; }
export interface TargetPhonemeTipDto { phonemeIpa: string; score: number; charStartIndex: number; charLength: number; articulationTipVi: string; }
export interface PriorityPhonemeFeedbackDto { canonicalWord: string; priorityWeakPhonemes: TargetPhonemeTipDto[]; }
export interface PronunciationAssessResponse {
  audioAttemptId: string; status: 'Processing' | 'Completed' | 'TechnicalFailure';
  accuracyScore: number | null; fluencyScore: number | null; completenessScore: number | null;
  pronunciationScore: number | null; result: 'Perfect' | 'NearMiss' | 'Wrong' | null;
  classification: string | null; targetAccent: 'en-US' | 'en-GB'; policyVersion: string; provider: string; providerVersion: string;
  failureCode: string | null; scoreCapReason: string | null; canRetry: boolean; qualityFlags: string[];
  consecutiveMasteredCount: number | null; streakDisposition: string | null; streakPolicyVersion: string | null;
  phonemes: PhonemeResultDto[]; friendlyFeedback: FriendlyFeedbackDto | null;
  priorityPhonemeFeedback: PriorityPhonemeFeedbackDto | null;
}
export interface VoiceConsentStatus { granted: boolean; policyVersion: string; decidedAt?: string; }
export interface PronunciationModelPlaybackDto {
  playbackEventId: string; vocabularyId: number; playbackRate: 1 | 0.75;
  cacheHit: boolean; startLatencyMs: number;
}
export type PronunciationHistoryKind = 'All' | 'Scored' | 'TechnicalFailure';
export interface PronunciationHistoryDto {
  audioAttemptId: string; attemptTime: string; completedAt: string | null;
  entryType: 'SCORED_RESULT' | 'TECHNICAL_FAILURE'; status: 'Completed' | 'TechnicalFailure';
  accuracyScore: number | null; fluencyScore: number | null; completenessScore: number | null;
  pronunciationScore: number | null; result: 'Perfect' | 'NearMiss' | 'Wrong' | null;
  classification: string | null; targetAccent: string; policyVersion: string; providerVersion: string;
  failureCode: string | null; consecutiveMasteredCount: number | null; streakDisposition: string | null;
}
export interface PronunciationHistoryPageDto {
  vocabularyId: number; kind: PronunciationHistoryKind; pageNumber: number; pageSize: number;
  totalCount: number; totalPages: number; totalScoredCount: number; totalTechnicalFailureCount: number;
  items: PronunciationHistoryDto[];
}
export type PronunciationStatsSampleState = 'NoData' | 'Limited' | 'Sufficient';
export interface PronunciationWeakWordDto {
  vocabularyId: number; referenceText: string; attemptCount: number; nonPerfectCount: number;
  nonPerfectRate: number; averagePronunciationScore: number;
}
export interface PronunciationStatsCohortDto {
  targetAccent: string; policyVersion: string; provider: string; providerVersion: string;
  lastAttemptAt: string; totalAttempts: number; perfectCount: number; nearMissCount: number;
  wrongCount: number; distinctWordsPracticed: number; averagePronunciationScore: number;
  perfectRate: number; sampleState: PronunciationStatsSampleState; minimumReliableSampleSize: number;
  warningCode: string | null; wordsNeedingImprovement: PronunciationWeakWordDto[];
}
export interface PronunciationStatsDto {
  totalScoredAttemptsAcrossCohorts: number; totalTechnicalFailures: number;
  excludedIncompleteResults: number; compatibleCohortCount: number;
  sampleState: PronunciationStatsSampleState; warningCode: string | null;
  selectedCohort: PronunciationStatsCohortDto | null; cohorts: PronunciationStatsCohortDto[];
}
export interface PronunciationTrendPointDto {
  dateUtc: string; attemptCount: number; averagePronunciationScore: number; perfectRate: number;
}
export interface PronunciationTrendSegmentDto {
  sequence: number; targetAccent: string; policyVersion: string; provider: string; providerVersion: string;
  startedAtUtc: string; endedAtUtc: string; attemptCount: number;
  sampleState: PronunciationStatsSampleState; warningCode: string | null;
  comparisonMode: 'WITHIN_SEGMENT_ONLY'; points: PronunciationTrendPointDto[];
}
export interface PronunciationTrendBoundaryDto {
  occurredAtUtc: string; fromSegmentSequence: number; toSegmentSequence: number;
  changeReasons: Array<'ACCENT_CHANGED' | 'POLICY_CHANGED' | 'PROVIDER_CHANGED' | 'PROVIDER_VERSION_CHANGED'>;
  comparisonAllowed: false; comparisonStatus: 'UNVERIFIED_EQUIVALENCE';
}
export interface PronunciationTrendDto {
  windowDays: number; fromUtc: string; toExclusiveUtc: string; bucketTimeZone: 'UTC';
  sampleState: PronunciationStatsSampleState; warningCode: string | null;
  segments: PronunciationTrendSegmentDto[]; boundaries: PronunciationTrendBoundaryDto[];
}

export const fetchPronunciationWords = async (pageSize = 10, cursor?: string): Promise<PracticeWordsPagedResponseDto> =>
  (await authApi.get<PracticeWordsPagedResponseDto>(endpoints.pronunciationWords, {
    params: cursor ? { pageSize, cursor } : { pageSize },
  })).data;

const extensionFor = (mime: string) => mime.includes('ogg') ? 'ogg' : mime.includes('wav') ? 'wav' : 'webm';

export const analyzeAudioSamples = (samples: Float32Array) => {
  if (!samples.length) throw new Error('AUDIO_SILENT');
  let energy = 0; let clipped = 0;
  const magnitudes = Array.from(samples, sample => { const value = Math.abs(sample); energy += value * value; if (value >= 0.99) clipped++; return value; });
  const rms = Math.sqrt(energy / samples.length);
  const dbfs = 20 * Math.log10(Math.max(rms, Number.EPSILON));
  if (dbfs < -45) throw new Error('AUDIO_SILENT');
  const clippingRatio = clipped / samples.length;
  if (clippingRatio > 0.015) throw new Error('AUDIO_CLIPPED');
  magnitudes.sort((a, b) => a - b);
  const floor = magnitudes.slice(0, Math.max(1, Math.floor(magnitudes.length * .2)));
  const noiseRms = Math.sqrt(floor.reduce((sum, value) => sum + value * value, 0) / floor.length);
  const snrDb = 20 * Math.log10(rms / Math.max(noiseRms, Number.EPSILON));
  if (snrDb < 10) throw new Error('AUDIO_NOISY');
  return { dbfs, clippingRatio, snrDb };
};

export const validateAudioQuality = async (blob: Blob) => {
  const AudioContextClass = window.AudioContext;
  const context = new AudioContextClass();
  try {
    const buffer = await context.decodeAudioData(await blob.arrayBuffer());
    const merged = new Float32Array(buffer.length * buffer.numberOfChannels);
    for (let channel = 0; channel < buffer.numberOfChannels; channel++)
      merged.set(buffer.getChannelData(channel), channel * buffer.length);
    return analyzeAudioSamples(merged);
  } catch (error) {
    if (error instanceof Error && error.message.startsWith('AUDIO_')) throw error;
    throw new Error('AUDIO_DECODE_FAILED');
  } finally { await context.close(); }
};

export const assessPronunciation = async (audio: Blob, vocabularyId: number, audioAttemptId: string,
  durationMs: number, targetAccent = 'en-US', petId?: number): Promise<PronunciationAssessResponse> => {
  if (audio.size > 2 * 1024 * 1024) throw new Error('AUDIO_TOO_LARGE');
  const formData = new FormData();
  formData.append('audio', audio, `recording.${extensionFor(audio.type)}`);
  formData.append('vocabularyId', vocabularyId.toString());
  formData.append('audioAttemptId', audioAttemptId);
  formData.append('durationMs', durationMs.toString());
  formData.append('targetAccent', targetAccent);
  if (petId) formData.append('petId', petId.toString());
  return (await authApi.post<PronunciationAssessResponse>(endpoints.pronunciationAssess, formData)).data;
};

const consentUrl = '/pronunciation-attempts/consent';
export const fetchVoiceConsent = async (): Promise<VoiceConsentStatus> => (await authApi.get(consentUrl)).data;
export const grantVoiceConsent = async (): Promise<VoiceConsentStatus> => (await authApi.post(consentUrl)).data;
export const withdrawVoiceConsent = async (): Promise<VoiceConsentStatus> => (await authApi.delete(consentUrl)).data;
export const recordPronunciationModelPlayback = async (event: PronunciationModelPlaybackDto): Promise<void> => {
  await authApi.post(endpoints.pronunciationModelPlayback, event);
};
export const fetchPronunciationHistory = async (id: number, page = 1, pageSize = 20,
  kind: PronunciationHistoryKind = 'All'): Promise<PronunciationHistoryPageDto> =>
  (await authApi.get(endpoints.pronunciationHistory(id), { params: { page, pageSize, kind } })).data;
export const fetchPronunciationStats = async (): Promise<PronunciationStatsDto> => (await authApi.get(endpoints.pronunciationStats)).data;
export const fetchPronunciationTrend = async (windowDays = 30): Promise<PronunciationTrendDto> =>
  (await authApi.get(endpoints.pronunciationTrend, { params: { windowDays } })).data;

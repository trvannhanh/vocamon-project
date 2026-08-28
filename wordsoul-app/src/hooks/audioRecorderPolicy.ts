import type { RecorderError } from './useAudioRecorder';

export const supportedRecordingMimeTypes = [
  'audio/webm;codecs=opus',
  'audio/webm',
  'audio/ogg;codecs=opus',
  'audio/wav',
] as const;

export const selectRecordingMimeType = (isSupported: (mimeType: string) => boolean): string =>
  supportedRecordingMimeTypes.find(isSupported) ?? '';

export const classifyRecorderFailure = (cause: unknown): Exclude<RecorderError, null> => {
  const name = typeof cause === 'object' && cause !== null && 'name' in cause
    ? String(cause.name)
    : '';
  return name === 'NotFoundError' ? 'missing-device'
    : name === 'NotReadableError' ? 'permission-blocked'
      : name === 'NotAllowedError' ? 'permission-denied'
        : 'recording-failed';
};

export const scheduleRecordingAutoStop = (
  stopRecording: () => void,
  maxDurationMs: number,
  schedule: (callback: () => void, delayMs: number) => ReturnType<typeof setTimeout> = setTimeout,
): ReturnType<typeof setTimeout> => schedule(stopRecording, maxDurationMs);

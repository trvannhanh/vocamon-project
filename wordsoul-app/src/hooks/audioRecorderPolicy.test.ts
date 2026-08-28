import { describe, expect, it, vi } from 'vitest';
import {
  classifyRecorderFailure,
  scheduleRecordingAutoStop,
  selectRecordingMimeType,
} from './audioRecorderPolicy';

describe('audio recorder acceptance policy', () => {
  it.each([
    ['NotAllowedError', 'permission-denied'],
    ['NotReadableError', 'permission-blocked'],
    ['NotFoundError', 'missing-device'],
    ['AbortError', 'recording-failed'],
  ])('maps %s to a distinct learner-safe state', (name, expected) => {
    expect(classifyRecorderFailure({ name })).toBe(expected);
  });

  it('prefers Opus while preserving the actual supported container', () => {
    expect(selectRecordingMimeType(type => type === 'audio/ogg;codecs=opus')).toBe('audio/ogg;codecs=opus');
    expect(selectRecordingMimeType(() => false)).toBe('');
  });

  it('arms auto-stop at the exact recording duration boundary', () => {
    const stop = vi.fn();
    const schedule = vi.fn((callback: () => void, delayMs: number) => {
      expect(delayMs).toBe(6000);
      callback();
      return 17 as unknown as ReturnType<typeof setTimeout>;
    });

    scheduleRecordingAutoStop(stop, 6000, schedule);

    expect(schedule).toHaveBeenCalledOnce();
    expect(stop).toHaveBeenCalledOnce();
  });
});

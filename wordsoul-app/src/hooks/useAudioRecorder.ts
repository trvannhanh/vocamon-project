import { useCallback, useEffect, useRef, useState } from 'react';

export type RecorderState = 'idle' | 'requesting' | 'recording' | 'processing' | 'done' | 'error';
export type RecorderError = 'permission-denied' | 'permission-blocked' | 'missing-device' | 'recording-failed' | null;

export function useAudioRecorder(maxDurationMs = 6000) {
  const [state, setState] = useState<RecorderState>('idle');
  const [audioBlob, setAudioBlob] = useState<Blob | null>(null);
  const [durationMs, setDurationMs] = useState(0);
  const [error, setError] = useState<RecorderError>(null);
  const recorderRef = useRef<MediaRecorder | null>(null);
  const streamRef = useRef<MediaStream | null>(null);
  const chunksRef = useRef<Blob[]>([]);
  const startedRef = useRef(0);
  const timerRef = useRef<ReturnType<typeof setTimeout> | null>(null);

  const stopRecording = useCallback(() => {
    if (timerRef.current) clearTimeout(timerRef.current);
    timerRef.current = null;
    if (recorderRef.current?.state !== 'inactive') recorderRef.current?.stop();
  }, []);

  const stopAll = useCallback(() => {
    stopRecording();
    streamRef.current?.getTracks().forEach(track => track.stop());
    streamRef.current = null;
  }, [stopRecording]);

  const startRecording = useCallback(async () => {
    setError(null); setAudioBlob(null); setDurationMs(0); chunksRef.current = []; setState('requesting');
    try {
      const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
      streamRef.current = stream;
      const mimeType = ['audio/webm;codecs=opus', 'audio/webm', 'audio/ogg;codecs=opus', 'audio/wav']
        .find(type => MediaRecorder.isTypeSupported(type)) ?? '';
      const recorder = new MediaRecorder(stream, mimeType ? { mimeType } : {});
      recorderRef.current = recorder;
      recorder.ondataavailable = event => { if (event.data.size) chunksRef.current.push(event.data); };
      recorder.onerror = () => { setError('recording-failed'); setState('error'); stopAll(); };
      recorder.onstop = () => {
        setDurationMs(Date.now() - startedRef.current);
        setAudioBlob(new Blob(chunksRef.current, { type: mimeType || 'audio/webm' }));
        stream.getTracks().forEach(track => track.stop()); streamRef.current = null; setState('done');
      };
      recorder.start(100); startedRef.current = Date.now(); setState('recording');
      timerRef.current = setTimeout(stopRecording, maxDurationMs);
    } catch (cause) {
      const name = cause instanceof DOMException ? cause.name : '';
      setError(name === 'NotFoundError' ? 'missing-device' : name === 'NotReadableError' ? 'permission-blocked'
        : name === 'NotAllowedError' ? 'permission-denied' : 'recording-failed');
      setState('error'); stopAll();
    }
  }, [maxDurationMs, stopAll, stopRecording]);

  const reset = useCallback(() => { stopAll(); setAudioBlob(null); setDurationMs(0); setError(null); setState('idle'); chunksRef.current = []; }, [stopAll]);
  useEffect(() => stopAll, [stopAll]);
  return { state, audioBlob, durationMs, error, startRecording, stopRecording, stopAll, reset };
}

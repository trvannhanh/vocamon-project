const sampleRate = 16000;
const maxBytes = 2 * 1024 * 1024;
const normalized = new WeakMap<Blob, Promise<{ audio: Blob; durationMs: number }>>();

export function encodePronunciationWav(samples: Float32Array): ArrayBuffer {
  if (!samples.length || samples.length > 15 * sampleRate || samples.some(value => !Number.isFinite(value)))
    throw new Error('AUDIO_DURATION_INVALID');
  const buffer = new ArrayBuffer(44 + samples.length * 2);
  const view = new DataView(buffer);
  const writeText = (offset: number, text: string) => {
    for (let i = 0; i < text.length; i++) view.setUint8(offset + i, text.charCodeAt(i));
  };
  writeText(0, 'RIFF'); view.setUint32(4, buffer.byteLength - 8, true);
  writeText(8, 'WAVE'); writeText(12, 'fmt '); view.setUint32(16, 16, true);
  view.setUint16(20, 1, true); view.setUint16(22, 1, true);
  view.setUint32(24, sampleRate, true); view.setUint32(28, sampleRate * 2, true);
  view.setUint16(32, 2, true); view.setUint16(34, 16, true);
  writeText(36, 'data'); view.setUint32(40, samples.length * 2, true);
  samples.forEach((value, index) => {
    const clipped = Math.max(-1, Math.min(1, value));
    view.setInt16(44 + index * 2, Math.round(clipped * (clipped < 0 ? 32768 : 32767)), true);
  });
  return buffer;
}

async function normalize(blob: Blob) {
  if (!blob.size || blob.size > maxBytes) throw new Error('AUDIO_TOO_LARGE');
  const decoder = new AudioContext();
  try {
    const decoded = await decoder.decodeAudioData(await blob.arrayBuffer());
    if (!decoded.length || decoded.duration > 15 || decoded.numberOfChannels < 1)
      throw new Error('AUDIO_DURATION_INVALID');
    const length = Math.round(decoded.duration * sampleRate);
    const renderer = new OfflineAudioContext(1, length, sampleRate);
    const source = renderer.createBufferSource();
    source.buffer = decoded;
    source.connect(renderer.destination); source.start();
    const rendered = await renderer.startRendering();
    return {
      audio: new Blob([encodePronunciationWav(rendered.getChannelData(0))], { type: 'audio/wav' }),
      durationMs: Math.ceil(length * 1000 / sampleRate),
    };
  } finally { await decoder.close(); }
}

// Reuse identical PCM bytes across network retries; the cache dies with the recording Blob.
export function normalizePronunciationAudio(blob: Blob) {
  let result = normalized.get(blob);
  if (!result) {
    result = normalize(blob).catch(error => { normalized.delete(blob); throw error; });
    normalized.set(blob, result);
  }
  return result;
}

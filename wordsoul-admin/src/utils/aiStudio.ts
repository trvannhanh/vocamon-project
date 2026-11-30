import axios from 'axios';

export interface AiImageReferenceInput {
  base64Data: string;
  mimeType: string;
}

export function formatMicroUsd(microUsd: number): string {
  const usd = microUsd / 1_000_000;
  return usd < 0.1 ? `$${usd.toFixed(4)}` : `$${usd.toFixed(2)}`;
}

export function base64ToUint8Array(base64: string): Uint8Array<ArrayBuffer> {
  const binary = atob(base64);
  const buffer = new ArrayBuffer(binary.length);
  const bytes = new Uint8Array(buffer);
  for (let i = 0; i < binary.length; i++) {
    bytes[i] = binary.charCodeAt(i);
  }
  return bytes;
}

export function base64ToFile(base64: string, fileName: string, mimeType: string): File {
  const bytes = base64ToUint8Array(base64);
  return new File([bytes], fileName, { type: mimeType });
}

export function fileToBase64Reference(file: File): Promise<AiImageReferenceInput> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => {
      const result = String(reader.result ?? '');
      const commaIdx = result.indexOf(',');
      const base64Data = commaIdx >= 0 ? result.slice(commaIdx + 1) : result;
      resolve({
        base64Data,
        mimeType: file.type || 'image/png',
      });
    };
    reader.onerror = () => reject(new Error(`Failed to read ${file.name}`));
    reader.readAsDataURL(file);
  });
}

export function extractAiStudioError(err: unknown, fallback: string): string {
  if (!axios.isAxiosError(err)) return fallback;
  const status = err.response?.status;
  const data = err.response?.data as {
    code?: string;
    Code?: string;
    detail?: string;
    Detail?: string;
    title?: string;
    reasonCode?: string;
    status?: string;
  } | undefined;

  if (status === 429 || data?.code === 'AI_MONTHLY_BUDGET_EXCEEDED') {
    return data?.detail || 'Monthly AI budget limit ($9.00 cap) reached. Generation is paused until next month.';
  }
  if (status === 503 || data?.status === 'DISABLED') {
    return 'AI Studio live provider is currently disabled on the API server. Enable Features:ExternalProviders:AiMediaLiveEnabled / AiLanguageCoachLiveEnabled and Features:ReleaseGates:C0T002Satisfied.';
  }
  return data?.detail ?? data?.Detail ?? data?.reasonCode ?? data?.title ?? fallback;
}

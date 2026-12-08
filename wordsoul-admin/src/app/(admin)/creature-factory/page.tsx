'use client';

import React, { useCallback, useEffect, useRef, useState } from 'react';
import { useRouter } from 'next/navigation';
import {
  Alert,
  App,
  Badge,
  Button,
  Card,
  Col,
  Collapse,
  Divider,
  Drawer,
  Empty,
  Input,
  InputNumber,
  Popconfirm,
  Progress,
  Row,
  Segmented,
  Select,
  Slider,
  Space,
  Steps,
  Switch,
  Tag,
  Tooltip,
  Typography,
} from 'antd';
import {
  CheckCircleOutlined,
  CloudUploadOutlined,
  CodeOutlined,
  CopyOutlined,
  DeleteOutlined,
  DownloadOutlined,
  ExperimentOutlined,
  FolderOpenOutlined,
  KeyOutlined,
  PlayCircleOutlined,
  ReloadOutlined,
  RocketOutlined,
  SaveOutlined,
  SettingOutlined,
  ThunderboltOutlined,
  WarningOutlined,
} from '@ant-design/icons';
import axios from 'axios';
import { authApi, endpoints } from '@/services/api';

const { Text, Paragraph } = Typography;

// ── Types ────────────────────────────────────────────────────────────────────
interface EnvStatus {
  pythonVersion: string;
  pythonExecutable: string;
  packages: Record<string, boolean>;
  allPackagesReady: boolean;
  env: Record<string, boolean>;
  geminiReady: boolean;
  cloudinaryReady: boolean;
  rembgReady: boolean;
  styleRefsReady?: boolean;
  defaults: {
    textModel: string;
    imageModel: string;
    cloudinaryFolder: string;
    useStyleRefs?: boolean;
    useEvolutionChainRef?: boolean;
    spriteMode?: 'pingpong_2x2' | 'horizontal_6';
    spriteAspectRatio: string;
    spriteFrameSize: number;
    spriteFrameCount: number;
    spriteFps: number;
    fullImageSize: number;
    portraitImageSize: number;
  };
  defaultTemplates: PromptTemplates;
}

interface PromptTemplates {
  dataPrompt: string;
  fullPrompt: string;
  portraitPrompt: string;
  spritePrompt: string;
}

interface VisualInputs {
  CONCEPT: string;
  STAGE_SCALE: string;
  BODY_SHAPE: string;
  KEY_FEATURES: string;
  COLOR_PALETTE: string;
  ELEMENT_VFX: string | null;
  PERSONALITY: string;
  IDLE_ACTION: string;
}

interface CreatureSpec {
  Name: string;
  Description: string;
  Rarity: string;
  PetType: string;
  SecondaryType: string | null;
  BaseForm: string | null;
  NextEvolution: string | null;
  RequiredLevel?: number;
  VisualInputs: VisualInputs;
}

interface StageAssetEntry {
  prompt?: string;
  aspectRatio?: string;
  rawFile?: string;
  transparentFile?: string;
  width?: number;
  height?: number;
  frameCount?: number;
  frameWidth?: number;
  frameHeight?: number;
  fps?: number;
  cloudinaryUrl?: string | null;
  updatedAtUtc?: string;
}

interface RunManifest {
  runId: string;
  status: string;
  requestText: string;
  createdAtUtc?: string;
  updatedAtUtc?: string;
  settings?: Record<string, unknown>;
  templates?: Partial<PromptTemplates>;
  creatures: CreatureSpec[];
  assets: Record<
    string,
    {
      full?: StageAssetEntry;
      portrait?: StageAssetEntry;
      sprite?: StageAssetEntry;
    }
  >;
  bulkImportFile?: string | null;
  error?: string | null;
}

interface JobState {
  runId: string;
  command: string;
  running: boolean;
  stage: string;
  percent: number;
  message: string;
  logs: string[];
  error: string | null;
  exitCode: number | null;
}

interface RunSummary {
  runId: string;
  status: string;
  requestText: string;
  updatedAtUtc?: string;
  creatureCount: number;
  creatureNames: string[];
  hasBulkImportJson: boolean;
  isJobRunning: boolean;
}

interface BulkImportResponse {
  dryRun: boolean;
  totalSubmitted: number;
  succeededCount: number;
  skippedCount: number;
  failedCount: number;
  errors: Array<{ rowIndex: number; key?: string | null; errorCode: string; message: string }>;
}

// ── Constants ────────────────────────────────────────────────────────────────
const RARITIES = ['Common', 'Uncommon', 'Rare', 'Epic', 'Legendary'];
const PET_TYPES = [
  'Hearth', 'Flora', 'Tide', 'Ember', 'Gale',
  'Aether', 'Forge', 'Pulse', 'Umbra', 'Chrono',
];

const QUICK_PRESETS = [
  {
    label: 'Tide — Rái cá suối (3 cấp)',
    prompt: 'Thiết kế dòng tiến hóa 3 cấp hệ Tide (cấp 3 thêm phụ hệ Pulse) lấy cảm hứng từ rái cá suối núi trong vắt mang theo những giọt nước phát âm thanh cộng hưởng.',
  },
  {
    label: 'Aether — Cú mực thư viện (3 cấp)',
    prompt: 'Thiết kế dòng tiến hóa 3 cấp hệ Aether (phụ hệ Hearth ở cấp 2-3) lấy cảm hứng từ cú nhỏ giữ đèn sách và bút lông mực vàng trong thư viện cổ.',
  },
  {
    label: 'Flora — Cáo lá trà thảo mộc (3 cấp)',
    prompt: 'Thiết kế dòng tiến hóa 3 cấp hệ Flora lấy cảm hứng từ chú cáo rừng mang mầm lá trà xanh và hương thảo mộc dịu mát.',
  },
];

const CHECKERBOARD_STYLE: React.CSSProperties = {
  backgroundImage:
    'linear-gradient(45deg, rgba(128,128,128,0.16) 25%, transparent 25%), linear-gradient(-45deg, rgba(128,128,128,0.16) 25%, transparent 25%), linear-gradient(45deg, transparent 75%, rgba(128,128,128,0.16) 75%), linear-gradient(-45deg, transparent 75%, rgba(128,128,128,0.16) 75%)',
  backgroundSize: '16px 16px',
  backgroundPosition: '0 0, 0 8px, 8px -8px, -8px 0px',
};

function AnimatedSpriteBox({
  url,
  frameCount,
  fps,
  size = 116,
}: {
  url: string;
  frameCount: number;
  fps: number;
  size?: number;
}) {
  const frames = Math.min(32, Math.max(2, Math.floor(frameCount || 6)));
  const effectiveFps = fps > 0 ? fps : 6;
  const durationSec = frames / effectiveFps;

  return (
    <div style={{ display: 'inline-flex', flexDirection: 'column', alignItems: 'center', gap: 4 }}>
      <style>{`
        @keyframes ws-cf-sprite-loop {
          from { background-position-x: 0%; }
          to { background-position-x: 100%; }
        }
      `}</style>
      <div
        style={{
          width: size,
          height: size,
          backgroundImage: `url("${url}")`,
          backgroundRepeat: 'no-repeat',
          backgroundSize: `${frames * 100}% 100%`,
          backgroundPositionY: '50%',
          animation: `ws-cf-sprite-loop ${durationSec.toFixed(2)}s steps(${frames}, jump-none) infinite`,
        }}
      />
    </div>
  );
}

// ── Main Studio Page ─────────────────────────────────────────────────────────
export default function CreatureFactoryPage() {
  const { message } = App.useApp();
  const router = useRouter();

  // Environment & saved runs
  const [envStatus, setEnvStatus] = useState<EnvStatus | null>(null);
  const [envError, setEnvError] = useState<string | null>(null);
  const [checkingEnv, setCheckingEnv] = useState(false);
  const [runs, setRuns] = useState<RunSummary[]>([]);
  const [runsDrawerOpen, setRunsDrawerOpen] = useState(false);
  const [promptsDrawerOpen, setPromptsDrawerOpen] = useState(false);
  const [secretsDrawerOpen, setSecretsDrawerOpen] = useState(false);

  // Active workflow state
  const [activeStep, setActiveStep] = useState(0);
  const [requestText, setRequestText] = useState('');
  const [preferredType, setPreferredType] = useState<string | undefined>();
  const [evolutionArc, setEvolutionArc] = useState<string | undefined>();
  const [stageCount, setStageCount] = useState<number>(3);
  const [existingPetNames, setExistingPetNames] = useState<string[]>([]);
  const [textModel, setTextModel] = useState('gemini-4-hydrogen');
  const [imageModel, setImageModel] = useState('gemini-nano-banana-2.1');
  const [useStyleRefs, setUseStyleRefs] = useState(true);
  const [useEvolutionChainRef, setUseEvolutionChainRef] = useState(true);
  const [spriteMode, setSpriteMode] = useState<'pingpong_2x2' | 'horizontal_6'>('pingpong_2x2');
  const [spriteAspectRatio, setSpriteAspectRatio] = useState('21:9');
  const [spriteFrameSize, setSpriteFrameSize] = useState(128);
  const [spriteFps, setSpriteFps] = useState(6);
  const [useRembg, setUseRembg] = useState(true);
  const [uploadToCloudinary, setUploadToCloudinary] = useState(true);
  const [templates, setTemplates] = useState<PromptTemplates>({
    dataPrompt: '',
    fullPrompt: '',
    portraitPrompt: '',
    spritePrompt: '',
  });
  const [secretOverrides, setSecretOverrides] = useState({
    geminiApiKey: '',
    cloudinaryCloudName: '',
    cloudinaryApiKey: '',
    cloudinaryApiSecret: '',
  });

  // Active Run & Job
  const [activeRunId, setActiveRunId] = useState<string | null>(null);
  const [manifest, setManifest] = useState<RunManifest | null>(null);
  const [bulkImport, setBulkImport] = useState<Record<string, unknown>[] | null>(null);
  const [job, setJob] = useState<JobState | null>(null);

  // Step 2 editor state
  const [editableCreatures, setEditableCreatures] = useState<CreatureSpec[]>([]);
  const [editorMode, setEditorMode] = useState<'cards' | 'json'>('cards');
  const [rawJsonText, setRawJsonText] = useState('[]');
  const [savingCreatures, setSavingCreatures] = useState(false);

  // Step 3 visual preview controls
  const [previewLayer, setPreviewLayer] = useState<'transparent' | 'raw'>('transparent');
  const [previewFps, setPreviewFps] = useState(6);

  // Step 4 WordSoul API bulk import state
  const [importingToDb, setImportingToDb] = useState(false);
  const [bulkResult, setBulkResult] = useState<BulkImportResponse | null>(null);

  const pollTimerRef = useRef<ReturnType<typeof setInterval> | null>(null);

  const fetchEnvAndRuns = useCallback(async () => {
    setCheckingEnv(true);
    try {
      const [envRes, runsRes] = await Promise.all([
        fetch('/api/creature-factory/env', { cache: 'no-store' }),
        fetch('/api/creature-factory/runs', { cache: 'no-store' }),
      ]);
      const envData = (await envRes.json()) as EnvStatus & { error?: string };
      if (!envRes.ok) {
        setEnvError(envData.error ?? 'Failed to inspect Python environment.');
      } else {
        setEnvError(null);
        setEnvStatus(envData);
        if (envData.defaults) {
          setTextModel(prev => prev || envData.defaults.textModel);
          setImageModel(prev => prev || envData.defaults.imageModel);
        }
        if (envData.defaultTemplates) {
          setTemplates(prev => (prev.dataPrompt ? prev : envData.defaultTemplates));
        }
      }

      if (runsRes.ok) {
        const runsJson = (await runsRes.json()) as { runs: RunSummary[] };
        setRuns(runsJson.runs ?? []);
      }
    } catch (err) {
      setEnvError(err instanceof Error ? err.message : 'Unable to reach Creature Factory API.');
    } finally {
      setCheckingEnv(false);
    }
  }, []);

  useEffect(() => {
    let cancelled = false;
    const loadInitial = async () => {
      try {
        const [envRes, runsRes] = await Promise.all([
          fetch('/api/creature-factory/env', { cache: 'no-store' }),
          fetch('/api/creature-factory/runs', { cache: 'no-store' }),
        ]);
        const envData = (await envRes.json()) as EnvStatus & { error?: string };
        if (cancelled) return;
        if (!envRes.ok) {
          setEnvError(envData.error ?? 'Failed to inspect Python environment.');
        } else {
          setEnvError(null);
          setEnvStatus(envData);
          if (envData.defaults) {
            setTextModel(prev => prev || envData.defaults.textModel);
            setImageModel(prev => prev || envData.defaults.imageModel);
          }
          if (envData.defaultTemplates) {
            setTemplates(prev => (prev.dataPrompt ? prev : envData.defaultTemplates));
          }
        }
        if (runsRes.ok) {
          const runsJson = (await runsRes.json()) as { runs: RunSummary[] };
          if (!cancelled) setRuns(runsJson.runs ?? []);
        }
        try {
          const petsRes = await authApi.get<Array<{ name?: string }>>(endpoints.adminPets, {
            params: { pageSize: 500 },
          });
          if (!cancelled && Array.isArray(petsRes.data)) {
            setExistingPetNames(
              petsRes.data
                .map(p => (typeof p.name === 'string' ? p.name.trim() : ''))
                .filter(Boolean)
            );
          }
        } catch {
          // Optional: API may be offline while browsing local runs
        }
      } catch (err) {
        if (!cancelled) {
          setEnvError(err instanceof Error ? err.message : 'Unable to reach Creature Factory API.');
        }
      } finally {
        if (!cancelled) setCheckingEnv(false);
      }
    };
    void loadInitial();
    return () => {
      cancelled = true;
    };
  }, []);

  const loadRunDetail = useCallback(
    async (runId: string, syncEditor = false) => {
      const res = await fetch(`/api/creature-factory/runs/${encodeURIComponent(runId)}`, { cache: 'no-store' });
      if (!res.ok) return null;
      const data = (await res.json()) as {
        manifest: RunManifest | null;
        bulkImport: Record<string, unknown>[] | null;
        job: JobState | null;
      };
      setManifest(data.manifest);
      setBulkImport(data.bulkImport);
      setJob(data.job);
      if (data.manifest && syncEditor) {
        setRequestText(data.manifest.requestText || '');
        setEditableCreatures(data.manifest.creatures ?? []);
        setRawJsonText(JSON.stringify(data.manifest.creatures ?? [], null, 2));
      }
      return data;
    },
    []
  );

  // Poll active running job
  useEffect(() => {
    if (!activeRunId || !job?.running) {
      if (pollTimerRef.current) {
        clearInterval(pollTimerRef.current);
        pollTimerRef.current = null;
      }
      return;
    }

    pollTimerRef.current = setInterval(async () => {
      const data = await loadRunDetail(activeRunId, false);
      if (!data) return;
      if (data.manifest?.creatures && editableCreatures.length === 0 && data.manifest.creatures.length > 0) {
        setEditableCreatures(data.manifest.creatures);
        setRawJsonText(JSON.stringify(data.manifest.creatures, null, 2));
      }
      if (data.job && !data.job.running) {
        if (pollTimerRef.current) {
          clearInterval(pollTimerRef.current);
          pollTimerRef.current = null;
        }
        await loadRunDetail(activeRunId, true);
        void fetchEnvAndRuns();
        if (data.job.exitCode === 0) {
          message.success(data.job.message || 'Pipeline step completed!');
          if (data.manifest?.status === 'data_ready') setActiveStep(1);
          else if (data.manifest?.status === 'assets_ready') setActiveStep(2);
          else if (data.manifest?.status === 'completed') setActiveStep(3);
        } else if (data.job.error) {
          message.error(data.job.error);
        }
      }
    }, 1500);

    return () => {
      if (pollTimerRef.current) {
        clearInterval(pollTimerRef.current);
        pollTimerRef.current = null;
      }
    };
  }, [activeRunId, job?.running, editableCreatures.length, loadRunDetail, fetchEnvAndRuns, message]);

  const buildActiveSecrets = () => {
    const out: Record<string, string> = {};
    if (secretOverrides.geminiApiKey.trim()) out.geminiApiKey = secretOverrides.geminiApiKey.trim();
    if (secretOverrides.cloudinaryCloudName.trim()) out.cloudinaryCloudName = secretOverrides.cloudinaryCloudName.trim();
    if (secretOverrides.cloudinaryApiKey.trim()) out.cloudinaryApiKey = secretOverrides.cloudinaryApiKey.trim();
    if (secretOverrides.cloudinaryApiSecret.trim()) out.cloudinaryApiSecret = secretOverrides.cloudinaryApiSecret.trim();
    return Object.keys(out).length > 0 ? out : undefined;
  };

  const buildSettingsPayload = () => ({
    textModel: textModel.trim() || 'gemini-4-hydrogen',
    imageModel: imageModel.trim() || 'gemini-nano-banana-2.1',
    preferredType: preferredType ?? null,
    evolutionArc: evolutionArc ?? null,
    stageCount,
    existingNames: existingPetNames,
    useStyleRefs,
    useEvolutionChainRef,
    spriteMode,
    spriteAspectRatio,
    spriteFrameCount: 6,
    spriteFrameSize,
    spriteFps,
    useRembg,
    uploadToCloudinary,
  });

  const handleStartNewRun = async (mode: 'data-only' | 'full-auto') => {
    const isAutoIdeate = !requestText.trim();
    setBulkResult(null);
    try {
      const res = await fetch('/api/creature-factory/runs', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          requestText: requestText.trim(),
          mode,
          settings: buildSettingsPayload(),
          templates,
          secrets: buildActiveSecrets(),
          skipCloudinary: !uploadToCloudinary,
        }),
      });
      const data = (await res.json()) as { runId?: string; job?: JobState; error?: string };
      if (!res.ok || !data.runId) {
        message.error(data.error ?? 'Failed to start pipeline.');
        return;
      }
      setActiveRunId(data.runId);
      setManifest(null);
      setBulkImport(null);
      setEditableCreatures([]);
      setJob(data.job ?? null);
      setActiveStep(mode === 'full-auto' ? 2 : 1);
      message.info(
        isAutoIdeate
          ? mode === 'full-auto'
            ? 'AI đang tự sáng tạo dòng sinh vật mới & chạy Full Auto...'
            : 'AI đang tự sáng tạo ý tưởng & sinh JSON dòng sinh vật mới...'
          : mode === 'full-auto'
            ? 'Đang chạy pipeline Full Auto...'
            : 'Đang sinh JSON dòng sinh vật...'
      );
    } catch (err) {
      message.error(err instanceof Error ? err.message : 'Request failed.');
    }
  };

  const handleSaveCreatures = async (andGenerateAssets = false) => {
    if (!activeRunId) return;
    let payload: CreatureSpec[] = editableCreatures;

    if (editorMode === 'json') {
      try {
        const parsed = JSON.parse(rawJsonText) as unknown;
        if (!Array.isArray(parsed) || parsed.length === 0) {
          message.error('JSON phải là mảng chứa ít nhất 1 sinh vật.');
          return;
        }
        payload = parsed as CreatureSpec[];
        setEditableCreatures(payload);
      } catch (err) {
        message.error(`JSON không hợp lệ: ${err instanceof Error ? err.message : String(err)}`);
        return;
      }
    }

    // Validate DB max lengths before proceeding
    for (const c of payload) {
      if (!c.Name?.trim()) {
        message.error('Mỗi sinh vật phải có Name.');
        return;
      }
      if (c.Name.trim().length > 100) {
        message.error(`Tên "${c.Name}" vượt quá 100 ký tự.`);
        return;
      }
      if ((c.Description ?? '').trim().length > 300) {
        message.error(`Mô tả của "${c.Name}" dài ${c.Description.trim().length}/300 ký tự — hãy rút ngắn trước khi tiếp tục.`);
        return;
      }
    }

    setSavingCreatures(true);
    try {
      const res = await fetch(`/api/creature-factory/runs/${encodeURIComponent(activeRunId)}/creatures`, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ creatures: payload }),
      });
      const data = (await res.json()) as { manifest?: RunManifest; error?: string };
      if (!res.ok) {
        message.error(data.error ?? 'Failed to save creature data.');
        return;
      }
      if (data.manifest) setManifest(data.manifest);
      setRawJsonText(JSON.stringify(payload, null, 2));
      message.success('Đã lưu dữ liệu creature line.');

      if (andGenerateAssets) {
        await handleTriggerAssets(undefined, 'all');
      }
    } finally {
      setSavingCreatures(false);
    }
  };

  const handleTriggerAssets = async (
    stageIndex?: number,
    assetType: 'all' | 'full' | 'portrait' | 'sprite' = 'all'
  ) => {
    if (!activeRunId) return;
    try {
      const res = await fetch(`/api/creature-factory/runs/${encodeURIComponent(activeRunId)}/assets`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          stageIndex,
          assetType,
          settings: buildSettingsPayload(),
          templates,
          secrets: buildActiveSecrets(),
        }),
      });
      const data = (await res.json()) as { job?: JobState; error?: string };
      if (!res.ok) {
        message.error(data.error ?? 'Failed to launch asset generation.');
        return;
      }
      setJob(data.job ?? null);
      setActiveStep(2);
      message.info(
        stageIndex === undefined
          ? 'Đang sinh ảnh Full → Portrait → Sprite 6-frame & tách nền...'
          : `Đang regenerate ảnh ${assetType} cho Stage ${stageIndex + 1}...`
      );
    } catch (err) {
      message.error(err instanceof Error ? err.message : 'Request failed.');
    }
  };

  const handleTriggerUpload = async (skipCloudinary = false) => {
    if (!activeRunId) return;
    try {
      const res = await fetch(`/api/creature-factory/runs/${encodeURIComponent(activeRunId)}/upload`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          skipCloudinary,
          secrets: buildActiveSecrets(),
        }),
      });
      const data = (await res.json()) as { job?: JobState; error?: string };
      if (!res.ok) {
        message.error(data.error ?? 'Failed to launch upload.');
        return;
      }
      setJob(data.job ?? null);
      message.info(skipCloudinary ? 'Đang xuất file JSON...' : 'Đang upload 3 slot lên Cloudinary & xuất Bulk Import JSON...');
    } catch (err) {
      message.error(err instanceof Error ? err.message : 'Request failed.');
    }
  };

  const handleOpenSavedRun = async (runId: string) => {
    setActiveRunId(runId);
    setBulkResult(null);
    const data = await loadRunDetail(runId, true);
    setRunsDrawerOpen(false);
    if (!data?.manifest) return;
    const status = data.manifest.status;
    if (status === 'completed' || data.bulkImport) setActiveStep(3);
    else if (status === 'assets_ready' || Object.keys(data.manifest.assets ?? {}).length > 0) setActiveStep(2);
    else if (data.manifest.creatures?.length > 0) setActiveStep(1);
    else setActiveStep(0);
  };

  const handleDeleteRun = async (runId: string) => {
    const res = await fetch(`/api/creature-factory/runs/${encodeURIComponent(runId)}`, { method: 'DELETE' });
    if (!res.ok) {
      const data = (await res.json().catch(() => ({}))) as { error?: string };
      message.error(data.error ?? 'Failed to delete run.');
      return;
    }
    if (activeRunId === runId) {
      setActiveRunId(null);
      setManifest(null);
      setBulkImport(null);
      setEditableCreatures([]);
      setJob(null);
      setActiveStep(0);
    }
    message.success('Deleted run.');
    void fetchEnvAndRuns();
  };

  const handleImportToWordSoul = async (dryRun: boolean) => {
    if (!bulkImport || bulkImport.length === 0) {
      message.warning('Chưa có dữ liệu bulk-import-pets.json.');
      return;
    }
    setImportingToDb(true);
    try {
      const { data } = await authApi.post<BulkImportResponse>(endpoints.petsBulkImport, {
        pets: bulkImport,
        dryRun,
      });
      setBulkResult(data);
      if (dryRun) {
        if (data.failedCount === 0) {
          message.success(`Dry-Run hợp lệ! (${data.succeededCount}/${data.totalSubmitted} pet sẵn sàng import kèm đủ visual slots)`);
        } else {
          message.warning(`Dry-Run phát hiện ${data.failedCount} lỗi.`);
        }
      } else {
        message.success(`Đã import thành công ${data.succeededCount} sinh vật (đủ Base, Avatar, IdleSprite) vào WordSoul!`);
      }
    } catch (err) {
      if (axios.isAxiosError(err)) {
        const resp = err.response?.data as BulkImportResponse & { message?: string; detail?: string } | undefined;
        if (resp && Array.isArray(resp.errors)) {
          setBulkResult(resp);
          message.error(`Import bị từ chối: ${resp.failedCount} lỗi validation.`);
        } else {
          message.error(resp?.detail ?? resp?.message ?? err.message);
        }
      } else {
        message.error('Import request failed.');
      }
    } finally {
      setImportingToDb(false);
    }
  };

  const updateCreatureField = <K extends keyof CreatureSpec>(index: number, key: K, value: CreatureSpec[K]) => {
    setEditableCreatures(prev => {
      const next = prev.map((item, idx) => (idx === index ? { ...item, [key]: value } : item));
      setRawJsonText(JSON.stringify(next, null, 2));
      return next;
    });
  };

  const updateVisualField = <K extends keyof VisualInputs>(index: number, key: K, value: VisualInputs[K]) => {
    setEditableCreatures(prev => {
      const next = prev.map((item, idx) =>
        idx === index ? { ...item, VisualInputs: { ...item.VisualInputs, [key]: value } } : item
      );
      setRawJsonText(JSON.stringify(next, null, 2));
      return next;
    });
  };

  const fileUrl = (relPath?: string, bust?: string) => {
    if (!activeRunId || !relPath) return '';
    return `/api/creature-factory/runs/${encodeURIComponent(activeRunId)}/files/${relPath}?t=${encodeURIComponent(bust ?? '')}`;
  };

  const downloadBulkJson = () => {
    if (!bulkImport) return;
    const blob = new Blob([JSON.stringify(bulkImport, null, 2)], { type: 'application/json;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `${activeRunId ?? 'creature-line'}-bulk-import-pets.json`;
    a.click();
    URL.revokeObjectURL(url);
  };

  const isRunning = Boolean(job?.running);
  const creaturesToDisplay = manifest?.creatures?.length ? manifest.creatures : editableCreatures;

  return (
    <div>
      {/* Header */}
      <div className="page-header">
        <div>
          <h1 className="page-title">Creature Factory Studio</h1>
          <p className="page-subtitle">
            Sinh JSON dòng tiến hóa → Ảnh Full → Portrait &amp; Sprite 6-frame → Tách nền rembg → Cloudinary → 1-Click Bulk Import.
          </p>
        </div>
        <Space wrap>
          <Button icon={<CodeOutlined />} onClick={() => setPromptsDrawerOpen(true)}>
            Prompt Templates
          </Button>
          <Button icon={<KeyOutlined />} onClick={() => setSecretsDrawerOpen(true)}>
            API Keys Override
          </Button>
          <Badge count={runs.length} size="small" overflowCount={99}>
            <Button icon={<FolderOpenOutlined />} onClick={() => setRunsDrawerOpen(true)}>
              Saved Runs
            </Button>
          </Badge>
          <Button icon={<ReloadOutlined />} loading={checkingEnv} onClick={() => void fetchEnvAndRuns()}>
            Check Env
          </Button>
        </Space>
      </div>

      {/* Environment Readiness Strip */}
      <Card size="small" style={{ marginBottom: 16 }}>
        {envError ? (
          <Alert type="error" showIcon title="Python Environment Error" description={envError} />
        ) : envStatus ? (
          <Space wrap size={[8, 8]} style={{ width: '100%', justifyContent: 'space-between' }}>
            <Space wrap size={6}>
              <Tag color="blue">Python {envStatus.pythonVersion}</Tag>
              <Tag
                icon={envStatus.packages['google-genai'] ? <CheckCircleOutlined /> : <WarningOutlined />}
                color={envStatus.packages['google-genai'] ? 'success' : 'error'}
              >
                google-genai
              </Tag>
              <Tag
                icon={envStatus.rembgReady ? <CheckCircleOutlined /> : <WarningOutlined />}
                color={envStatus.rembgReady ? 'success' : 'warning'}
              >
                rembg + onnxruntime
              </Tag>
              <Tag
                icon={envStatus.styleRefsReady ? <CheckCircleOutlined /> : <WarningOutlined />}
                color={envStatus.styleRefsReady ? 'cyan' : 'default'}
              >
                Style Boards: {envStatus.styleRefsReady ? 'Ready' : 'None'}
              </Tag>
              <Tag
                icon={envStatus.packages.cloudinary ? <CheckCircleOutlined /> : <WarningOutlined />}
                color={envStatus.packages.cloudinary ? 'success' : 'warning'}
              >
                cloudinary
              </Tag>
              <Tag
                color={envStatus.env.GEMINI_API_KEY || secretOverrides.geminiApiKey ? 'success' : 'error'}
              >
                GEMINI_API_KEY: {envStatus.env.GEMINI_API_KEY ? '.env OK' : secretOverrides.geminiApiKey ? 'Override OK' : 'Missing'}
              </Tag>
              <Tag
                color={
                  envStatus.cloudinaryReady ||
                  (secretOverrides.cloudinaryCloudName && secretOverrides.cloudinaryApiKey && secretOverrides.cloudinaryApiSecret)
                    ? 'success'
                    : 'warning'
                }
              >
                Cloudinary: {envStatus.cloudinaryReady ? '.env OK' : secretOverrides.cloudinaryCloudName ? 'Override OK' : 'Missing'}
              </Tag>
            </Space>
            {activeRunId && (
              <Tag color="purple">Active Run: {activeRunId}</Tag>
            )}
          </Space>
        ) : (
          <Text type="secondary">Checking Python environment…</Text>
        )}

        {envStatus && !envStatus.allPackagesReady && (
          <Alert
            type="warning"
            showIcon
            style={{ marginTop: 10, fontSize: 12 }}
            title="Chưa cài đủ thư viện Python cho Creature Factory"
            description={
              <div>
                Chạy lệnh sau trong terminal (khuyên dùng <code>.venv</code> trong <code>WordSoulApi/tools/creature-factory</code>):
                <pre style={{ margin: '6px 0 0', padding: 8, background: 'var(--bg-muted)', borderRadius: 6, fontSize: 11, overflowX: 'auto' }}>
{`cd WordSoulApi/tools/creature-factory
python -m venv .venv
.\\.venv\\Scripts\\Activate.ps1
pip install -r requirements.txt
Copy-Item .env.example .env`}
                </pre>
              </div>
            }
          />
        )}
      </Card>

      {/* Live Job Progress Banner */}
      {job && (job.running || job.error) && (
        <Card size="small" style={{ marginBottom: 16 }}>
          <Space orientation="vertical" style={{ width: '100%' }} size={8}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <Space>
                <Tag color={job.running ? 'processing' : job.error ? 'error' : 'success'}>
                  {job.running ? `RUNNING · ${job.stage.toUpperCase()}` : job.error ? 'FAILED' : 'DONE'}
                </Tag>
                <Text strong>{job.message}</Text>
              </Space>
              <Text type="secondary" style={{ fontSize: 12 }}>
                {job.percent}%
              </Text>
            </div>
            <Progress
              percent={job.percent}
              status={job.running ? 'active' : job.error ? 'exception' : 'success'}
              size="small"
            />
            {job.error && <Alert type="error" showIcon title={job.error} />}
            <Collapse
              size="small"
              items={[
                {
                  key: 'logs',
                  label: `Pipeline Logs (${job.logs.length} lines)`,
                  children: (
                    <pre
                      style={{
                        maxHeight: 200,
                        overflowY: 'auto',
                        margin: 0,
                        padding: 8,
                        background: 'var(--bg-muted)',
                        borderRadius: 6,
                        fontSize: 11,
                        whiteSpace: 'pre-wrap',
                      }}
                    >
                      {job.logs.join('\n')}
                    </pre>
                  ),
                },
              ]}
            />
          </Space>
        </Card>
      )}

      {/* 4-Step Wizard Header */}
      <Card size="small" style={{ marginBottom: 16 }}>
        <Steps
          current={activeStep}
          onChange={step => setActiveStep(step)}
          size="small"
          items={[
            { title: '1. Concept & Config', icon: <SettingOutlined /> },
            {
              title: '2. Review Data JSON',
              icon: <ExperimentOutlined />,
              disabled: !activeRunId && editableCreatures.length === 0,
            },
            {
              title: '3. Visuals & 6-Frame Sprite',
              icon: <PlayCircleOutlined />,
              disabled: !activeRunId,
            },
            {
              title: '4. Bulk JSON & Import',
              icon: <CloudUploadOutlined />,
              disabled: !activeRunId,
            },
          ]}
        />
      </Card>

      {/* ── STEP 0: CONCEPT & CONFIG ─────────────────────────────────────── */}
      {activeStep === 0 && (
        <Row gutter={16}>
          <Col xs={24} lg={15}>
            <Card title="Mô tả Dòng Sinh Vật (Tùy chọn — Để trống để AI tự sáng tạo)" size="small">
              <Space orientation="vertical" size={12} style={{ width: '100%' }}>
                <Input.TextArea
                  rows={5}
                  value={requestText}
                  onChange={e => setRequestText(e.target.value)}
                  placeholder="Để trống để AI tự sáng tạo ngẫu nhiên 1 dòng sinh vật mới chưa trùng tên — hoặc nhập mô tả cụ thể (VD: dòng tiến hóa 3 cấp hệ Tide lấy cảm hứng từ rái cá suối...)"
                />
                <Row gutter={8} align="middle">
                  <Col xs={24} sm={8}>
                    <Text style={{ fontSize: 12, display: 'block', marginBottom: 4 }}>Hệ chính ưu tiên</Text>
                    <Select
                      allowClear
                      placeholder="Auto (AI tự chọn)"
                      value={preferredType}
                      onChange={setPreferredType}
                      style={{ width: '100%' }}
                      options={PET_TYPES.map(t => ({ value: t, label: t }))}
                    />
                  </Col>
                  <Col xs={24} sm={10}>
                    <Text style={{ fontSize: 12, display: 'block', marginBottom: 4 }}>Dáng tiến hóa (Silhouette Arc)</Text>
                    <Select
                      allowClear
                      placeholder="Auto (Ngẫu nhiên sáng tạo)"
                      value={evolutionArc}
                      onChange={setEvolutionArc}
                      style={{ width: '100%' }}
                      options={[
                        { value: 'orb_feral_phantom', label: 'Orb → Feral Gremlin → Winged Phantom' },
                        { value: 'quirky_brawler_titan', label: 'Quirky Critter → Brawler → Hulking Titan' },
                        { value: 'wisp_trickster_sovereign', label: 'Wisp → Trickster → Mystic Sovereign' },
                        { value: 'shell_armored_colossus', label: 'Shell/Bud → Armored → Colossus' },
                        { value: 'lanky_swift_serpent', label: 'Sprout/Larva → Hunter → Serpent/Leviathan' },
                        { value: 'chibi_exaggerated_apex', label: 'Mascot → Exaggerated → Fierce Apex' },
                      ]}
                    />
                  </Col>
                  <Col xs={24} sm={6}>
                    <Text style={{ fontSize: 12, display: 'block', marginBottom: 4 }}>Số cấp</Text>
                    <Segmented
                      block
                      value={stageCount}
                      onChange={v => setStageCount(Number(v))}
                      options={[
                        { value: 1, label: '1' },
                        { value: 2, label: '2' },
                        { value: 3, label: '3' },
                      ]}
                    />
                  </Col>
                </Row>
                <Space wrap size={6} style={{ justifyContent: 'space-between', width: '100%' }}>
                  <Space wrap size={6}>
                    <Text type="secondary" style={{ fontSize: 12 }}>Gợi ý nhanh:</Text>
                    {QUICK_PRESETS.map(p => (
                      <Button key={p.label} size="small" onClick={() => setRequestText(p.prompt)}>
                        {p.label}
                      </Button>
                    ))}
                    {requestText.trim() && (
                      <Button size="small" type="text" onClick={() => setRequestText('')}>
                        Xóa (Chế độ Auto-Ideate)
                      </Button>
                    )}
                  </Space>
                  {existingPetNames.length > 0 && (
                    <Tag color="cyan" style={{ marginInlineEnd: 0, fontSize: 11 }}>
                      Tự tránh trùng {existingPetNames.length} Pet hiện có
                    </Tag>
                  )}
                </Space>

                <Divider style={{ margin: '8px 0' }} />

                <Space wrap>
                  <Button
                    type="primary"
                    size="large"
                    icon={<ExperimentOutlined />}
                    loading={isRunning}
                    onClick={() => void handleStartNewRun('data-only')}
                  >
                    {requestText.trim()
                      ? 'Bước 1: Sinh Data JSON (Duyệt trước khi tạo ảnh)'
                      : 'Bước 1: AI Tự Sáng Tạo & Sinh Data JSON'}
                  </Button>
                  <Button
                    size="large"
                    icon={<RocketOutlined />}
                    loading={isRunning}
                    onClick={() => void handleStartNewRun('full-auto')}
                  >
                    {requestText.trim() ? 'Chạy Full Auto (A → Z)' : 'AI Tự Sáng Tạo & Full Auto (A → Z)'}
                  </Button>
                </Space>
              </Space>
            </Card>
          </Col>

          <Col xs={24} lg={9}>
            <Card title="Cấu hình Pipeline" size="small">
              <Space orientation="vertical" size={10} style={{ width: '100%' }}>
                <div>
                  <Text style={{ fontSize: 12, display: 'block', marginBottom: 4 }}>Gemini Text Model</Text>
                  <Input
                    value={textModel}
                    onChange={e => setTextModel(e.target.value)}
                    placeholder="gemini-4-hydrogen"
                  />
                  <Space size={4} style={{ marginTop: 4 }} wrap>
                    {['gemini-4-hydrogen', 'gemini-2.5-flash'].map(m => (
                      <Tag
                        key={m}
                        style={{ cursor: 'pointer', fontSize: 10 }}
                        color={textModel === m ? 'blue' : 'default'}
                        onClick={() => setTextModel(m)}
                      >
                        {m}
                      </Tag>
                    ))}
                  </Space>
                </div>
                <div>
                  <Text style={{ fontSize: 12, display: 'block', marginBottom: 4 }}>Gemini Image Model</Text>
                  <Input
                    value={imageModel}
                    onChange={e => setImageModel(e.target.value)}
                    placeholder="gemini-nano-banana-2.1"
                  />
                  <Space size={4} style={{ marginTop: 4 }} wrap>
                    {['gemini-nano-banana-2.1', 'gemini-2.5-flash-image', 'gemini-3-pro-image-preview'].map(m => (
                      <Tag
                        key={m}
                        style={{ cursor: 'pointer', fontSize: 10 }}
                        color={imageModel === m ? 'blue' : 'default'}
                        onClick={() => setImageModel(m)}
                      >
                        {m}
                      </Tag>
                    ))}
                  </Space>
                </div>
                <div>
                  <Text style={{ fontSize: 12, display: 'block', marginBottom: 4 }}>Chế độ sinh Idle Sprite</Text>
                  <Segmented
                    block
                    size="small"
                    value={spriteMode}
                    onChange={v => setSpriteMode(v as 'pingpong_2x2' | 'horizontal_6')}
                    options={[
                      { value: 'pingpong_2x2', label: '2×2 → 6-Frame Ping-Pong' },
                      { value: 'horizontal_6', label: '6-Frame Ngang (1×6)' },
                    ]}
                  />
                </div>
                <Row gutter={8}>
                  {spriteMode === 'horizontal_6' && (
                    <Col span={8}>
                      <Text style={{ fontSize: 12, display: 'block', marginBottom: 4 }}>Sprite Ratio</Text>
                      <Select
                        value={spriteAspectRatio}
                        onChange={setSpriteAspectRatio}
                        style={{ width: '100%' }}
                        options={[
                          { value: '21:9', label: '21:9' },
                          { value: '3:1', label: '3:1' },
                          { value: '16:9', label: '16:9' },
                        ]}
                      />
                    </Col>
                  )}
                  <Col span={spriteMode === 'horizontal_6' ? 8 : 12}>
                    <Text style={{ fontSize: 12, display: 'block', marginBottom: 4 }}>Frame Size</Text>
                    <Select
                      value={spriteFrameSize}
                      onChange={setSpriteFrameSize}
                      style={{ width: '100%' }}
                      options={[
                        { value: 64, label: '64 px' },
                        { value: 128, label: '128 px' },
                        { value: 256, label: '256 px' },
                      ]}
                    />
                  </Col>
                  <Col span={spriteMode === 'horizontal_6' ? 8 : 12}>
                    <Text style={{ fontSize: 12, display: 'block', marginBottom: 4 }}>Default FPS</Text>
                    <InputNumber
                      min={1}
                      max={24}
                      value={spriteFps}
                      onChange={v => setSpriteFps(Number(v ?? 6))}
                      style={{ width: '100%' }}
                    />
                  </Col>
                </Row>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                  <div>
                    <div style={{ fontSize: 12, fontWeight: 500 }}>Style Reference Board (1 ảnh ghép gọn)</div>
                    <div style={{ fontSize: 11, color: 'var(--text-muted)' }}>Khóa phong cách anime monster-taming &amp; icon nâu đậm (+~258 input tokens)</div>
                  </div>
                  <Switch checked={useStyleRefs} onChange={setUseStyleRefs} />
                </div>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                  <div>
                    <div style={{ fontSize: 12, fontWeight: 500 }}>Chuỗi Reference Tiến hóa (Stage 1 → 2 → 3)</div>
                    <div style={{ fontSize: 11, color: 'var(--text-muted)' }}>Giữ đồng nhất DNA gương mặt &amp; bảng màu giữa các cấp</div>
                  </div>
                  <Switch checked={useEvolutionChainRef} onChange={setUseEvolutionChainRef} />
                </div>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                  <div>
                    <div style={{ fontSize: 12, fontWeight: 500 }}>Tách nền trong suốt bằng rembg</div>
                    <div style={{ fontSize: 11, color: 'var(--text-muted)' }}>Tắt sẽ fallback sang flood-fill theo biên trắng</div>
                  </div>
                  <Switch checked={useRembg} onChange={setUseRembg} />
                </div>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                  <div>
                    <div style={{ fontSize: 12, fontWeight: 500 }}>Tự động Upload Cloudinary (Full Auto)</div>
                    <div style={{ fontSize: 11, color: 'var(--text-muted)' }}>Tắt nếu muốn duyệt ảnh local trước rồi mới upload</div>
                  </div>
                  <Switch checked={uploadToCloudinary} onChange={setUploadToCloudinary} />
                </div>
              </Space>
            </Card>
          </Col>
        </Row>
      )}

      {/* ── STEP 1: REVIEW & EDIT CREATURE LINE JSON ─────────────────────── */}
      {activeStep === 1 && (
        <Card
          size="small"
          title={`Duyệt & Chỉnh sửa Creature Line (${editableCreatures.length} stage)`}
          extra={
            <Space wrap>
              <Segmented
                size="small"
                value={editorMode}
                onChange={v => setEditorMode(v as 'cards' | 'json')}
                options={[
                  { value: 'cards', label: 'Visual Cards' },
                  { value: 'json', label: 'Raw JSON' },
                ]}
              />
              <Button icon={<SaveOutlined />} loading={savingCreatures} onClick={() => void handleSaveCreatures(false)}>
                Save Draft
              </Button>
              <Button
                type="primary"
                icon={<ThunderboltOutlined />}
                loading={savingCreatures || isRunning}
                onClick={() => void handleSaveCreatures(true)}
              >
                Save &amp; Generate All Images
              </Button>
            </Space>
          }
        >
          {editableCreatures.length === 0 ? (
            <Empty description={isRunning ? 'Gemini đang sinh dữ liệu dòng sinh vật…' : 'Chưa có dữ liệu sinh vật.'} />
          ) : editorMode === 'json' ? (
            <Input.TextArea
              rows={20}
              value={rawJsonText}
              onChange={e => setRawJsonText(e.target.value)}
              style={{ fontFamily: 'var(--font-mono, monospace)', fontSize: 12 }}
            />
          ) : (
            <Row gutter={[12, 12]}>
              {editableCreatures.map((creature, idx) => {
                const descLen = (creature.Description ?? '').trim().length;
                return (
                  <Col xs={24} lg={8} key={idx}>
                    <Card
                      size="small"
                      type="inner"
                      title={
                        <Space>
                          <Tag color="blue">Stage {idx + 1}</Tag>
                          <span>{creature.Name}</span>
                        </Space>
                      }
                    >
                      <Space orientation="vertical" size={8} style={{ width: '100%' }}>
                        <Row gutter={8}>
                          <Col span={16}>
                            <Text style={{ fontSize: 11 }}>Name (≤100)</Text>
                            <Input
                              size="small"
                              value={creature.Name}
                              onChange={e => updateCreatureField(idx, 'Name', e.target.value)}
                            />
                          </Col>
                          <Col span={8}>
                            <Text style={{ fontSize: 11 }}>Req. Lv</Text>
                            <InputNumber
                              size="small"
                              min={1}
                              style={{ width: '100%' }}
                              value={creature.RequiredLevel ?? (idx === 0 ? 1 : idx === 1 ? 12 : 24)}
                              onChange={v => updateCreatureField(idx, 'RequiredLevel', Number(v ?? 1))}
                            />
                          </Col>
                        </Row>

                        <div>
                          <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                            <Text style={{ fontSize: 11 }}>Description (English lore)</Text>
                            <Text style={{ fontSize: 11, color: descLen > 300 ? '#DC2626' : 'var(--text-muted)' }}>
                              {descLen}/300
                            </Text>
                          </div>
                          <Input.TextArea
                            rows={3}
                            status={descLen > 300 ? 'error' : undefined}
                            value={creature.Description}
                            onChange={e => updateCreatureField(idx, 'Description', e.target.value)}
                          />
                        </div>

                        <Row gutter={8}>
                          <Col span={8}>
                            <Text style={{ fontSize: 11 }}>Rarity</Text>
                            <Select
                              size="small"
                              style={{ width: '100%' }}
                              value={creature.Rarity}
                              onChange={v => updateCreatureField(idx, 'Rarity', v)}
                              options={RARITIES.map(r => ({ value: r, label: r }))}
                            />
                          </Col>
                          <Col span={8}>
                            <Text style={{ fontSize: 11 }}>PetType</Text>
                            <Select
                              size="small"
                              style={{ width: '100%' }}
                              value={creature.PetType}
                              onChange={v => updateCreatureField(idx, 'PetType', v)}
                              options={PET_TYPES.map(t => ({ value: t, label: t }))}
                            />
                          </Col>
                          <Col span={8}>
                            <Text style={{ fontSize: 11 }}>Secondary</Text>
                            <Select
                              size="small"
                              allowClear
                              style={{ width: '100%' }}
                              value={creature.SecondaryType ?? undefined}
                              onChange={v => updateCreatureField(idx, 'SecondaryType', v ?? null)}
                              options={PET_TYPES.map(t => ({ value: t, label: t }))}
                            />
                          </Col>
                        </Row>

                        <Collapse
                          size="small"
                          items={[
                            {
                              key: 'visuals',
                              label: 'VisualInputs (8 fields)',
                              children: (
                                <Space orientation="vertical" size={6} style={{ width: '100%' }}>
                                  {(
                                    [
                                      'CONCEPT',
                                      'STAGE_SCALE',
                                      'BODY_SHAPE',
                                      'KEY_FEATURES',
                                      'COLOR_PALETTE',
                                      'ELEMENT_VFX',
                                      'PERSONALITY',
                                      'IDLE_ACTION',
                                    ] as const
                                  ).map(field => (
                                    <div key={field}>
                                      <Text style={{ fontSize: 10 }} type="secondary">
                                        {field}
                                      </Text>
                                      <Input.TextArea
                                        autoSize={{ minRows: 1, maxRows: 3 }}
                                        size="small"
                                        value={creature.VisualInputs?.[field] ?? ''}
                                        onChange={e =>
                                          updateVisualField(
                                            idx,
                                            field,
                                            field === 'ELEMENT_VFX' && !e.target.value.trim() ? null : e.target.value
                                          )
                                        }
                                      />
                                    </div>
                                  ))}
                                </Space>
                              ),
                            },
                          ]}
                        />
                      </Space>
                    </Card>
                  </Col>
                );
              })}
            </Row>
          )}
        </Card>
      )}

      {/* ── STEP 2: VISUAL ASSETS & LIVE 6-FRAME SPRITE PREVIEW ─────────── */}
      {activeStep === 2 && (
        <Space orientation="vertical" size={14} style={{ width: '100%' }}>
          <Card size="small">
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 12 }}>
              <Space wrap>
                <Segmented
                  value={previewLayer}
                  onChange={v => setPreviewLayer(v as 'transparent' | 'raw')}
                  options={[
                    { value: 'transparent', label: 'Transparent (Đã tách nền)' },
                    { value: 'raw', label: 'Raw (Ảnh gốc từ Gemini)' },
                  ]}
                />
                <Space size={6}>
                  <Text style={{ fontSize: 12 }}>Preview FPS:</Text>
                  <Slider
                    min={2}
                    max={14}
                    value={previewFps}
                    onChange={setPreviewFps}
                    style={{ width: 90, margin: 0 }}
                  />
                  <Tag>{previewFps} FPS</Tag>
                </Space>
              </Space>

              <Space wrap>
                <Button
                  icon={<ReloadOutlined />}
                  loading={isRunning}
                  onClick={() => void handleTriggerAssets(undefined, 'all')}
                >
                  Regenerate All Assets
                </Button>
                <Button
                  icon={<DownloadOutlined />}
                  loading={isRunning}
                  onClick={() => void handleTriggerUpload(true)}
                >
                  Export JSON Only
                </Button>
                <Button
                  type="primary"
                  icon={<CloudUploadOutlined />}
                  loading={isRunning}
                  onClick={() => void handleTriggerUpload(false)}
                >
                  Upload Cloudinary &amp; Export Bulk JSON
                </Button>
              </Space>
            </div>
          </Card>

          {creaturesToDisplay.map((creature, idx) => {
            const stageAssets = manifest?.assets?.[String(idx)] ?? {};
            const full = stageAssets.full;
            const portrait = stageAssets.portrait;
            const sprite = stageAssets.sprite;

            const fullSrc = fileUrl(previewLayer === 'transparent' ? full?.transparentFile : full?.rawFile, full?.updatedAtUtc);
            const portraitSrc = fileUrl(
              previewLayer === 'transparent' ? portrait?.transparentFile : portrait?.rawFile,
              portrait?.updatedAtUtc
            );
            const spriteSrc = fileUrl(
              previewLayer === 'transparent' ? sprite?.transparentFile : sprite?.rawFile,
              sprite?.updatedAtUtc
            );

            return (
              <Card
                key={idx}
                size="small"
                title={
                  <Space>
                    <Tag color="blue">Stage {idx + 1}</Tag>
                    <strong>{creature.Name}</strong>
                    <Tag>{creature.PetType}</Tag>
                    {creature.SecondaryType && <Tag>{creature.SecondaryType}</Tag>}
                    <Tag color="gold">{creature.Rarity}</Tag>
                  </Space>
                }
              >
                <Row gutter={[12, 12]}>
                  {/* Full Body */}
                  <Col xs={24} md={7}>
                    <Card
                      size="small"
                      type="inner"
                      title="Full Body (Base · 1:1)"
                      extra={
                        <Button
                          size="small"
                          icon={<ReloadOutlined />}
                          disabled={isRunning}
                          onClick={() => void handleTriggerAssets(idx, 'full')}
                        >
                          Regen
                        </Button>
                      }
                    >
                      <div
                        style={{
                          ...CHECKERBOARD_STYLE,
                          height: 170,
                          borderRadius: 6,
                          display: 'flex',
                          alignItems: 'center',
                          justifyContent: 'center',
                          overflow: 'hidden',
                        }}
                      >
                        {fullSrc ? (
                          // eslint-disable-next-line @next/next/no-img-element
                          <img src={fullSrc} alt={creature.Name} style={{ maxHeight: 160, maxWidth: '100%', objectFit: 'contain' }} />
                        ) : (
                          <Text type="secondary" style={{ fontSize: 12 }}>Pending…</Text>
                        )}
                      </div>
                      <Space size={4} style={{ marginTop: 8 }} wrap>
                        {full?.width && <Tag style={{ fontSize: 10 }}>{full.width}×{full.height}</Tag>}
                        {full?.cloudinaryUrl && <Tag color="green" style={{ fontSize: 10 }}>Cloudinary OK</Tag>}
                      </Space>
                    </Card>
                  </Col>

                  {/* Portrait */}
                  <Col xs={24} md={7}>
                    <Card
                      size="small"
                      type="inner"
                      title="Portrait Icon (Avatar · 1:1)"
                      extra={
                        <Button
                          size="small"
                          icon={<ReloadOutlined />}
                          disabled={isRunning || !full?.rawFile}
                          onClick={() => void handleTriggerAssets(idx, 'portrait')}
                        >
                          Regen
                        </Button>
                      }
                    >
                      <div
                        style={{
                          ...CHECKERBOARD_STYLE,
                          height: 170,
                          borderRadius: 6,
                          display: 'flex',
                          alignItems: 'center',
                          justifyContent: 'center',
                          overflow: 'hidden',
                        }}
                      >
                        {portraitSrc ? (
                          // eslint-disable-next-line @next/next/no-img-element
                          <img src={portraitSrc} alt={`${creature.Name} avatar`} style={{ maxHeight: 150, maxWidth: '100%', objectFit: 'contain' }} />
                        ) : (
                          <Text type="secondary" style={{ fontSize: 12 }}>Pending…</Text>
                        )}
                      </div>
                      <Space size={4} style={{ marginTop: 8 }} wrap>
                        {portrait?.width && <Tag style={{ fontSize: 10 }}>{portrait.width}×{portrait.height}</Tag>}
                        {portrait?.cloudinaryUrl && <Tag color="green" style={{ fontSize: 10 }}>Cloudinary OK</Tag>}
                      </Space>
                    </Card>
                  </Col>

                  {/* 6-Frame Sprite Sheet */}
                  <Col xs={24} md={10}>
                    <Card
                      size="small"
                      type="inner"
                      title="Idle Sprite Sheet (6:1 · 6 Frames)"
                      extra={
                        <Button
                          size="small"
                          icon={<ReloadOutlined />}
                          disabled={isRunning || !full?.rawFile}
                          onClick={() => void handleTriggerAssets(idx, 'sprite')}
                        >
                          Regen
                        </Button>
                      }
                    >
                      <Row gutter={8} align="middle">
                        <Col span={9}>
                          <div
                            style={{
                              ...CHECKERBOARD_STYLE,
                              height: 130,
                              borderRadius: 6,
                              display: 'flex',
                              alignItems: 'center',
                              justifyContent: 'center',
                            }}
                          >
                            {sprite?.transparentFile ? (
                              <AnimatedSpriteBox
                                url={fileUrl(sprite.transparentFile, sprite.updatedAtUtc)}
                                frameCount={sprite.frameCount ?? 6}
                                fps={previewFps}
                                size={112}
                              />
                            ) : (
                              <Text type="secondary" style={{ fontSize: 12 }}>Pending…</Text>
                            )}
                          </div>
                        </Col>
                        <Col span={15}>
                          <div
                            style={{
                              ...CHECKERBOARD_STYLE,
                              height: 130,
                              borderRadius: 6,
                              display: 'flex',
                              alignItems: 'center',
                              justifyContent: 'center',
                              padding: 6,
                              overflowX: 'auto',
                            }}
                          >
                            {spriteSrc ? (
                              // eslint-disable-next-line @next/next/no-img-element
                              <img src={spriteSrc} alt={`${creature.Name} strip`} style={{ maxHeight: 112, maxWidth: '100%', objectFit: 'contain' }} />
                            ) : (
                              <Text type="secondary" style={{ fontSize: 12 }}>6-frame horizontal strip</Text>
                            )}
                          </div>
                        </Col>
                      </Row>
                      <Space size={4} style={{ marginTop: 8 }} wrap>
                        {sprite?.width && <Tag style={{ fontSize: 10 }}>{sprite.width}×{sprite.height}</Tag>}
                        {sprite?.aspectRatio && <Tag style={{ fontSize: 10 }}>Gen {sprite.aspectRatio}</Tag>}
                        {sprite?.cloudinaryUrl && <Tag color="green" style={{ fontSize: 10 }}>Cloudinary OK</Tag>}
                      </Space>
                    </Card>
                  </Col>
                </Row>
              </Card>
            );
          })}
        </Space>
      )}

      {/* ── STEP 3: BULK IMPORT JSON & 1-CLICK IMPORT ────────────────────── */}
      {activeStep === 3 && (
        <Card
          size="small"
          title="WordSoul Bulk Import Pets JSON (3 Visual Slots Included)"
          extra={
            <Space wrap>
              <Button
                icon={<CopyOutlined />}
                disabled={!bulkImport}
                onClick={() => {
                  if (!bulkImport) return;
                  void navigator.clipboard.writeText(JSON.stringify(bulkImport, null, 2));
                  message.success('Đã sao chép Bulk Import JSON.');
                }}
              >
                Copy JSON
              </Button>
              <Button icon={<DownloadOutlined />} disabled={!bulkImport} onClick={downloadBulkJson}>
                Download .json
              </Button>
              <Button
                icon={<ExperimentOutlined />}
                loading={importingToDb}
                disabled={!bulkImport}
                onClick={() => void handleImportToWordSoul(true)}
              >
                Dry-Run Validate
              </Button>
              <Button
                type="primary"
                icon={<CheckCircleOutlined />}
                loading={importingToDb}
                disabled={!bulkImport}
                onClick={() => void handleImportToWordSoul(false)}
              >
                1-Click Import into WordSoul
              </Button>
            </Space>
          }
        >
          {bulkResult && (
            <Alert
              style={{ marginBottom: 12 }}
              showIcon
              type={bulkResult.failedCount > 0 ? 'warning' : 'success'}
              title={`${bulkResult.dryRun ? 'Dry-Run' : 'Import'} Result: ${bulkResult.succeededCount} succeeded, ${bulkResult.failedCount} failed (of ${bulkResult.totalSubmitted})`}
              description={
                bulkResult.errors.length > 0 ? (
                  <div>
                    {bulkResult.errors.map((e, i) => (
                      <div key={i}>
                        <strong>Row #{e.rowIndex}{e.key ? ` (${e.key})` : ''}:</strong> [{e.errorCode}] {e.message}
                      </div>
                    ))}
                  </div>
                ) : !bulkResult.dryRun ? (
                  <Button size="small" type="link" style={{ padding: 0 }} onClick={() => router.push('/pets')}>
                    Mở trang Pet Management (/pets) để kiểm tra ngay →
                  </Button>
                ) : undefined
              }
            />
          )}

          {bulkImport ? (
            <pre
              style={{
                maxHeight: 460,
                overflow: 'auto',
                margin: 0,
                padding: 12,
                background: 'var(--bg-muted)',
                borderRadius: 6,
                fontSize: 12,
              }}
            >
              {JSON.stringify(bulkImport, null, 2)}
            </pre>
          ) : (
            <Empty description="Chưa có file bulk-import-pets.json. Hãy chạy bước Upload Cloudinary & Export Bulk JSON trước." />
          )}
        </Card>
      )}

      {/* ── DRAWER: SAVED RUNS ───────────────────────────────────────────── */}
      <Drawer
        title="Saved Creature Factory Runs"
        open={runsDrawerOpen}
        onClose={() => setRunsDrawerOpen(false)}
        width={460}
      >
        {runs.length === 0 ? (
          <Empty description="Chưa có lần chạy nào trong tools/creature-factory/outputs/." />
        ) : (
          <Space orientation="vertical" size={10} style={{ width: '100%' }}>
            {runs.map(run => (
              <Card key={run.runId} size="small">
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 8 }}>
                  <div style={{ minWidth: 0 }}>
                    <Text strong style={{ fontSize: 12 }}>{run.runId}</Text>
                    <Paragraph ellipsis={{ rows: 2 }} type="secondary" style={{ fontSize: 12, margin: '4px 0' }}>
                      {run.requestText || '(No request text)'}
                    </Paragraph>
                    <Space size={4} wrap>
                      <Tag color={run.status === 'completed' ? 'green' : run.status === 'failed' ? 'red' : 'blue'}>
                        {run.status}
                      </Tag>
                      {run.creatureNames.map(n => (
                        <Tag key={n} style={{ fontSize: 10 }}>{n}</Tag>
                      ))}
                    </Space>
                  </div>
                  <Space size={4}>
                    <Tooltip title="Open run">
                      <Button size="small" type="primary" onClick={() => void handleOpenSavedRun(run.runId)}>
                        Open
                      </Button>
                    </Tooltip>
                    <Popconfirm
                      title="Delete this run folder?"
                      onConfirm={() => void handleDeleteRun(run.runId)}
                    >
                      <Button size="small" danger icon={<DeleteOutlined />} disabled={run.isJobRunning} />
                    </Popconfirm>
                  </Space>
                </div>
              </Card>
            ))}
          </Space>
        )}
      </Drawer>

      {/* ── DRAWER: CUSTOMIZE 4 PROMPT TEMPLATES ────────────────────────── */}
      <Drawer
        title="Customize 4 Prompt Templates"
        open={promptsDrawerOpen}
        onClose={() => setPromptsDrawerOpen(false)}
        width={640}
        extra={
          <Button
            size="small"
            onClick={() => {
              if (envStatus?.defaultTemplates) {
                setTemplates(envStatus.defaultTemplates);
                message.success('Restored default prompt templates.');
              }
            }}
          >
            Reset Defaults
          </Button>
        }
      >
        <Space orientation="vertical" size={14} style={{ width: '100%' }}>
          <div>
            <Text strong>1. Creature Data Prompt ({'{REQUEST}'})</Text>
            <Input.TextArea
              rows={8}
              value={templates.dataPrompt}
              onChange={e => setTemplates(prev => ({ ...prev, dataPrompt: e.target.value }))}
              style={{ marginTop: 4, fontSize: 12 }}
            />
          </div>
          <div>
            <Text strong>2. Full Body Image Prompt (1:1)</Text>
            <Input.TextArea
              rows={5}
              value={templates.fullPrompt}
              onChange={e => setTemplates(prev => ({ ...prev, fullPrompt: e.target.value }))}
              style={{ marginTop: 4, fontSize: 12 }}
            />
          </div>
          <div>
            <Text strong>3. Portrait / UI Icon Prompt (1:1 · Full as Reference)</Text>
            <Input.TextArea
              rows={5}
              value={templates.portraitPrompt}
              onChange={e => setTemplates(prev => ({ ...prev, portraitPrompt: e.target.value }))}
              style={{ marginTop: 4, fontSize: 12 }}
            />
          </div>
          <div>
            <Text strong>4. Horizontal 6-Frame Sprite Sheet Prompt (Full as Reference)</Text>
            <Input.TextArea
              rows={5}
              value={templates.spritePrompt}
              onChange={e => setTemplates(prev => ({ ...prev, spritePrompt: e.target.value }))}
              style={{ marginTop: 4, fontSize: 12 }}
            />
          </div>
        </Space>
      </Drawer>

      {/* ── DRAWER: TEMPORARY API KEYS OVERRIDE ─────────────────────────── */}
      <Drawer
        title="Temporary API Keys Override (In-Memory Only)"
        open={secretsDrawerOpen}
        onClose={() => setSecretsDrawerOpen(false)}
        width={420}
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 14, fontSize: 12 }}
          title="Không bắt buộc nếu đã điền file tools/creature-factory/.env"
          description="Giá trị nhập ở đây chỉ tồn tại trong bộ nhớ phiên hiện tại và được xóa ngay sau khi chạy xong, không ghi vào Git."
        />
        <Space orientation="vertical" size={12} style={{ width: '100%' }}>
          <div>
            <Text style={{ fontSize: 12 }}>GEMINI_API_KEY</Text>
            <Input.Password
              value={secretOverrides.geminiApiKey}
              onChange={e => setSecretOverrides(prev => ({ ...prev, geminiApiKey: e.target.value }))}
              placeholder="AIza..."
            />
          </div>
          <div>
            <Text style={{ fontSize: 12 }}>CLOUDINARY_CLOUD_NAME</Text>
            <Input
              value={secretOverrides.cloudinaryCloudName}
              onChange={e => setSecretOverrides(prev => ({ ...prev, cloudinaryCloudName: e.target.value }))}
            />
          </div>
          <div>
            <Text style={{ fontSize: 12 }}>CLOUDINARY_API_KEY</Text>
            <Input
              value={secretOverrides.cloudinaryApiKey}
              onChange={e => setSecretOverrides(prev => ({ ...prev, cloudinaryApiKey: e.target.value }))}
            />
          </div>
          <div>
            <Text style={{ fontSize: 12 }}>CLOUDINARY_API_SECRET</Text>
            <Input.Password
              value={secretOverrides.cloudinaryApiSecret}
              onChange={e => setSecretOverrides(prev => ({ ...prev, cloudinaryApiSecret: e.target.value }))}
            />
          </div>
        </Space>
      </Drawer>
    </div>
  );
}

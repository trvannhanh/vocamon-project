'use client';

import React, { useEffect, useMemo, useState } from 'react';
import {
  Alert,
  App,
  Button,
  Col,
  Divider,
  Form,
  Input,
  InputNumber,
  Modal,
  Popconfirm,
  Row,
  Space,
  Switch,
  Tabs,
  Tag,
  Typography,
  Upload,
} from 'antd';
import type { UploadFile } from 'antd';
import {
  DeleteOutlined,
  ExperimentOutlined,
  PictureOutlined,
  PlayCircleOutlined,
  SaveOutlined,
  UploadOutlined,
  UserOutlined,
} from '@ant-design/icons';
import axios from 'axios';
import { authApi, endpoints } from '@/services/api';
import AiImageGeneratorModal from '@/components/AiImageGeneratorModal';
import {
  buildSoulkinAvatarPrompt,
  buildSoulkinImagePrompt,
} from '@/utils/soulkinPromptBuilder';

const { Text } = Typography;

export type PetVisualSlotName = 'Base' | 'Avatar' | 'IdleSprite';

export interface PetVisualSlotAsset {
  slot: string;
  url: string;
  version: number;
  contentType?: string | null;
  frameCount?: number | null;
  frameWidth?: number | null;
  frameHeight?: number | null;
  fps?: number | null;
  source?: string | null;
  license?: string | null;
  attribution?: string | null;
  rightsCleared: boolean;
  updatedAtUtc?: string | null;
}

export interface PetVisualTarget {
  id: number;
  name: string;
  description: string;
  imageUrl: string;
  rarity: string;
  type: string;
  secondaryType?: string;
  baseFormId?: number;
  nextEvolutionId?: number;
  requiredLevel?: number;
  visualAssets?: Record<string, PetVisualSlotAsset>;
}

interface PetVisualSlotsModalProps {
  open: boolean;
  pet: PetVisualTarget | null;
  baseFormName?: string;
  onClose: () => void;
  onChanged: () => void;
}

function SpriteSheetPreview({
  url,
  frameCount,
  fps,
  size = 96,
}: {
  url: string;
  frameCount?: number | null;
  fps?: number | null;
  size?: number;
}) {
  const frames = frameCount && frameCount > 1 ? Math.min(32, Math.max(2, Math.floor(frameCount))) : 1;
  const effectiveFps = fps && fps > 0 ? fps : 3;
  const durationSec = frames / effectiveFps;

  if (frames <= 1) {
    return (
      // eslint-disable-next-line @next/next/no-img-element
      <img
        src={url}
        alt="Visual slot preview"
        style={{
          width: size,
          height: size,
          objectFit: 'contain',
          imageRendering: 'pixelated',
          borderRadius: 6,
        }}
      />
    );
  }

  return (
    <div style={{ display: 'inline-flex', flexDirection: 'column', alignItems: 'center', gap: 6 }}>
      <style>{`
        @keyframes ws-admin-sprite-play {
          from { background-position-x: 0%; }
          to { background-position-x: 100%; }
        }
      `}</style>
      <div
        aria-label="Animated sprite sheet preview"
        style={{
          width: size,
          height: size,
          backgroundImage: `url("${url}")`,
          backgroundRepeat: 'no-repeat',
          backgroundSize: `${frames * 100}% 100%`,
          imageRendering: 'pixelated',
          animation: `ws-admin-sprite-play ${durationSec.toFixed(2)}s steps(${frames}, jump-none) infinite`,
          borderRadius: 6,
        }}
      />
      <Text type="secondary" style={{ fontSize: 11 }}>
        Sprite Sheet: {frames} frames @ {effectiveFps} FPS
      </Text>
    </div>
  );
}

const SLOT_META: Record<
  PetVisualSlotName,
  {
    label: string;
    icon: React.ReactNode;
    helper: string;
    accept: string;
    optional: boolean;
  }
> = {
  Base: {
    label: 'Base Sprite',
    icon: <PictureOutlined />,
    helper: 'Primary full-body static sprite (32/48/64px). Synced automatically with Pet.ImageUrl as universal fallback.',
    accept: 'image/png,image/jpeg,image/webp',
    optional: false,
  },
  Avatar: {
    label: 'Close-Up Avatar',
    icon: <UserOutlined />,
    helper: 'Close-up square headshot portrait for HUD badges, compact cards, and dialogue corners. Falls back to Base if empty.',
    accept: 'image/png,image/jpeg,image/webp',
    optional: true,
  },
  IdleSprite: {
    label: 'Idle Sprite (Animated)',
    icon: <PlayCircleOutlined />,
    helper: 'Supports BOTH horizontal PNG sprite sheets (set Frame Count >= 2 and FPS) AND native animated GIF / WebP / APNG (leave Frame Count = 1).',
    accept: 'image/png,image/webp,image/gif',
    optional: true,
  },
};

export default function PetVisualSlotsModal({
  open,
  pet,
  baseFormName,
  onClose,
  onChanged,
}: PetVisualSlotsModalProps) {
  const { message } = App.useApp();
  const [activeSlot, setActiveSlot] = useState<PetVisualSlotName>('Avatar');
  const [assets, setAssets] = useState<Record<string, PetVisualSlotAsset>>({});
  const [loadedPetId, setLoadedPetId] = useState<number | null>(null);
  const [saving, setSaving] = useState(false);
  const [fileList, setFileList] = useState<UploadFile[]>([]);
  const [previewObjectUrl, setPreviewObjectUrl] = useState<string | null>(null);
  const [aiOpen, setAiOpen] = useState(false);
  const [form] = Form.useForm();

  const loading = Boolean(open && pet && loadedPetId !== pet.id);
  const watchedFrameCount = Form.useWatch('frameCount', form) as number | undefined;
  const watchedFps = Form.useWatch('fps', form) as number | undefined;
  const watchedImageUrl = Form.useWatch('imageUrl', form) as string | undefined;

  useEffect(() => {
    if (!open || !pet) return;
    let cancelled = false;

    authApi
      .get<Record<string, PetVisualSlotAsset>>(endpoints.petAssets(pet.id))
      .then(res => {
        if (!cancelled) setAssets(res.data ?? {});
      })
      .catch(() => {
        if (!cancelled) {
          setAssets(pet.visualAssets ?? {});
        }
      })
      .finally(() => {
        if (!cancelled) setLoadedPetId(pet.id);
      });

    return () => {
      cancelled = true;
    };
  }, [open, pet]);

  const currentSlotAsset = assets[activeSlot];

  useEffect(() => {
    if (!open) return;
    form.setFieldsValue({
      imageUrl: currentSlotAsset?.url ?? '',
      imageLicense: currentSlotAsset?.license ?? 'WORDSOUL_INTERNAL',
      imageAttribution: currentSlotAsset?.attribution ?? 'WordSoul',
      imageRightsCleared: currentSlotAsset?.rightsCleared ?? true,
      frameCount: currentSlotAsset?.frameCount ?? 1,
      frameWidth: currentSlotAsset?.frameWidth ?? undefined,
      frameHeight: currentSlotAsset?.frameHeight ?? undefined,
      fps: currentSlotAsset?.fps ?? 3,
      removeBackground: false,
    });
  }, [activeSlot, currentSlotAsset, open, form]);

  const handleSlotTabChange = (nextKey: string) => {
    setFileList([]);
    if (previewObjectUrl) {
      URL.revokeObjectURL(previewObjectUrl);
      setPreviewObjectUrl(null);
    }
    setActiveSlot(nextKey as PetVisualSlotName);
  };

  const activePreviewUrl = useMemo(() => {
    if (previewObjectUrl) return previewObjectUrl;
    if (watchedImageUrl && watchedImageUrl.trim()) return watchedImageUrl.trim();
    return currentSlotAsset?.url ?? '';
  }, [previewObjectUrl, watchedImageUrl, currentSlotAsset]);

  const handleFileChange = (nextList: UploadFile[]) => {
    setFileList(nextList);
    if (previewObjectUrl) {
      URL.revokeObjectURL(previewObjectUrl);
      setPreviewObjectUrl(null);
    }
    const raw = nextList[0]?.originFileObj;
    if (raw) {
      setPreviewObjectUrl(URL.createObjectURL(raw));
    }
  };

  const handleSaveSlot = async () => {
    if (!pet) return;
    try {
      await form.validateFields();
    } catch {
      return;
    }

    const values = form.getFieldsValue();
    const rawFile = fileList[0]?.originFileObj as File | undefined;
    const customUrl = (values.imageUrl as string | undefined)?.trim() ?? '';

    if (!rawFile && !customUrl) {
      message.warning('Upload an image file or provide an image URL first.');
      return;
    }

    if (!values.imageRightsCleared || !values.imageLicense?.trim() || !values.imageAttribution?.trim()) {
      message.error('License, Attribution, and Rights Cleared confirmation are required.');
      return;
    }

    const fd = new FormData();
    if (rawFile) {
      fd.append('ImageFile', rawFile);
      fd.append('RemoveBackground', String(Boolean(values.removeBackground)));
    } else {
      fd.append('ImageUrl', customUrl);
    }
    fd.append('ImageLicense', values.imageLicense.trim());
    fd.append('ImageAttribution', values.imageAttribution.trim());
    fd.append('ImageRightsCleared', String(Boolean(values.imageRightsCleared)));

    if (activeSlot === 'IdleSprite') {
      if (values.frameCount != null) fd.append('FrameCount', String(values.frameCount));
      if (values.frameWidth != null) fd.append('FrameWidth', String(values.frameWidth));
      if (values.frameHeight != null) fd.append('FrameHeight', String(values.frameHeight));
      if (values.fps != null) fd.append('Fps', String(values.fps));
    }

    setSaving(true);
    try {
      const { data } = await authApi.put<PetVisualSlotAsset>(
        endpoints.petAssetSlot(pet.id, activeSlot),
        fd,
        { headers: { 'Content-Type': 'multipart/form-data' } },
      );
      setAssets(prev => ({ ...prev, [activeSlot]: data }));
      setFileList([]);
      if (previewObjectUrl) {
        URL.revokeObjectURL(previewObjectUrl);
        setPreviewObjectUrl(null);
      }
      message.success(`Saved ${SLOT_META[activeSlot].label} (v${data.version})`);
      onChanged();
    } catch (err: unknown) {
      let errMsg = `Failed to save ${activeSlot} slot`;
      if (axios.isAxiosError(err)) {
        const d = err.response?.data as { message?: string; Message?: string; detail?: string } | undefined;
        errMsg = d?.detail ?? d?.message ?? d?.Message ?? errMsg;
      }
      message.error(errMsg);
    } finally {
      setSaving(false);
    }
  };

  const handleRemoveSlot = async () => {
    if (!pet || activeSlot === 'Base') return;
    setSaving(true);
    try {
      await authApi.delete(endpoints.petAssetSlot(pet.id, activeSlot));
      setAssets(prev => {
        const next = { ...prev };
        delete next[activeSlot];
        return next;
      });
      message.success(`Cleared ${SLOT_META[activeSlot].label}`);
      onChanged();
    } catch {
      message.error(`Failed to remove ${activeSlot} slot`);
    } finally {
      setSaving(false);
    }
  };

  const buildSlotAiPrompt = () => {
    if (!pet) return '';
    const baseInput = {
      name: pet.name,
      description: pet.description,
      type: pet.type,
      secondaryType: pet.secondaryType,
      rarity: pet.rarity,
      baseFormId: pet.baseFormId,
      baseFormName,
      nextEvolutionId: pet.nextEvolutionId,
      requiredLevel: pet.requiredLevel,
    };

    if (activeSlot === 'Avatar') {
      return buildSoulkinAvatarPrompt(baseInput);
    }
    return buildSoulkinImagePrompt(baseInput).prompt;
  };

  const getSlotReferenceHint = () => {
    if (!pet) return undefined;
    if (activeSlot === 'Avatar') {
      return `Close-up headshot portrait for ${pet.name}. Attach ${pet.name}'s Base sprite as a reference image to preserve eyes, colors, and silhouette.`;
    }
    if (activeSlot === 'IdleSprite') {
      return `Idle animation asset for ${pet.name}. For best 16-bit results, generate or craft a 2-frame horizontal sprite sheet (e.g. 64x32 for a 32x32 sprite) or an animated WebP/GIF.`;
    }
    return `Primary Base sprite for ${pet.name}.`;
  };

  const meta = SLOT_META[activeSlot];

  return (
    <>
      <Modal
        open={open}
        onCancel={onClose}
        title={
          pet ? (
            <Space>
              <span>Visual Asset Slots — {pet.name}</span>
              <Tag color={assets.Base ? 'green' : 'default'}>Base</Tag>
              <Tag color={assets.Avatar ? 'blue' : 'default'}>Avatar</Tag>
              <Tag color={assets.IdleSprite ? 'purple' : 'default'}>Idle</Tag>
            </Space>
          ) : (
            'Visual Asset Slots'
          )
        }
        width={680}
        footer={
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <div>
              {meta.optional && currentSlotAsset && (
                <Popconfirm
                  title={`Remove ${meta.label}?`}
                  description="UI will automatically fall back to the Base sprite."
                  okText="Remove"
                  okButtonProps={{ danger: true }}
                  onConfirm={handleRemoveSlot}
                >
                  <Button danger icon={<DeleteOutlined />} loading={saving}>
                    Remove Slot
                  </Button>
                </Popconfirm>
              )}
            </div>
            <Space>
              <Button onClick={onClose}>Close</Button>
              <Button type="primary" icon={<SaveOutlined />} loading={saving} onClick={handleSaveSlot}>
                Save {meta.label}
              </Button>
            </Space>
          </div>
        }
        destroyOnHidden
      >
        <Tabs
          activeKey={activeSlot}
          onChange={handleSlotTabChange}
          items={(['Base', 'Avatar', 'IdleSprite'] as PetVisualSlotName[]).map(slotKey => {
            const hasSlot = Boolean(assets[slotKey]);
            return {
              key: slotKey,
              label: (
                <Space size={6}>
                  {SLOT_META[slotKey].icon}
                  <span>{SLOT_META[slotKey].label}</span>
                  <Tag
                    color={hasSlot ? 'success' : 'default'}
                    style={{ marginInlineEnd: 0, fontSize: 10 }}
                  >
                    {hasSlot ? `v${assets[slotKey].version}` : 'Empty'}
                  </Tag>
                </Space>
              ),
            };
          })}
        />

        <Alert
          type="info"
          showIcon
          title={meta.helper}
          style={{ marginBottom: 14, fontSize: 12 }}
        />

        <Row gutter={16} align="top">
          <Col xs={24} sm={8}>
            <div
              style={{
                border: '1px solid var(--border)',
                borderRadius: 8,
                padding: 12,
                background: 'var(--bg-muted)',
                minHeight: 148,
                display: 'flex',
                flexDirection: 'column',
                alignItems: 'center',
                justifyContent: 'center',
                gap: 8,
              }}
            >
              {activePreviewUrl ? (
                <SpriteSheetPreview
                  url={activePreviewUrl}
                  frameCount={activeSlot === 'IdleSprite' ? watchedFrameCount : 1}
                  fps={activeSlot === 'IdleSprite' ? watchedFps : 3}
                />
              ) : (
                <Text type="secondary" style={{ fontSize: 12, textAlign: 'center' }}>
                  No asset configured for this slot yet.
                </Text>
              )}
              {currentSlotAsset?.contentType && (
                <Tag style={{ fontSize: 10, marginInlineEnd: 0 }}>{currentSlotAsset.contentType}</Tag>
              )}
            </div>
          </Col>

          <Col xs={24} sm={16}>
            <Form form={form} layout="vertical" disabled={loading}>
              <Form.Item label="Upload File or Generate with AI">
                <Space wrap>
                  <Upload
                    listType="text"
                    fileList={fileList}
                    maxCount={1}
                    beforeUpload={() => false}
                    onChange={({ fileList: fl }) => handleFileChange(fl)}
                    accept={meta.accept}
                  >
                    <Button icon={<UploadOutlined />}>Upload File</Button>
                  </Upload>
                  {activeSlot !== 'IdleSprite' && (
                    <Button icon={<ExperimentOutlined />} onClick={() => setAiOpen(true)}>
                      Generate with AI
                    </Button>
                  )}
                </Space>
                <div
                  style={{
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'space-between',
                    gap: 12,
                    marginTop: 8,
                    padding: '6px 10px',
                    borderRadius: 6,
                    background: 'var(--bg-muted)',
                    border: '1px solid var(--border)',
                  }}
                >
                  <div>
                    <div style={{ fontSize: 12, fontWeight: 500 }}>
                      Remove Background (Auto)
                    </div>
                    <div style={{ fontSize: 11, color: 'var(--text-muted)' }}>
                      Tách nền phẳng đơn sắc cho ảnh upload trước khi lưu (giữ nguyên frame nếu là GIF/WebP động).
                    </div>
                  </div>
                  <Form.Item name="removeBackground" valuePropName="checked" noStyle>
                    <Switch size="small" />
                  </Form.Item>
                </div>
              </Form.Item>

              <Form.Item name="imageUrl" label="Or Asset URL">
                <Input placeholder="https://... or /assets/..." />
              </Form.Item>

              {activeSlot === 'IdleSprite' && (
                <>
                  <Divider plain style={{ margin: '8px 0 12px', fontSize: 11 }}>
                    Animation Metadata (Sprite Sheet vs. GIF/WebP)
                  </Divider>
                  <Row gutter={8}>
                    <Col span={6}>
                      <Form.Item name="frameCount" label="Frames" tooltip="Set 1 for GIF/WebP/APNG; set 2-32 for horizontal PNG sprite sheet">
                        <InputNumber min={1} max={32} style={{ width: '100%' }} />
                      </Form.Item>
                    </Col>
                    <Col span={6}>
                      <Form.Item name="fps" label="FPS">
                        <InputNumber min={0.5} max={60} step={0.5} style={{ width: '100%' }} />
                      </Form.Item>
                    </Col>
                    <Col span={6}>
                      <Form.Item name="frameWidth" label="Frame W (px)">
                        <InputNumber min={8} max={1024} style={{ width: '100%' }} placeholder="32" />
                      </Form.Item>
                    </Col>
                    <Col span={6}>
                      <Form.Item name="frameHeight" label="Frame H (px)">
                        <InputNumber min={8} max={1024} style={{ width: '100%' }} placeholder="32" />
                      </Form.Item>
                    </Col>
                  </Row>
                </>
              )}

              <Row gutter={8}>
                <Col span={10}>
                  <Form.Item name="imageLicense" label="License" rules={[{ required: true }]}>
                    <Input maxLength={100} />
                  </Form.Item>
                </Col>
                <Col span={10}>
                  <Form.Item name="imageAttribution" label="Attribution" rules={[{ required: true }]}>
                    <Input maxLength={300} />
                  </Form.Item>
                </Col>
                <Col span={4}>
                  <Form.Item name="imageRightsCleared" label="Rights OK" valuePropName="checked">
                    <Switch />
                  </Form.Item>
                </Col>
              </Row>
            </Form>
          </Col>
        </Row>
      </Modal>

      <AiImageGeneratorModal
        open={aiOpen}
        onClose={() => setAiOpen(false)}
        defaultPrompt={aiOpen && open ? buildSlotAiPrompt() : undefined}
        defaultAspectRatio="1:1"
        referenceHint={aiOpen && open ? getSlotReferenceHint() : undefined}
        onUseFile={(file, previewDataUrl) => {
          setFileList([
            {
              uid: `ai-${Date.now()}`,
              name: file.name,
              status: 'done',
              url: previewDataUrl,
              originFileObj: file as UploadFile['originFileObj'],
            },
          ]);
          setPreviewObjectUrl(previewDataUrl);
          form.setFieldsValue({
            imageLicense: 'WORDSOUL_AI_NANO_BANANA_2_1',
            imageAttribution: 'Google Gemini Nano Banana 2.1 (Admin Studio)',
            imageRightsCleared: true,
          });
        }}
      />
    </>
  );
}

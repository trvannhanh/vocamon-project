'use client';

import React, { useState } from 'react';
import {
  Alert, App, Button, Col, Form, Input, Modal, Row, Select, Space, Tag, Typography, Upload,
} from 'antd';
import type { UploadFile } from 'antd';
import { CheckOutlined, ExperimentOutlined, UploadOutlined } from '@ant-design/icons';
import { authApi, endpoints } from '@/services/api';
import {
  base64ToFile,
  extractAiStudioError,
  fileToBase64Reference,
  formatMicroUsd,
} from '@/utils/aiStudio';

const { Text } = Typography;

export interface AiImageGeneratorModalProps {
  open: boolean;
  onClose: () => void;
  defaultPrompt?: string;
  defaultAspectRatio?: '1:1' | '16:9' | '9:16' | '4:3' | '3:4';
  referenceHint?: string;
  onUseFile: (file: File, previewDataUrl: string) => void;
}

const STYLE_PRESETS = [
  {
    label: '16-bit Pixel RPG Sprite',
    suffix: '16-bit pixel art game sprite, crisp edges, clean solid light background, centered full body, vibrant palette',
  },
  {
    label: 'Grimoire Storybook Illustration',
    suffix: 'whimsical medieval fantasy grimoire watercolor illustration, rich detail, warm ink outlines, centered composition',
  },
  {
    label: 'Clean Vocabulary Flashcard',
    suffix: 'clear educational illustration for English vocabulary flashcard, friendly modern vector style, unmistakable visual concept, no text',
  },
];

interface GenerateImageResponse {
  modelVersion: string;
  status: string;
  mimeType?: string;
  base64Data?: string;
  estimatedCostMicroUsd: number;
}

function AiImageGeneratorBody({
  onClose,
  defaultPrompt = '',
  defaultAspectRatio = '1:1',
  referenceHint,
  onUseFile,
}: Omit<AiImageGeneratorModalProps, 'open'>) {
  const { message } = App.useApp();
  const [prompt, setPrompt] = useState(defaultPrompt);
  const [aspectRatio, setAspectRatio] = useState<string>(defaultAspectRatio);
  const [imageSize, setImageSize] = useState<string>('1K');
  const [refFiles, setRefFiles] = useState<UploadFile[]>([]);
  const [generating, setGenerating] = useState(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);
  const [generated, setGenerated] = useState<{
    dataUrl: string;
    base64: string;
    mimeType: string;
    costMicroUsd: number;
    modelVersion: string;
  } | null>(null);

  const handleGenerate = async () => {
    if (!prompt.trim()) {
      message.warning('Please enter an image prompt.');
      return;
    }

    setGenerating(true);
    setErrorMsg(null);
    try {
      const refs = await Promise.all(
        refFiles
          .filter(f => Boolean(f.originFileObj))
          .slice(0, 14)
          .map(f => fileToBase64Reference(f.originFileObj as File)),
      );

      const { data } = await authApi.post<GenerateImageResponse>(endpoints.aiStudioGenerateImage, {
        prompt: prompt.trim(),
        aspectRatio,
        imageSize,
        referenceImages: refs.length > 0 ? refs : null,
        uploadToCloud: false,
      });

      if (!data.base64Data) {
        setErrorMsg('Provider returned an empty image payload.');
        return;
      }

      const mimeType = data.mimeType || 'image/png';
      setGenerated({
        dataUrl: `data:${mimeType};base64,${data.base64Data}`,
        base64: data.base64Data,
        mimeType,
        costMicroUsd: data.estimatedCostMicroUsd,
        modelVersion: data.modelVersion,
      });
    } catch (err) {
      setErrorMsg(extractAiStudioError(err, 'Failed to generate image with Nano Banana 2.1.'));
    } finally {
      setGenerating(false);
    }
  };

  const handleApply = () => {
    if (!generated) return;
    const ext = generated.mimeType.includes('jpeg') ? 'jpg' : 'png';
    const file = base64ToFile(generated.base64, `ai-nano-banana-${Date.now()}.${ext}`, generated.mimeType);
    onUseFile(file, generated.dataUrl);
    onClose();
  };

  return (
    <Form layout="vertical" style={{ marginTop: 12 }}>
      <Form.Item label="Prompt" required>
        <Input.TextArea
          rows={3}
          value={prompt}
          onChange={e => setPrompt(e.target.value)}
          maxLength={2000}
          showCount
          placeholder="Describe the pet sprite, evolution stage, or vocabulary illustration..."
        />
        <Space wrap style={{ marginTop: 8 }}>
          <Text type="secondary" style={{ fontSize: 12 }}>Style presets:</Text>
          {STYLE_PRESETS.map(preset => (
            <Button
              key={preset.label}
              size="small"
              onClick={() =>
                setPrompt(prev =>
                  prev.trim() ? `${prev.trim().replace(/[,.]+$/, '')}, ${preset.suffix}` : preset.suffix,
                )
              }
            >
              + {preset.label}
            </Button>
          ))}
        </Space>
      </Form.Item>

      <Row gutter={12}>
        <Col span={12}>
          <Form.Item label="Aspect Ratio">
            <Select
              value={aspectRatio}
              onChange={setAspectRatio}
              options={[
                { value: '1:1', label: '1:1 (Square — Pet / Icon)' },
                { value: '16:9', label: '16:9 (Landscape — Vocab / Banner)' },
                { value: '4:3', label: '4:3 (Classic Card)' },
                { value: '3:4', label: '3:4 (Portrait)' },
              ]}
            />
          </Form.Item>
        </Col>
        <Col span={12}>
          <Form.Item label="Resolution">
            <Select
              value={imageSize}
              onChange={setImageSize}
              options={[
                { value: '1K', label: '1K (Recommended — ~$0.0336)' },
                { value: '2K', label: '2K (High detail)' },
                { value: '4K', label: '4K (Ultra)' },
              ]}
            />
          </Form.Item>
        </Col>
      </Row>

      <Form.Item
        label="Reference Images (Optional — Character Consistency)"
        extra={referenceHint ?? 'Upload up to 14 reference images (e.g. Base Form pet) to preserve character identity.'}
      >
        <Upload
          listType="picture"
          fileList={refFiles}
          multiple
          maxCount={14}
          beforeUpload={() => false}
          onChange={({ fileList }) => setRefFiles(fileList)}
          accept="image/png,image/jpeg,image/webp"
        >
          <Button icon={<UploadOutlined />}>Attach Reference Image(s)</Button>
        </Upload>
      </Form.Item>

      {errorMsg && (
        <Alert type="error" showIcon message={errorMsg} style={{ marginBottom: 12 }} />
      )}

      {generated && (
        <div
          style={{
            border: '1px solid var(--border-color, #d9d9d9)',
            borderRadius: 8,
            padding: 12,
            textAlign: 'center',
            background: 'var(--bg-muted, #fafafa)',
            marginBottom: 12,
          }}
        >
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img
            src={generated.dataUrl}
            alt="AI Generated Preview"
            style={{ maxWidth: '100%', maxHeight: 280, borderRadius: 6, objectFit: 'contain' }}
          />
          <div style={{ marginTop: 8 }}>
            <Space>
              <Tag color="green">{generated.modelVersion}</Tag>
              <Tag>Est. cost: {formatMicroUsd(generated.costMicroUsd)}</Tag>
            </Space>
          </div>
        </div>
      )}

      <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8, marginTop: 8 }}>
        <Button onClick={onClose}>Close</Button>
        <Button
          type={generated ? 'default' : 'primary'}
          icon={<ExperimentOutlined />}
          loading={generating}
          onClick={handleGenerate}
        >
          {generated ? 'Regenerate' : 'Generate Preview'}
        </Button>
        {generated && (
          <Button type="primary" icon={<CheckOutlined />} onClick={handleApply}>
            Use This Image
          </Button>
        )}
      </div>
    </Form>
  );
}

export default function AiImageGeneratorModal({
  open,
  onClose,
  defaultPrompt,
  defaultAspectRatio,
  referenceHint,
  onUseFile,
}: AiImageGeneratorModalProps) {
  return (
    <Modal
      open={open}
      onCancel={onClose}
      footer={null}
      title={
        <Space>
          <ExperimentOutlined />
          <span>Generate Image — Nano Banana 2.1</span>
          <Tag color="blue">~$0.0336 / 1K</Tag>
        </Space>
      }
      width={680}
      destroyOnHidden
    >
      {open && (
        <AiImageGeneratorBody
          onClose={onClose}
          defaultPrompt={defaultPrompt}
          defaultAspectRatio={defaultAspectRatio}
          referenceHint={referenceHint}
          onUseFile={onUseFile}
        />
      )}
    </Modal>
  );
}

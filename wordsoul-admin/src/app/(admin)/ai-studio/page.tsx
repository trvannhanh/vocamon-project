'use client';

import React, { useCallback, useEffect, useState } from 'react';
import {
  Alert, App, Button, Card, Col, Descriptions, Form, Input, Progress,
  Row, Select, Space, Switch, Tabs, Tag, Typography, Upload,
} from 'antd';
import type { UploadFile } from 'antd';
import {
  CopyOutlined, CustomerServiceOutlined, DownloadOutlined,
  ExperimentOutlined, MessageOutlined, PictureOutlined, ReloadOutlined, UploadOutlined,
} from '@ant-design/icons';
import { authApi, endpoints } from '@/services/api';
import {
  base64ToUint8Array,
  extractAiStudioError,
  fileToBase64Reference,
  formatMicroUsd,
} from '@/utils/aiStudio';

const { Text, Paragraph } = Typography;

interface AiMetricsSummary {
  estimatedCostMicroUsd: number;
  monthlyBudgetMicroUsd: number;
  budgetUtilizationPercent: number;
  totalTokensConsumed: number;
  totalGenerationOperations: number;
  pricingVersion: string;
  alertCodes: string[];
}

interface ImageGenResult {
  modelVersion: string;
  status: string;
  mimeType?: string;
  hostedUrl?: string;
  publicId?: string;
  base64Data?: string;
  estimatedCostMicroUsd: number;
}

interface MusicGenResult {
  modelVersion: string;
  status: string;
  mimeType?: string;
  lyricsText?: string;
  hostedUrl?: string;
  publicId?: string;
  base64Data?: string;
  estimatedCostMicroUsd: number;
}

interface SentenceEvalResult {
  modelVersion: string;
  status: string;
  usedTargetWordCorrectly: boolean;
  grammarScore: number;
  naturalnessScore: number;
  correctedSentence?: string;
  vietnameseFeedback?: string;
  tip?: string;
  generationCostTokens: number;
}

interface ConfusionExplainResult {
  modelVersion: string;
  status: string;
  coreDifferenceVi?: string;
  targetWordExample?: string;
  confusedWordExample?: string;
  memoryTipVi?: string;
  generationCostTokens: number;
  cacheHit: boolean;
}

const IMAGE_PRESETS = [
  {
    label: 'Pet Stage 1 (Pixel)',
    prompt: 'Cute elemental spark fox creature, stage 1 baby form, 16-bit pixel art RPG sprite, crisp silhouette, clean light background',
    ratio: '1:1',
  },
  {
    label: 'Pet Evolution (Use Ref)',
    prompt: 'Evolve the creature from the reference image into stage 2 warrior form with glowing elemental aura, keep same face and colors, 16-bit pixel art sprite',
    ratio: '1:1',
  },
  {
    label: 'Vocab Idiom Illustration',
    prompt: 'Clear storybook editorial illustration showing the concept of "break the ice" at a cozy friendly gathering, warm lighting, no text',
    ratio: '16:9',
  },
];

const MUSIC_PRESETS = [
  {
    label: 'Learning Lo-Fi Study',
    prompt: 'Calm instrumental lo-fi acoustic study background music, warm Rhodes piano, soft vinyl texture, gentle tempo 80 BPM, no vocals, seamless focus vibe',
  },
  {
    label: 'PvE Gym Battle',
    prompt: 'Energetic 16-bit RPG chiptune blended with orchestral strings battle theme, upbeat heroic melody, driving percussion, instrumental only',
  },
  {
    label: 'PvP Boss Arena',
    prompt: 'Intense fantasy arena duel soundtrack, dramatic brass and fast synth arpeggios, cinematic climax, instrumental only',
  },
  {
    label: 'Victory Fanfare',
    prompt: 'Short triumphant fantasy RPG victory jingle with bright brass fanfare and sparkling chimes, uplifting ending',
  },
];

function triggerDownload(url: string, filename: string) {
  const link = document.createElement('a');
  link.href = url;
  link.download = filename;
  link.click();
}

export default function AiStudioPage() {
  const { message } = App.useApp();

  // Budget metrics
  const [metrics, setMetrics] = useState<AiMetricsSummary | null>(null);
  const [metricsLoading, setMetricsLoading] = useState(false);

  // Image Studio state
  const [imgPrompt, setImgPrompt] = useState('');
  const [imgRatio, setImgRatio] = useState('1:1');
  const [imgSize, setImgSize] = useState('1K');
  const [imgUploadCloud, setImgUploadCloud] = useState(false);
  const [imgFolder, setImgFolder] = useState('wordsoul/ai-generated');
  const [imgRefs, setImgRefs] = useState<UploadFile[]>([]);
  const [imgLoading, setImgLoading] = useState(false);
  const [imgError, setImgError] = useState<string | null>(null);
  const [imgResult, setImgResult] = useState<(ImageGenResult & { previewUrl: string }) | null>(null);

  // Music Studio state
  const [musicPrompt, setMusicPrompt] = useState('');
  const [useClipPreview, setUseClipPreview] = useState(true);
  const [musicUploadCloud, setMusicUploadCloud] = useState(false);
  const [musicFolder, setMusicFolder] = useState('wordsoul/ai-music');
  const [musicLoading, setMusicLoading] = useState(false);
  const [musicError, setMusicError] = useState<string | null>(null);
  const [musicResult, setMusicResult] = useState<(MusicGenResult & { audioSrc: string }) | null>(null);

  // Language Coach state
  const [evalTargetWord, setEvalTargetWord] = useState('resilience');
  const [evalCefr, setEvalCefr] = useState('B2');
  const [evalPos, setEvalPos] = useState('noun');
  const [evalSentence, setEvalSentence] = useState('');
  const [evalLoading, setEvalLoading] = useState(false);
  const [evalError, setEvalError] = useState<string | null>(null);
  const [evalResult, setEvalResult] = useState<SentenceEvalResult | null>(null);

  const [confTarget, setConfTarget] = useState('affect');
  const [confOther, setConfOther] = useState('effect');
  const [confContext, setConfContext] = useState('');
  const [confLoading, setConfLoading] = useState(false);
  const [confError, setConfError] = useState<string | null>(null);
  const [confResult, setConfResult] = useState<ConfusionExplainResult | null>(null);

  const loadMetrics = useCallback(async () => {
    setMetricsLoading(true);
    try {
      const { data } = await authApi.get<AiMetricsSummary>(endpoints.aiContentMetrics);
      setMetrics(data);
    } catch {
      // Non-fatal if metrics temporarily unavailable
    } finally {
      setMetricsLoading(false);
    }
  }, []);

  useEffect(() => {
    let cancelled = false;
    authApi
      .get<AiMetricsSummary>(endpoints.aiContentMetrics)
      .then(({ data }) => {
        if (!cancelled) setMetrics(data);
      })
      .catch(() => {
        // Non-fatal if metrics temporarily unavailable
      });
    return () => {
      cancelled = true;
    };
  }, []);

  const copyText = async (value: string, label = 'URL') => {
    await navigator.clipboard.writeText(value);
    message.success(`${label} copied to clipboard`);
  };

  // ── Image Generation ───────────────────────────────────────────────────────
  const handleGenerateImage = async () => {
    if (!imgPrompt.trim()) {
      message.warning('Enter an image prompt first.');
      return;
    }
    setImgLoading(true);
    setImgError(null);
    try {
      const refs = await Promise.all(
        imgRefs
          .filter(f => Boolean(f.originFileObj))
          .slice(0, 14)
          .map(f => fileToBase64Reference(f.originFileObj as File)),
      );
      const { data } = await authApi.post<ImageGenResult>(endpoints.aiStudioGenerateImage, {
        prompt: imgPrompt.trim(),
        aspectRatio: imgRatio,
        imageSize: imgSize,
        referenceImages: refs.length > 0 ? refs : null,
        uploadToCloud: imgUploadCloud,
        folder: imgFolder,
      });

      const previewUrl = data.hostedUrl
        ? data.hostedUrl
        : `data:${data.mimeType || 'image/png'};base64,${data.base64Data}`;
      setImgResult({ ...data, previewUrl });
      await loadMetrics();
    } catch (err) {
      setImgError(extractAiStudioError(err, 'Image generation failed.'));
    } finally {
      setImgLoading(false);
    }
  };

  // ── Music Generation ───────────────────────────────────────────────────────
  const handleGenerateMusic = async () => {
    if (!musicPrompt.trim()) {
      message.warning('Enter a music prompt first.');
      return;
    }
    setMusicLoading(true);
    setMusicError(null);
    try {
      const { data } = await authApi.post<MusicGenResult>(endpoints.aiStudioGenerateMusic, {
        prompt: musicPrompt.trim(),
        useClipPreview,
        uploadToCloud: musicUploadCloud,
        folder: musicFolder,
      });

      let audioSrc = data.hostedUrl ?? '';
      if (!audioSrc && data.base64Data) {
        const bytes = base64ToUint8Array(data.base64Data);
        const blob = new Blob([bytes], { type: data.mimeType || 'audio/mp3' });
        audioSrc = URL.createObjectURL(blob);
      }
      setMusicResult({ ...data, audioSrc });
      await loadMetrics();
    } catch (err) {
      setMusicError(extractAiStudioError(err, 'Music generation failed.'));
    } finally {
      setMusicLoading(false);
    }
  };

  // ── Language Coach: Evaluate Sentence ──────────────────────────────────────
  const handleEvaluateSentence = async () => {
    if (!evalTargetWord.trim() || !evalSentence.trim()) {
      message.warning('Enter both target word and learner sentence.');
      return;
    }
    setEvalLoading(true);
    setEvalError(null);
    try {
      const { data } = await authApi.post<SentenceEvalResult>(endpoints.aiStudioEvaluateSentence, {
        targetWord: evalTargetWord.trim(),
        learnerSentence: evalSentence.trim(),
        targetCefrLevel: evalCefr,
        partOfSpeech: evalPos,
      });
      setEvalResult(data);
      await loadMetrics();
    } catch (err) {
      setEvalError(extractAiStudioError(err, 'Sentence evaluation failed.'));
    } finally {
      setEvalLoading(false);
    }
  };

  // ── Language Coach: Explain Confusion ──────────────────────────────────────
  const handleExplainConfusion = async () => {
    if (!confTarget.trim() || !confOther.trim()) {
      message.warning('Enter both words to compare.');
      return;
    }
    setConfLoading(true);
    setConfError(null);
    try {
      const { data } = await authApi.post<ConfusionExplainResult>(endpoints.aiStudioExplainConfusion, {
        targetWord: confTarget.trim(),
        confusedWithWord: confOther.trim(),
        contextSentence: confContext.trim() || null,
      });
      setConfResult(data);
      await loadMetrics();
    } catch (err) {
      setConfError(extractAiStudioError(err, 'Confusion explanation failed.'));
    } finally {
      setConfLoading(false);
    }
  };

  const budgetPercent = metrics ? Math.min(100, Number(metrics.budgetUtilizationPercent)) : 0;

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">AI Pro Studio</h1>
          <p className="page-subtitle">
            Generate Pet &amp; Vocabulary art (Nano Banana 2.1), game BGM (Lyria 3.5), and test Language Coach (Gemini 4 Neon) under your $10/month AI Pro cap.
          </p>
        </div>
        <Button icon={<ReloadOutlined />} loading={metricsLoading} onClick={loadMetrics}>
          Refresh Budget
        </Button>
      </div>

      {/* Monthly AI Pro Budget Meter */}
      <Card size="small" style={{ marginBottom: 16 }}>
        <Row gutter={16} align="middle">
          <Col xs={24} md={10}>
            <Space orientation="vertical" size={2} style={{ width: '100%' }}>
              <Space>
                <Text strong>Monthly AI Credit Usage</Text>
                {metrics && <Tag color="blue">{metrics.pricingVersion}</Tag>}
              </Space>
              <Progress
                percent={budgetPercent}
                status={budgetPercent >= 100 ? 'exception' : budgetPercent >= 80 ? 'active' : 'normal'}
                size="small"
              />
            </Space>
          </Col>
          <Col xs={12} md={5}>
            <Text type="secondary" style={{ fontSize: 12 }}>Spent / Safe Cap</Text>
            <div style={{ fontWeight: 600 }}>
              {metrics
                ? `${formatMicroUsd(metrics.estimatedCostMicroUsd)} / ${formatMicroUsd(metrics.monthlyBudgetMicroUsd)}`
                : '—'}
            </div>
          </Col>
          <Col xs={12} md={4}>
            <Text type="secondary" style={{ fontSize: 12 }}>Operations</Text>
            <div style={{ fontWeight: 600 }}>{metrics?.totalGenerationOperations ?? '—'}</div>
          </Col>
          <Col xs={24} md={5}>
            <Text type="secondary" style={{ fontSize: 12 }}>Tokens Consumed</Text>
            <div style={{ fontWeight: 600 }}>{metrics?.totalTokensConsumed?.toLocaleString() ?? '—'}</div>
          </Col>
        </Row>
        {metrics?.alertCodes?.includes('AI_MONTHLY_BUDGET_EXCEEDED') && (
          <Alert
            type="error"
            showIcon
            style={{ marginTop: 10 }}
            message="Monthly AI budget exhausted. Live generation is paused until next month."
          />
        )}
        {metrics?.alertCodes?.includes('AI_BUDGET_WARNING_80') && !metrics.alertCodes.includes('AI_MONTHLY_BUDGET_EXCEEDED') && (
          <Alert
            type="warning"
            showIcon
            style={{ marginTop: 10 }}
            message="Monthly AI usage crossed 80% of the configured budget cap."
          />
        )}
      </Card>

      <Tabs
        defaultActiveKey="image"
        items={[
          {
            key: 'image',
            label: (
              <Space>
                <PictureOutlined />
                <span>Image Studio (Nano Banana 2.1)</span>
              </Space>
            ),
            children: (
              <Row gutter={16}>
                <Col xs={24} lg={13}>
                  <Card title="Prompt & Settings" size="small">
                    <Form layout="vertical">
                      <Form.Item label="Quick Presets">
                        <Space wrap>
                          {IMAGE_PRESETS.map(p => (
                            <Button
                              key={p.label}
                              size="small"
                              onClick={() => {
                                setImgPrompt(p.prompt);
                                setImgRatio(p.ratio);
                              }}
                            >
                              {p.label}
                            </Button>
                          ))}
                        </Space>
                      </Form.Item>
                      <Form.Item label="Image Prompt" required>
                        <Input.TextArea
                          rows={4}
                          value={imgPrompt}
                          onChange={e => setImgPrompt(e.target.value)}
                          maxLength={2000}
                          showCount
                          placeholder="Describe the Pet sprite, Gym Leader, or Vocabulary illustration..."
                        />
                      </Form.Item>
                      <Row gutter={12}>
                        <Col span={12}>
                          <Form.Item label="Aspect Ratio">
                            <Select
                              value={imgRatio}
                              onChange={setImgRatio}
                              options={[
                                { value: '1:1', label: '1:1 (Pet / Icon)' },
                                { value: '16:9', label: '16:9 (Vocabulary / Scene)' },
                                { value: '4:3', label: '4:3 (Card)' },
                                { value: '3:4', label: '3:4 (Portrait)' },
                              ]}
                            />
                          </Form.Item>
                        </Col>
                        <Col span={12}>
                          <Form.Item label="Resolution">
                            <Select
                              value={imgSize}
                              onChange={setImgSize}
                              options={[
                                { value: '1K', label: '1K (~$0.0336)' },
                                { value: '2K', label: '2K' },
                                { value: '4K', label: '4K' },
                              ]}
                            />
                          </Form.Item>
                        </Col>
                      </Row>
                      <Row gutter={12} align="middle">
                        <Col span={10}>
                          <Form.Item label="Upload to Cloudinary" style={{ marginBottom: 12 }}>
                            <Switch checked={imgUploadCloud} onChange={setImgUploadCloud} />
                          </Form.Item>
                        </Col>
                        <Col span={14}>
                          <Form.Item label="Cloudinary Folder" style={{ marginBottom: 12 }}>
                            <Select
                              disabled={!imgUploadCloud}
                              value={imgFolder}
                              onChange={setImgFolder}
                              options={[
                                { value: 'wordsoul/pets', label: 'wordsoul/pets' },
                                { value: 'wordsoul/vocabularies', label: 'wordsoul/vocabularies' },
                                { value: 'wordsoul/gyms', label: 'wordsoul/gyms' },
                                { value: 'wordsoul/ai-generated', label: 'wordsoul/ai-generated' },
                              ]}
                            />
                          </Form.Item>
                        </Col>
                      </Row>
                      <Form.Item label="Reference Images (max 14 — for Pet Evolution consistency)">
                        <Upload
                          listType="picture"
                          fileList={imgRefs}
                          multiple
                          maxCount={14}
                          beforeUpload={() => false}
                          onChange={({ fileList }) => setImgRefs(fileList)}
                          accept="image/png,image/jpeg,image/webp"
                        >
                          <Button icon={<UploadOutlined />}>Attach Reference(s)</Button>
                        </Upload>
                      </Form.Item>
                      <Button
                        type="primary"
                        icon={<ExperimentOutlined />}
                        loading={imgLoading}
                        onClick={handleGenerateImage}
                      >
                        Generate Image
                      </Button>
                    </Form>
                  </Card>
                </Col>
                <Col xs={24} lg={11}>
                  <Card title="Output Preview" size="small">
                    {imgError && <Alert type="error" showIcon message={imgError} style={{ marginBottom: 12 }} />}
                    {imgResult ? (
                      <Space orientation="vertical" style={{ width: '100%' }}>
                        <div style={{ textAlign: 'center', padding: 8, background: 'var(--bg-muted, #fafafa)', borderRadius: 8 }}>
                          <img
                            src={imgResult.previewUrl}
                            alt="Generated Asset"
                            style={{ maxWidth: '100%', maxHeight: 340, borderRadius: 6, objectFit: 'contain' }}
                          />
                        </div>
                        <Space wrap>
                          <Tag color="green">{imgResult.modelVersion}</Tag>
                          <Tag>Est. cost: {formatMicroUsd(imgResult.estimatedCostMicroUsd)}</Tag>
                        </Space>
                        {imgResult.hostedUrl && (
                          <Input
                            readOnly
                            value={imgResult.hostedUrl}
                            addonAfter={
                              <CopyOutlined
                                style={{ cursor: 'pointer' }}
                                onClick={() => copyText(imgResult.hostedUrl!, 'Cloudinary URL')}
                              />
                            }
                          />
                        )}
                        <Button
                          icon={<DownloadOutlined />}
                          onClick={() => triggerDownload(imgResult.previewUrl, `wordsoul-ai-${Date.now()}.png`)}
                        >
                          Download PNG
                        </Button>
                      </Space>
                    ) : (
                      <Text type="secondary">Generated image preview and Cloudinary URL will appear here.</Text>
                    )}
                  </Card>
                </Col>
              </Row>
            ),
          },
          {
            key: 'music',
            label: (
              <Space>
                <CustomerServiceOutlined />
                <span>Music &amp; BGM Studio (Lyria 3.5)</span>
              </Space>
            ),
            children: (
              <Row gutter={16}>
                <Col xs={24} lg={13}>
                  <Card title="Track Prompt & Settings" size="small">
                    <Form layout="vertical">
                      <Form.Item label="WordSoul BGM Presets">
                        <Space wrap>
                          {MUSIC_PRESETS.map(p => (
                            <Button key={p.label} size="small" onClick={() => setMusicPrompt(p.prompt)}>
                              {p.label}
                            </Button>
                          ))}
                        </Space>
                      </Form.Item>
                      <Form.Item label="Music Prompt" required>
                        <Input.TextArea
                          rows={4}
                          value={musicPrompt}
                          onChange={e => setMusicPrompt(e.target.value)}
                          maxLength={2000}
                          showCount
                          placeholder="Describe genre, instruments, mood, tempo, instrumental vs vocals..."
                        />
                      </Form.Item>
                      <Row gutter={12}>
                        <Col span={8}>
                          <Form.Item label="30s Clip Mode" extra="lyria-3-clip-preview">
                            <Switch checked={useClipPreview} onChange={setUseClipPreview} />
                          </Form.Item>
                        </Col>
                        <Col span={8}>
                          <Form.Item label="Upload MP3 to Cloud">
                            <Switch checked={musicUploadCloud} onChange={setMusicUploadCloud} />
                          </Form.Item>
                        </Col>
                        <Col span={8}>
                          <Form.Item label="Folder">
                            <Input
                              disabled={!musicUploadCloud}
                              value={musicFolder}
                              onChange={e => setMusicFolder(e.target.value)}
                            />
                          </Form.Item>
                        </Col>
                      </Row>
                      <Button
                        type="primary"
                        icon={<CustomerServiceOutlined />}
                        loading={musicLoading}
                        onClick={handleGenerateMusic}
                      >
                        Generate Music Track ($0.08)
                      </Button>
                    </Form>
                  </Card>
                </Col>
                <Col xs={24} lg={11}>
                  <Card title="Audio Player & Lyrics" size="small">
                    {musicError && <Alert type="error" showIcon message={musicError} style={{ marginBottom: 12 }} />}
                    {musicResult ? (
                      <Space orientation="vertical" style={{ width: '100%' }}>
                        <audio controls src={musicResult.audioSrc} style={{ width: '100%' }} />
                        <Space wrap>
                          <Tag color="purple">{musicResult.modelVersion}</Tag>
                          <Tag>{musicResult.mimeType}</Tag>
                          <Tag>Cost: {formatMicroUsd(musicResult.estimatedCostMicroUsd)}</Tag>
                        </Space>
                        {musicResult.hostedUrl && (
                          <Input
                            readOnly
                            value={musicResult.hostedUrl}
                            addonAfter={
                              <CopyOutlined
                                style={{ cursor: 'pointer' }}
                                onClick={() => copyText(musicResult.hostedUrl!, 'Audio URL')}
                              />
                            }
                          />
                        )}
                        {musicResult.lyricsText && (
                          <Card size="small" title="Generated Lyrics / Structure">
                            <Paragraph style={{ whiteSpace: 'pre-wrap', marginBottom: 0 }}>
                              {musicResult.lyricsText}
                            </Paragraph>
                          </Card>
                        )}
                        <Button
                          icon={<DownloadOutlined />}
                          onClick={() => triggerDownload(musicResult.audioSrc, `wordsoul-bgm-${Date.now()}.mp3`)}
                        >
                          Download MP3
                        </Button>
                      </Space>
                    ) : (
                      <Text type="secondary">Generated 44.1 kHz MP3 player and Cloudinary URL will appear here.</Text>
                    )}
                  </Card>
                </Col>
              </Row>
            ),
          },
          {
            key: 'coach',
            label: (
              <Space>
                <MessageOutlined />
                <span>Language Coach (Gemini 4 Neon)</span>
              </Space>
            ),
            children: (
              <Row gutter={16}>
                <Col xs={24} lg={12}>
                  <Card title="Evaluate Learner Sentence" size="small">
                    <Form layout="vertical">
                      <Row gutter={8}>
                        <Col span={10}>
                          <Form.Item label="Target Word" required>
                            <Input value={evalTargetWord} onChange={e => setEvalTargetWord(e.target.value)} />
                          </Form.Item>
                        </Col>
                        <Col span={7}>
                          <Form.Item label="CEFR">
                            <Select
                              value={evalCefr}
                              onChange={setEvalCefr}
                              options={['A1', 'A2', 'B1', 'B2', 'C1', 'C2'].map(v => ({ value: v, label: v }))}
                            />
                          </Form.Item>
                        </Col>
                        <Col span={7}>
                          <Form.Item label="POS">
                            <Input value={evalPos} onChange={e => setEvalPos(e.target.value)} />
                          </Form.Item>
                        </Col>
                      </Row>
                      <Form.Item label="Learner Sentence" required>
                        <Input.TextArea
                          rows={2}
                          value={evalSentence}
                          onChange={e => setEvalSentence(e.target.value)}
                          maxLength={400}
                          placeholder="e.g. Her resilience help her recover after the failure."
                        />
                      </Form.Item>
                      <Button type="primary" loading={evalLoading} onClick={handleEvaluateSentence}>
                        Evaluate Sentence
                      </Button>
                    </Form>
                    {evalError && <Alert type="error" showIcon message={evalError} style={{ marginTop: 12 }} />}
                    {evalResult && (
                      <div style={{ marginTop: 14 }}>
                        <Space style={{ marginBottom: 8 }} wrap>
                          <Tag color={evalResult.usedTargetWordCorrectly ? 'success' : 'error'}>
                            {evalResult.usedTargetWordCorrectly ? 'Target Word Used Correctly' : 'Target Word Misused'}
                          </Tag>
                          <Tag>{evalResult.modelVersion}</Tag>
                          <Tag>{evalResult.generationCostTokens} tokens</Tag>
                        </Space>
                        <Descriptions size="small" bordered column={1}>
                          <Descriptions.Item label="Grammar Score">
                            <Progress percent={evalResult.grammarScore} size="small" />
                          </Descriptions.Item>
                          <Descriptions.Item label="Naturalness Score">
                            <Progress percent={evalResult.naturalnessScore} size="small" />
                          </Descriptions.Item>
                          <Descriptions.Item label="Corrected Sentence">
                            <Text strong>{evalResult.correctedSentence}</Text>
                          </Descriptions.Item>
                          <Descriptions.Item label="Feedback (VI)">
                            {evalResult.vietnameseFeedback}
                          </Descriptions.Item>
                          <Descriptions.Item label="Tip">{evalResult.tip}</Descriptions.Item>
                        </Descriptions>
                      </div>
                    )}
                  </Card>
                </Col>

                <Col xs={24} lg={12}>
                  <Card title="Explain Confused Words (Redis Cached)" size="small">
                    <Form layout="vertical">
                      <Row gutter={8}>
                        <Col span={12}>
                          <Form.Item label="Target Word" required>
                            <Input value={confTarget} onChange={e => setConfTarget(e.target.value)} />
                          </Form.Item>
                        </Col>
                        <Col span={12}>
                          <Form.Item label="Confused With" required>
                            <Input value={confOther} onChange={e => setConfOther(e.target.value)} />
                          </Form.Item>
                        </Col>
                      </Row>
                      <Form.Item label="Optional Context Sentence">
                        <Input
                          value={confContext}
                          onChange={e => setConfContext(e.target.value)}
                          placeholder="e.g. The weather will ___ our travel plans."
                        />
                      </Form.Item>
                      <Button type="primary" loading={confLoading} onClick={handleExplainConfusion}>
                        Explain Difference
                      </Button>
                    </Form>
                    {confError && <Alert type="error" showIcon message={confError} style={{ marginTop: 12 }} />}
                    {confResult && (
                      <div style={{ marginTop: 14 }}>
                        <Space style={{ marginBottom: 8 }} wrap>
                          <Tag color={confResult.cacheHit ? 'cyan' : 'blue'}>
                            {confResult.cacheHit ? 'Redis Cache Hit ($0)' : `Live (${confResult.generationCostTokens} tokens)`}
                          </Tag>
                          <Tag>{confResult.modelVersion}</Tag>
                        </Space>
                        <Descriptions size="small" bordered column={1}>
                          <Descriptions.Item label="Core Difference (VI)">
                            {confResult.coreDifferenceVi}
                          </Descriptions.Item>
                          <Descriptions.Item label="Target Example">
                            {confResult.targetWordExample}
                          </Descriptions.Item>
                          <Descriptions.Item label="Confused Example">
                            {confResult.confusedWordExample}
                          </Descriptions.Item>
                          <Descriptions.Item label="Memory Tip (VI)">
                            {confResult.memoryTipVi}
                          </Descriptions.Item>
                        </Descriptions>
                      </div>
                    )}
                  </Card>
                </Col>
              </Row>
            ),
          },
        ]}
      />
    </div>
  );
}

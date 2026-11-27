'use client';

import React, { useState } from 'react';
import { Modal, Form, Input, Select, Button, Table, App, Tag, Row, Col, Steps, Switch, Alert } from 'antd';
import { RobotOutlined, ArrowRightOutlined, ArrowLeftOutlined, CheckOutlined } from '@ant-design/icons';
import axios from 'axios';
import { authApi, endpoints } from '@/services/api';

interface AiGenerationModalProps {
  open: boolean;
  onCancel: () => void;
  onSuccess: () => void;
}

interface PreviewItem {
  _key?: string;
  id?: number;
  isExisting?: boolean;
  isAiGenerated?: boolean;
  isCustom?: boolean;
  word: string;
  meaning: string;
  pronunciation: string;
  partOfSpeech: string;
  cefrLevel?: string;
  description?: string;
  exampleSentence?: string;
  aiContentRecordId?: string;
  aiStatus?: string;
  aiModerationStatus?: string;
}

const POS_OPTIONS = [
  'Noun', 'Verb', 'Adjective', 'Adverb', 'Pronoun',
  'Preposition', 'Conjunction', 'Interjection', 'Determiner', 'AuxiliaryVerb', 'Particle',
];
const CEFR_OPTIONS = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];

const STEP_ITEMS = [
  { title: 'Enter Words' },
  { title: 'Review & Edit' },
  { title: 'Set Details' },
];

export default function AiGenerationModal({ open, onCancel, onSuccess }: AiGenerationModalProps) {
  const [step, setStep] = useState(0);
  const [loading, setLoading] = useState(false);
  const [previewData, setPreviewData] = useState<PreviewItem[]>([]);
  const [wordForm] = Form.useForm();
  const [configForm] = Form.useForm();
  const { message } = App.useApp();

  const handlePreview = async () => {
    try {
      const values = await wordForm.validateFields();
      const words = values.words
        .split('\n')
        .map((w: string) => w.trim())
        .filter((w: string) => w.length > 0);

      if (words.length === 0) {
        message.warning('Enter at least one word');
        return;
      }

      const useAi = values.useAi ?? true;
      setLoading(true);
      const response = await authApi.post<PreviewItem[]>(endpoints.aiPreview, { words, useAi });
      const normalized = (response.data ?? []).map((item, i) => ({
        ...item,
        _key: `${item.word || 'row'}-${i}`,
        partOfSpeech: item.partOfSpeech || 'Noun',
        cefrLevel: item.cefrLevel || 'A1',
        isCustom: !item.isExisting && !item.isAiGenerated ? true : Boolean(item.isCustom),
      }));
      setPreviewData(normalized);
      setStep(1);
    } catch (error: unknown) {
      let msg = 'Preview generation failed';
      if (axios.isAxiosError(error)) {
        const d = error.response?.data as { detail?: string; message?: string; Message?: string } | string | undefined;
        msg = typeof d === 'string' ? d : d?.detail || d?.message || d?.Message || msg;
      }
      message.error(msg);
    } finally {
      setLoading(false);
    }
  };

  const updatePreviewRow = (idx: number, patch: Partial<PreviewItem>) => {
    setPreviewData((prev) => prev.map((row, i) => (i === idx ? { ...row, ...patch } : row)));
  };

  const handleCreate = async () => {
    try {
      const values = await configForm.validateFields();
      setLoading(true);

      const formData = new FormData();
      formData.append('Title', values.title);
      formData.append('Theme', values.theme);
      formData.append('DifficultyLevel', values.difficulty);
      formData.append('Description', values.description || '');
      formData.append('IsPublic', String(values.isPublic ?? true));

      previewData.forEach((item, i) => {
        if (item.id != null) formData.append(`Vocabularies[${i}].Id`, String(item.id));
        formData.append(`Vocabularies[${i}].IsExisting`, String(Boolean(item.isExisting)));
        formData.append(`Vocabularies[${i}].IsAiGenerated`, String(Boolean(item.isAiGenerated)));
        formData.append(`Vocabularies[${i}].IsCustom`, String(Boolean(item.isCustom)));
        if (item.aiContentRecordId && item.isAiGenerated) {
          formData.append(`Vocabularies[${i}].AiContentRecordId`, item.aiContentRecordId);
        }
        formData.append(`Vocabularies[${i}].Word`, item.word);
        formData.append(`Vocabularies[${i}].Meaning`, item.meaning || '');
        formData.append(`Vocabularies[${i}].Pronunciation`, item.pronunciation || '');
        formData.append(`Vocabularies[${i}].PartOfSpeech`, item.partOfSpeech || 'Noun');
        formData.append(`Vocabularies[${i}].CefrLevel`, item.cefrLevel || 'A1');
        if (item.description) formData.append(`Vocabularies[${i}].Description`, item.description);
        if (item.exampleSentence) formData.append(`Vocabularies[${i}].ExampleSentence`, item.exampleSentence);
      });

      await authApi.post(endpoints.aiCreate, formData, {
        headers: { 'Content-Type': 'multipart/form-data' },
      });

      message.success('Vocabulary Set created');
      handleClose();
      onSuccess();
    } catch (error: unknown) {
      let msg = 'Failed to create set';
      if (axios.isAxiosError(error)) {
        const d = error.response?.data as { detail?: string; message?: string; Message?: string; Code?: string; code?: string } | string | undefined;
        msg = typeof d === 'string'
          ? d
          : d?.Code || d?.code || d?.detail || d?.message || d?.Message || msg;
      }
      message.error(msg);
    } finally {
      setLoading(false);
    }
  };

  const handleClose = () => {
    wordForm.resetFields();
    configForm.resetFields();
    setPreviewData([]);
    setStep(0);
    onCancel();
  };

  const hasPendingAiModeration = previewData.some(
    (item) => item.isAiGenerated && item.aiModerationStatus === 'PendingReview'
  );

  const previewColumns = [
    {
      title: 'Word',
      dataIndex: 'word',
      key: 'word',
      width: 110,
      render: (v: string, record: PreviewItem) => (
        <div>
          <div style={{ fontWeight: 600, fontSize: 13 }}>{v}</div>
          <Tag
            color={record.isExisting ? 'green' : record.isAiGenerated ? 'gold' : 'blue'}
            style={{ fontSize: 10, marginTop: 2 }}
          >
            {record.isExisting ? 'Reused' : record.isAiGenerated ? (record.aiModerationStatus ?? 'AI') : 'Manual'}
          </Tag>
        </div>
      ),
    },
    {
      title: 'POS',
      dataIndex: 'partOfSpeech',
      key: 'partOfSpeech',
      width: 110,
      render: (v: string, record: PreviewItem, idx: number) => (
        <Select
          size="small"
          style={{ width: '100%' }}
          value={v || 'Noun'}
          disabled={Boolean(record.isExisting)}
          onChange={(val) => updatePreviewRow(idx, { partOfSpeech: val })}
          options={POS_OPTIONS.map((p) => ({ value: p, label: p }))}
        />
      ),
    },
    {
      title: 'CEFR',
      dataIndex: 'cefrLevel',
      key: 'cefrLevel',
      width: 78,
      render: (v: string, record: PreviewItem, idx: number) => (
        <Select
          size="small"
          style={{ width: '100%' }}
          value={v || 'A1'}
          disabled={Boolean(record.isExisting)}
          onChange={(val) => updatePreviewRow(idx, { cefrLevel: val })}
          options={CEFR_OPTIONS.map((c) => ({ value: c, label: c }))}
        />
      ),
    },
    {
      title: 'Pronunciation',
      dataIndex: 'pronunciation',
      key: 'pronunciation',
      width: 120,
      render: (v: string, record: PreviewItem, idx: number) => (
        <Input
          size="small"
          value={v}
          disabled={Boolean(record.isExisting)}
          placeholder="/.../"
          onChange={(e) => updatePreviewRow(idx, { pronunciation: e.target.value })}
        />
      ),
    },
    {
      title: 'Meaning',
      dataIndex: 'meaning',
      key: 'meaning',
      width: 170,
      render: (v: string, record: PreviewItem, idx: number) => (
        <Input
          size="small"
          value={v}
          disabled={Boolean(record.isExisting)}
          placeholder="Meaning..."
          onChange={(e) => updatePreviewRow(idx, { meaning: e.target.value })}
        />
      ),
    },
    {
      title: 'Mode',
      key: 'mode',
      width: 96,
      render: (_: unknown, record: PreviewItem, idx: number) =>
        record.isAiGenerated ? (
          <Button
            size="small"
            onClick={() => updatePreviewRow(idx, { isAiGenerated: false, isCustom: true, aiContentRecordId: undefined })}
          >
            To Manual
          </Button>
        ) : (
          <span style={{ fontSize: 11, color: 'var(--text-muted)' }}>Ready</span>
        ),
    },
  ];

  return (
    <Modal
      title={
        <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
          <RobotOutlined style={{ color: 'var(--accent)', fontSize: 15 }} />
          <span style={{ fontSize: 14, fontWeight: 600 }}>AI Vocabulary Generation</span>
          <span style={{ fontSize: 11, color: 'var(--text-muted)', fontWeight: 400, marginLeft: 2 }}>
            Powered by Gemini
          </span>
        </div>
      }
      open={open}
      onCancel={handleClose}
      width={780}
      footer={null}
      destroyOnHidden
    >
      <Steps
        current={step}
        items={STEP_ITEMS}
        size="small"
        style={{ margin: '16px 0 24px' }}
      />

      {/* Step 0 — Word input */}
      {step === 0 && (
        <Form form={wordForm} layout="vertical" initialValues={{ useAi: true }}>
          <Form.Item name="useAi" label="Use AI Provider (tắt để nhập thủ công không cần duyệt AI)" valuePropName="checked">
            <Switch />
          </Form.Item>
          <Form.Item
            name="words"
            label={
              <span style={{ fontSize: 13 }}>
                Words to generate{' '}
                <span style={{ fontSize: 12, color: 'var(--text-muted)', fontWeight: 400 }}>
                  (one per line, max 50)
                </span>
              </span>
            }
            rules={[{ required: true, message: 'Please enter at least one word' }]}
          >
            <Input.TextArea
              rows={9}
              placeholder={'apple\nbanana\nambitious\nresign…'}
              style={{ fontFamily: 'monospace', fontSize: 13, resize: 'vertical' }}
            />
          </Form.Item>
          <div style={{ display: 'flex', justifyContent: 'flex-end' }}>
            <Button
              type="primary"
              icon={<RobotOutlined />}
              iconPlacement="start"
              onClick={handlePreview}
              loading={loading}
            >
              Preview Words
            </Button>
          </div>
        </Form>
      )}

      {/* Step 1 — Preview */}
      {step === 1 && (
        <div>
          {hasPendingAiModeration && (
            <Alert
              type="warning"
              showIcon
              style={{ marginBottom: 12, fontSize: 12 }}
              message="Các từ sinh bởi AI đang ở trạng thái PendingReview và cần 1 Admin khác duyệt ở trang AI Content Moderation trước khi xuất bản. Nếu bạn là Admin duy nhất hoặc muốn tự chỉnh sửa ngay, bấm 'To Manual' ở từng dòng."
            />
          )}
          <div style={{ fontSize: 12, color: 'var(--text-muted)', marginBottom: 10 }}>
            {previewData.length} words loaded. Edit inline or switch modes before proceeding.
          </div>
          <div style={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 8, overflow: 'hidden', marginBottom: 16 }}>
            <Table
              dataSource={previewData}
              columns={previewColumns}
              rowKey={(record) => record._key ?? record.word}
              pagination={false}
              size="small"
              scroll={{ y: 300 }}
            />
          </div>
          <div style={{ display: 'flex', justifyContent: 'space-between' }}>
            <Button size="small" icon={<ArrowLeftOutlined />} onClick={() => setStep(0)}>
              Back
            </Button>
            <Button type="primary" size="small" icon={<ArrowRightOutlined />} iconPlacement="end" onClick={() => setStep(2)}>
              Set Details
            </Button>
          </div>
        </div>
      )}

      {/* Step 2 — Config */}
      {step === 2 && (
        <Form form={configForm} layout="vertical">
          <Row gutter={12}>
            <Col span={14}>
              <Form.Item name="title" label="Set Title" rules={[{ required: true }]}>
                <Input placeholder="e.g. Common Travel Phrases" />
              </Form.Item>
            </Col>
            <Col span={10}>
              <Form.Item name="theme" label="Theme" rules={[{ required: true }]}>
                <Select placeholder="Select theme">
                  {['DailyLife', 'Nature', 'Food', 'Weather', 'Technology', 'Travel', 'Health', 'Sports', 'Business', 'Science', 'Art', 'Communication', 'Mystery', 'Dark', 'Academic', 'Challenge', 'TrapWords', 'System', 'Custom'].map(t => (
                    <Select.Option key={t} value={t}>{t}</Select.Option>
                  ))}
                </Select>
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="difficulty" label="Difficulty Level" rules={[{ required: true }]}>
            <Select placeholder="Select difficulty">
              <Select.Option value="Easy">Easy (A1–A2)</Select.Option>
              <Select.Option value="Medium">Medium (B1–B2)</Select.Option>
              <Select.Option value="Hard">Hard (C1–C2)</Select.Option>
            </Select>
          </Form.Item>
          <Form.Item name="description" label="Description (optional)">
            <Input.TextArea rows={2} placeholder="A short description about this vocabulary set…" />
          </Form.Item>
          <div style={{ display: 'flex', justifyContent: 'space-between', borderTop: '1px solid var(--border)', paddingTop: 16, marginTop: 4 }}>
            <Button size="small" icon={<ArrowLeftOutlined />} onClick={() => setStep(1)}>
              Back
            </Button>
            <Button
              type="primary"
              size="small"
              icon={<CheckOutlined />}
              onClick={handleCreate}
              loading={loading}
            >
              Create Vocabulary Set
            </Button>
          </div>
        </Form>
      )}
    </Modal>
  );
}

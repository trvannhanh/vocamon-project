'use client';

import React, { useState, useCallback, useEffect, useRef } from 'react';
import {
  Table, Button, Input, Select, Modal, Form, App, Space, Tag, Switch, InputNumber, Alert, Descriptions,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  PlusOutlined, EditOutlined, SearchOutlined, RollbackOutlined, ExclamationCircleOutlined, UploadOutlined, ExperimentOutlined,
} from '@ant-design/icons';
import axios from 'axios';
import { authApi, endpoints } from '@/services/api';
import ImageUploader from '../_components/ImageUploader';
import BulkImportModal from '@/components/BulkImportModal';
import AiImageGeneratorModal from '@/components/AiImageGeneratorModal';

interface Vocabulary {
  id: number;
  word: string;
  meaning: string;
  imageUrl?: string;
  pronunciation?: string;
  partOfSpeech?: string;
  cefrLevel?: string;
  description?: string;
  exampleSentence?: string;
  retirementStatus?: string;
  replacementVocabularyId?: number | null;
  lifecycleVersion?: number;
}

interface ImpactDto {
  vocabularySetCount: number;
  activeLearningSessionCount: number;
  srsProgressCount: number;
  activeBattleCount: number;
  activeLeaderboardCount: number;
  classification: string;
}

const POS_OPTIONS = [
  'Noun', 'Verb', 'Adjective', 'Adverb', 'Pronoun',
  'Preposition', 'Conjunction', 'Interjection', 'Determiner', 'AuxiliaryVerb', 'Particle',
];
const CEFR_OPTIONS = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];

const POS_COLOR: Record<string, string> = {
  Noun: 'blue', Verb: 'green', Adjective: 'orange', Adverb: 'purple',
};

export default function WordsPage() {
  const { message } = App.useApp();

  const [words, setWords] = useState<Vocabulary[]>([]);
  const [loading, setLoading] = useState(false);
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [total, setTotal] = useState(0);
  const [search, setSearch] = useState(() =>
    typeof window !== 'undefined' ? (new URLSearchParams(window.location.search).get('word') ?? '') : '',
  );
  const [searchInput, setSearchInput] = useState(() =>
    typeof window !== 'undefined' ? (new URLSearchParams(window.location.search).get('word') ?? '') : '',
  );
  const [posFilter, setPosFilter] = useState<string | undefined>();
  const handledDeepLinkRef = useRef(false);

  const [modalOpen, setModalOpen] = useState(false);
  const [modalMode, setModalMode] = useState<'create' | 'edit'>('create');
  const [editing, setEditing] = useState<Vocabulary | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [aiImageOpen, setAiImageOpen] = useState(false);
  const [form] = Form.useForm();

  const buildWordAiPrompt = () => {
    const v = form.getFieldsValue();
    const word = v.word || 'vocabulary concept';
    const meaning = v.meaning ? ` (${v.meaning})` : '';
    const desc = v.description ? `, ${v.description}` : '';
    return `Clear educational illustration for English vocabulary word "${word}"${meaning}${desc}, friendly modern storybook vector style, unmistakable visual concept, no text`;
  };

  // Lifecycle modal state
  const [lifecycleOpen, setLifecycleOpen] = useState(false);
  const [lifecycleWord, setLifecycleWord] = useState<Vocabulary | null>(null);
  const [lifecycleImpact, setLifecycleImpact] = useState<ImpactDto | null>(null);
  const [lifecycleAction, setLifecycleAction] = useState<'deprecate' | 'merge' | 'restore'>('deprecate');
  const [replacementId, setReplacementId] = useState<number | undefined>();
  const [lifecycleBusy, setLifecycleBusy] = useState(false);

  // Bulk import state
  const [bulkOpen, setBulkOpen] = useState(false);
  const [duplicateStrategy, setDuplicateStrategy] = useState<'Skip' | 'Update' | 'Fail'>('Skip');
  const [attachToSetId, setAttachToSetId] = useState<number | undefined>();
  const [vocabSets, setVocabSets] = useState<Array<{ id: number; title: string }>>([]);

  const fetchWords = useCallback(async () => {
    setLoading(true);
    try {
      const params: Record<string, unknown> = { pageNumber, pageSize };
      if (search) params.word = search;
      if (posFilter) params.partOfSpeech = posFilter;
      const { data } = await authApi.get(endpoints.vocabularies, { params });
      // API may return array or paged result
      const list: Vocabulary[] = Array.isArray(data) ? data : (data.items ?? data);
      setWords(list);
      setTotal(Array.isArray(data) ? data.length : (data.totalCount ?? list.length));

      if (!handledDeepLinkRef.current && typeof window !== 'undefined') {
        const editIdParam = new URLSearchParams(window.location.search).get('editId');
        if (editIdParam) {
          handledDeepLinkRef.current = true;
          const targetId = Number(editIdParam);
          const match = list.find(w => w.id === targetId);
          if (match) {
            setModalMode('edit');
            setEditing(match);
            setSelectedFile(null);
            setModalOpen(true);
          }
          window.history.replaceState(null, '', '/words');
        }
      }
    } catch {
      message.error('Failed to load words');
    } finally {
      setLoading(false);
    }
  }, [pageNumber, pageSize, search, posFilter, message]);

  useEffect(() => { fetchWords(); }, [fetchWords]);

  useEffect(() => {
    authApi
      .get(endpoints.vocabularySets, { params: { pageSize: 200 } })
      .then(res => {
        const list = Array.isArray(res.data) ? res.data : (res.data?.items ?? []);
        setVocabSets(list);
      })
      .catch(() => {/* silent */});
  }, []);

  const openCreate = () => {
    setModalMode('create');
    setEditing(null);
    setSelectedFile(null);
    setModalOpen(true);
  };

  const openEdit = (record: Vocabulary) => {
    setModalMode('edit');
    setEditing(record);
    setSelectedFile(null);
    setModalOpen(true);
  };

  const handleSubmit = async () => {
    try {
      const values = await form.validateFields();
      setSubmitting(true);
      const fd = new FormData();
      fd.append('Word', values.word);
      fd.append('Meaning', values.meaning);
      if (values.pronunciation) fd.append('Pronunciation', values.pronunciation);
      fd.append('PartOfSpeech', values.partOfSpeech ?? 'Noun');
      if (values.cefrLevel) fd.append('CEFRLevel', values.cefrLevel);
      if (values.description) fd.append('Description', values.description);
      if (values.exampleSentence) fd.append('ExampleSentence', values.exampleSentence);
      if (values.qualityScore != null) fd.append('QualityScore', String(values.qualityScore));
      fd.append('RightsCleared', String(Boolean(values.rightsCleared)));
      if (selectedFile) fd.append('ImageFile', selectedFile);

      if (modalMode === 'create') {
        await authApi.post(endpoints.vocabularies, fd, { headers: { 'Content-Type': 'multipart/form-data' } });
        message.success('Word created');
      } else if (editing) {
        await authApi.put(`${endpoints.vocabularies}/${editing.id}`, fd, { headers: { 'Content-Type': 'multipart/form-data' } });
        message.success('Word updated');
      }
      setModalOpen(false);
      fetchWords();
    } catch (err: unknown) {
      if (err && typeof err === 'object' && 'errorFields' in err) return;
      message.error('Failed to save word');
    } finally {
      setSubmitting(false);
    }
  };

  const openLifecycle = async (record: Vocabulary, initialAction: 'deprecate' | 'merge' | 'restore') => {
    setLifecycleWord(record);
    setLifecycleAction(initialAction);
    setReplacementId(record.replacementVocabularyId ?? undefined);
    setLifecycleImpact(null);
    setLifecycleOpen(true);
    try {
      const res = await authApi.get<ImpactDto>(endpoints.vocabularyLifecycleImpact(record.id));
      setLifecycleImpact(res.data);
    } catch {
      message.warning('Could not load impact analysis.');
    }
  };

  const handleLifecycleConfirm = async () => {
    if (!lifecycleWord) return;
    if ((lifecycleAction === 'deprecate' || lifecycleAction === 'merge') && !replacementId) {
      message.error('Please select an Active replacement word first.');
      return;
    }

    setLifecycleBusy(true);
    try {
      const payload = {
        operationId: crypto.randomUUID(),
        expectedSourceVersion: lifecycleWord.lifecycleVersion ?? 1,
        targetVocabularyId: lifecycleAction === 'restore' ? null : replacementId,
      };
      const url =
        lifecycleAction === 'deprecate'
          ? endpoints.vocabularyLifecycleDeprecate(lifecycleWord.id)
          : lifecycleAction === 'merge'
            ? endpoints.vocabularyLifecycleMerge(lifecycleWord.id)
            : endpoints.vocabularyLifecycleRestore(lifecycleWord.id);

      await authApi.post(url, payload);
      message.success(`Lifecycle action (${lifecycleAction}) completed`);
      setLifecycleOpen(false);
      fetchWords();
    } catch (err: unknown) {
      let msg = `Lifecycle ${lifecycleAction} failed`;
      if (axios.isAxiosError(err)) {
        const d = err.response?.data as { Code?: string; code?: string; message?: string } | undefined;
        msg = d?.Code || d?.code || d?.message || msg;
      }
      message.error(msg);
    } finally {
      setLifecycleBusy(false);
    }
  };

  const columns: ColumnsType<Vocabulary> = [
    {
      title: 'Image',
      dataIndex: 'imageUrl',
      key: 'imageUrl',
      width: 56,
      render: (url) => url
        ? <img src={url} alt="" style={{ width: 36, height: 36, borderRadius: 6, objectFit: 'cover', border: '1px solid var(--border)' }} />
        : <div style={{ width: 36, height: 36, borderRadius: 6, background: 'var(--bg-muted)', border: '1px solid var(--border)' }} />,
    },
    {
      title: 'Word',
      dataIndex: 'word',
      key: 'word',
      render: (w: string) => <span style={{ fontWeight: 600, fontSize: 13 }}>{w}</span>,
    },
    {
      title: 'Meaning',
      dataIndex: 'meaning',
      key: 'meaning',
      ellipsis: true,
      render: (m: string) => <span style={{ fontSize: 12, color: 'var(--text-secondary)' }}>{m}</span>,
    },
    {
      title: 'Pronunciation',
      dataIndex: 'pronunciation',
      key: 'pronunciation',
      width: 140,
      render: (v?: string) => <span style={{ fontSize: 12, color: 'var(--text-muted)', fontStyle: 'italic' }}>{v || '—'}</span>,
    },
    {
      title: 'Part of Speech',
      dataIndex: 'partOfSpeech',
      key: 'partOfSpeech',
      width: 120,
      render: (v?: string) => v
        ? <Tag color={POS_COLOR[v] ?? 'default'} style={{ fontSize: 11 }}>{v}</Tag>
        : <span style={{ fontSize: 12, color: 'var(--text-muted)' }}>—</span>,
    },
    {
      title: 'CEFR',
      dataIndex: 'cefrLevel',
      key: 'cefrLevel',
      width: 70,
      render: (v?: string) => <span style={{ fontSize: 12, fontWeight: 600, color: 'var(--text-muted)' }}>{v || '—'}</span>,
    },
    {
      title: 'Lifecycle',
      dataIndex: 'retirementStatus',
      key: 'retirementStatus',
      width: 110,
      render: (status?: string) => {
        const s = status || 'Active';
        const color = s === 'Active' ? 'green' : s === 'Deprecated' ? 'orange' : 'red';
        return <Tag color={color} style={{ fontSize: 11 }}>{s}</Tag>;
      },
    },
    {
      title: '',
      key: 'actions',
      width: 120,
      render: (_, record) => (
        <Space size={4}>
          <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(record)} />
          {record.retirementStatus === 'Deprecated' ? (
            <Button
              size="small"
              icon={<RollbackOutlined />}
              title="Restore word"
              onClick={() => openLifecycle(record, 'restore')}
            />
          ) : (
            <Button
              size="small"
              icon={<ExclamationCircleOutlined />}
              title="Lifecycle: Deprecate / Merge"
              onClick={() => openLifecycle(record, 'deprecate')}
            />
          )}
        </Space>
      ),
    },
  ];

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">Vocabulary Words</h1>
          <p className="page-subtitle">Manage individual vocabulary words independent of any set.</p>
        </div>
        <Space>
          <Button size="small" icon={<UploadOutlined />} onClick={() => setBulkOpen(true)}>
            Bulk Import Words
          </Button>
          <Button type="primary" size="small" icon={<PlusOutlined />} onClick={openCreate}>
            Add Word
          </Button>
        </Space>
      </div>

      <div style={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 8, overflow: 'hidden' }}>
        <div style={{ padding: '12px 16px', borderBottom: '1px solid var(--border)', display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'center' }}>
          <Input
            placeholder="Search by word…"
            allowClear
            value={searchInput}
            onChange={e => setSearchInput(e.target.value)}
            onPressEnter={() => { setSearch(searchInput); setPageNumber(1); }}
            onClear={() => { setSearchInput(''); setSearch(''); setPageNumber(1); }}
            style={{ maxWidth: 220 }}
            size="small"
            prefix={<SearchOutlined style={{ color: 'var(--text-muted)' }} />}
          />
          <Select
            placeholder="Part of speech"
            allowClear
            size="small"
            style={{ width: 150 }}
            onChange={(v) => { setPosFilter(v); setPageNumber(1); }}
            options={POS_OPTIONS.map(p => ({ value: p, label: p }))}
          />
          <span style={{ fontSize: 12, color: 'var(--text-muted)', marginLeft: 'auto' }}>
            {total} word{total !== 1 ? 's' : ''}
          </span>
        </div>

        <Table
          rowKey="id"
          columns={columns}
          dataSource={words}
          loading={loading}
          size="small"
          pagination={{
            current: pageNumber,
            pageSize,
            total,
            showSizeChanger: true,
            showTotal: (t) => `${t} words`,
            onChange: (p, s) => { setPageNumber(p); setPageSize(s); },
            style: { padding: '8px 16px' },
          }}
        />
      </div>

      <Modal
        title={modalMode === 'create' ? 'Add Word' : 'Edit Word'}
        open={modalOpen}
        onOk={handleSubmit}
        onCancel={() => setModalOpen(false)}
        confirmLoading={submitting}
        okText={modalMode === 'create' ? 'Create' : 'Save'}
        width={480}
        destroyOnHidden
      >
        <Form
          form={form}
          layout="vertical"
          style={{ marginTop: 12 }}
          initialValues={
            editing
              ? {
                  word: editing.word,
                  meaning: editing.meaning,
                  pronunciation: editing.pronunciation,
                  partOfSpeech: editing.partOfSpeech ?? 'Noun',
                  cefrLevel: editing.cefrLevel ?? 'A1',
                  description: editing.description,
                  exampleSentence: editing.exampleSentence,
                  qualityScore: 80,
                  rightsCleared: true,
                }
              : { partOfSpeech: 'Noun', cefrLevel: 'A1', qualityScore: 80, rightsCleared: true }
          }
        >
          <Form.Item label="Word Image" style={{ marginBottom: 12 }}>
            <Space align="center" size={12}>
              <ImageUploader
                value={modalMode === 'edit' ? editing?.imageUrl : undefined}
                file={selectedFile}
                onChange={setSelectedFile}
              />
              <Button icon={<ExperimentOutlined />} onClick={() => setAiImageOpen(true)}>
                Generate with AI
              </Button>
            </Space>
          </Form.Item>
          <Form.Item name="word" label="Word" rules={[{ required: true }]}>
            <Input />
          </Form.Item>
          <Form.Item name="meaning" label="Meaning" rules={[{ required: true }]}>
            <Input.TextArea rows={2} />
          </Form.Item>
          <Form.Item name="pronunciation" label="Pronunciation">
            <Input placeholder="e.g. /prəˌnʌnsiˈeɪʃən/" />
          </Form.Item>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 12 }}>
            <Form.Item name="partOfSpeech" label="Part of Speech" rules={[{ required: true }]} style={{ marginBottom: 0 }}>
              <Select options={POS_OPTIONS.map(p => ({ value: p, label: p }))} />
            </Form.Item>
            <Form.Item name="cefrLevel" label="CEFR Level" style={{ marginBottom: 0 }}>
              <Select options={CEFR_OPTIONS.map(c => ({ value: c, label: c }))} allowClear />
            </Form.Item>
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 12, marginTop: 12 }}>
            <Form.Item name="qualityScore" label="Quality Score (0-100)" style={{ marginBottom: 0 }}>
              <InputNumber min={0} max={100} style={{ width: '100%' }} />
            </Form.Item>
            <Form.Item name="rightsCleared" label="Rights Cleared" valuePropName="checked" style={{ marginBottom: 0 }}>
              <Switch />
            </Form.Item>
          </div>
          <Form.Item name="description" label="Description" style={{ marginTop: 12 }}>
            <Input.TextArea rows={2} />
          </Form.Item>
          <Form.Item name="exampleSentence" label="Example Sentence">
            <Input.TextArea rows={2} />
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        title={`Lifecycle — "${lifecycleWord?.word ?? ''}"`}
        open={lifecycleOpen}
        onCancel={() => setLifecycleOpen(false)}
        onOk={handleLifecycleConfirm}
        confirmLoading={lifecycleBusy}
        okText={lifecycleAction === 'restore' ? 'Restore Active' : lifecycleAction === 'merge' ? 'Merge & Archive' : 'Deprecate'}
        okButtonProps={{ danger: lifecycleAction !== 'restore' }}
        width={520}
        destroyOnHidden
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 12, fontSize: 12 }}
          title="Hard deletion of words is disabled to preserve SRS learning history. Use Deprecate, Merge, or Restore instead."
        />
        {lifecycleImpact && (
          <Descriptions
            size="small"
            bordered
            column={2}
            style={{ marginBottom: 16 }}
            items={[
              { key: 'sets', label: 'Sets', children: lifecycleImpact.vocabularySetCount },
              { key: 'sessions', label: 'Active Sessions', children: lifecycleImpact.activeLearningSessionCount },
              { key: 'srs', label: 'SRS Progress', children: lifecycleImpact.srsProgressCount },
              { key: 'battles', label: 'Active Battles', children: lifecycleImpact.activeBattleCount },
              { key: 'impact', label: 'Impact', children: lifecycleImpact.classification },
              { key: 'version', label: 'Version', children: `v${lifecycleWord?.lifecycleVersion ?? 1}` },
            ]}
          />
        )}
        <Form layout="vertical">
          <Form.Item label="Action">
            <Select
              value={lifecycleAction}
              onChange={(v) => setLifecycleAction(v)}
              options={[
                { value: 'deprecate', label: 'Deprecate (keep history, redirect to replacement)' },
                { value: 'merge', label: 'Merge & Archive (move memberships & progress to target)' },
                { value: 'restore', label: 'Restore to Active' },
              ]}
            />
          </Form.Item>
          {(lifecycleAction === 'deprecate' || lifecycleAction === 'merge') && (
            <Form.Item label="Replacement Active Word (Published)" required>
              <Select
                showSearch
                placeholder="Select replacement word..."
                value={replacementId}
                onChange={setReplacementId}
                optionFilterProp="label"
                options={words
                  .filter(w => w.id !== lifecycleWord?.id && (w.retirementStatus ?? 'Active') === 'Active')
                  .map(w => ({ value: w.id, label: `${w.word} (#${w.id}) — ${w.meaning}` }))}
              />
            </Form.Item>
          )}
        </Form>
      </Modal>

      <AiImageGeneratorModal
        open={aiImageOpen}
        onClose={() => setAiImageOpen(false)}
        defaultPrompt={aiImageOpen && modalOpen ? buildWordAiPrompt() : undefined}
        defaultAspectRatio="16:9"
        onUseFile={(file) => {
          setSelectedFile(file);
          form.setFieldsValue({ rightsCleared: true });
        }}
      />

      <BulkImportModal
        open={bulkOpen}
        onClose={() => setBulkOpen(false)}
        title="Bulk Import Vocabulary Words"
        subtitle="Create or upsert words and optionally attach all processed words directly into a Vocabulary Set."
        templateFilePrefix="wordsoul-vocabularies"
        csvSchema={{
          numericFields: ['qualityScore'],
          booleanFields: ['rightsCleared', 'markPublished'],
        }}
        extraControls={
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: 12, alignItems: 'center' }}>
            <Space size={6}>
              <span style={{ fontSize: 12 }}>Duplicate word:</span>
              <Select
                size="small"
                value={duplicateStrategy}
                onChange={v => setDuplicateStrategy(v)}
                style={{ width: 120 }}
                options={[
                  { value: 'Skip', label: 'Skip' },
                  { value: 'Update', label: 'Update' },
                  { value: 'Fail', label: 'Fail' },
                ]}
              />
            </Space>
            <Space size={6}>
              <span style={{ fontSize: 12 }}>Attach to Set:</span>
              <Select
                size="small"
                allowClear
                showSearch
                placeholder="Optional — keep standalone"
                optionFilterProp="label"
                value={attachToSetId}
                onChange={setAttachToSetId}
                style={{ width: 240 }}
                options={vocabSets.map(s => ({ value: s.id, label: `${s.title} (#${s.id})` }))}
              />
            </Space>
          </div>
        }
        sampleRows={[
          {
            word: 'resilient',
            meaning: 'able to recover quickly from difficulties',
            pronunciation: '/rɪˈzɪl.i.ənt/',
            partOfSpeech: 'Adjective',
            cEFRLevel: 'B2',
            exampleSentence: 'Young seedlings are surprisingly resilient after frost.',
            qualityScore: 85,
            rightsCleared: true,
            markPublished: true,
          },
          {
            word: 'illuminate',
            meaning: 'to light up or clarify something',
            pronunciation: '/ɪˈluː.mɪ.neɪt/',
            partOfSpeech: 'Verb',
            cEFRLevel: 'B2',
            exampleSentence: 'Lanterns illuminate the harbor at dusk.',
            qualityScore: 85,
            rightsCleared: true,
            markPublished: true,
          },
        ]}
        onSubmitBulk={async (rows, dryRun) => {
          const { data } = await authApi.post(endpoints.vocabulariesBulk, {
            items: rows,
            duplicateStrategy,
            attachToSetId: attachToSetId ?? null,
            dryRun,
          });
          return data;
        }}
        onSuccess={() => fetchWords()}
      />
    </div>
  );
}

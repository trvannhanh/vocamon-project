'use client';

import React, { useState, useEffect, useCallback } from 'react';
import {
  Table, Input, Select, Button, Tag, App,
  Col, Form, Modal, Popconfirm, Row, Space, Switch, Tooltip,
} from 'antd';
import {
  PlusOutlined, EyeOutlined, DeleteOutlined, EditOutlined,
  RobotOutlined, SearchOutlined, ExperimentOutlined,
} from '@ant-design/icons';
import { authApi, endpoints } from '@/services/api';
import dayjs from 'dayjs';
import { useRouter } from 'next/navigation';
import AiGenerationModal from '@/components/AiGenerationModal';
import AiImageGeneratorModal from '@/components/AiImageGeneratorModal';
import ImageUploader from '../_components/ImageUploader';
import { BIOME_VISUAL_PROFILES, buildBiomeBackgroundPrompt } from '@/utils/soulkinPromptBuilder';

interface VocabularySet {
  id: number;
  title: string;
  theme: string;
  description: string;
  imageUrl: string;
  difficultyLevel: string;
  createdAt: string;
  isActive: boolean;
  isPublic: boolean;
  createdByUsername: string;
  vocabularyIds?: number[];
  totalVocabularies?: number;
  rewardPoolStatus?: string;
  rewardPoolSummary?: string;
}

const DIFFICULTY_STYLE: Record<string, { color: string; bg: string; border: string }> = {
  Easy:   { color: '#15803D', bg: '#F0FDF4', border: '#BBF7D0' },
  Medium: { color: '#B45309', bg: '#FFFBEB', border: '#FDE68A' },
  Hard:   { color: '#B91C1C', bg: '#FEF2F2', border: '#FECACA' },
};

const THEME_OPTIONS = [
  { value: 'DailyLife', label: 'Daily Life' },
  { value: 'Nature', label: 'Nature' },
  { value: 'Food', label: 'Food' },
  { value: 'Weather', label: 'Weather' },
  { value: 'Technology', label: 'Technology' },
  { value: 'Travel', label: 'Travel' },
  { value: 'Health', label: 'Health' },
  { value: 'Sports', label: 'Sports' },
  { value: 'Business', label: 'Business' },
  { value: 'Science', label: 'Science' },
  { value: 'Art', label: 'Art' },
  { value: 'Communication', label: 'Communication' },
  { value: 'Mystery', label: 'Mystery' },
  { value: 'Dark', label: 'Dark' },
  { value: 'Academic', label: 'Academic' },
  { value: 'Challenge', label: 'Challenge' },
  { value: 'TrapWords', label: 'Trap Words' },
  { value: 'System', label: 'System' },
  { value: 'Custom', label: 'Custom' },
];

const DIFFICULTY_OPTIONS = [
  { value: 'Easy', label: 'Easy' },
  { value: 'Medium', label: 'Medium' },
  { value: 'Hard', label: 'Hard' },
];

function DifficultyTag({ level }: { level: string }) {
  const base = level?.split(' ')[0] ?? 'Easy';
  const s = DIFFICULTY_STYLE[base] ?? DIFFICULTY_STYLE['Easy'];
  return (
    <span style={{ fontSize: 11, fontWeight: 600, padding: '2px 7px', borderRadius: 4, color: s.color, background: s.bg, border: `1px solid ${s.border}` }}>
      {level || 'Easy'}
    </span>
  );
}

export default function VocabularySetsPage() {
  const [sets, setSets] = useState<VocabularySet[]>([]);
  const [loading, setLoading] = useState(false);
  const [isAiModalVisible, setIsAiModalVisible] = useState(false);
  const [searchText, setSearchText] = useState('');
  const [diffFilter, setDiffFilter] = useState<string | null>(null);
  const [visFilter, setVisFilter] = useState<string | null>(null);
  const router = useRouter();
  const { message } = App.useApp();
  const [modalForm] = Form.useForm();

  const [currentPage, setCurrentPage] = useState(1);
  const [pageSize, setPageSize] = useState(15);
  const [hasMore, setHasMore] = useState(true);
  const [modalOpen, setModalOpen] = useState(false);
  const [modalMode, setModalMode] = useState<'create' | 'edit'>('create');
  const [editingSet, setEditingSet] = useState<VocabularySet | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [aiBgOpen, setAiBgOpen] = useState(false);

  const buildSetBiomePrompt = () => {
    const v = modalForm.getFieldsValue();
    return buildBiomeBackgroundPrompt({
      theme: v.theme,
      title: v.title,
      description: v.description,
      difficultyLevel: v.difficultyLevel,
    });
  };

  const getSetBiomeHint = () => {
    const theme = (modalForm.getFieldValue('theme') as string | undefined) ?? 'DailyLife';
    const profile = BIOME_VISUAL_PROFILES[theme] ?? BIOME_VISUAL_PROFILES.DailyLife;
    return `Biome ${theme} (${profile.regionNameVi} / ${profile.regionNameEn}) · Khuyến nghị 16:9 dùng làm nền phiên học LearningSession.`;
  };

  const fetchSets = useCallback(async (page: number, size: number) => {
    setLoading(true);
    try {
      const response = await authApi.get(
        `${endpoints.vocabularySets}?pageNumber=${page}&pageSize=${size}`
      );
      setSets(response.data);
      setHasMore(response.data.length === size);
    } catch {
      message.error('Failed to fetch vocabulary sets');
    } finally {
      setLoading(false);
    }
  }, [message]);

  useEffect(() => { fetchSets(currentPage, pageSize); }, [currentPage, pageSize, fetchSets]);

  const handleDelete = async (id: number) => {
    try {
      await authApi.delete(`${endpoints.vocabularySets}/${id}`);
      message.success('Set deleted');
      fetchSets(currentPage, pageSize);
    } catch { message.error('Failed to delete set'); }
  };

  const openCreate = () => {
    setModalMode('create');
    setEditingSet(null);
    setSelectedFile(null);
    setModalOpen(true);
  };

  const openEdit = (set: VocabularySet) => {
    setModalMode('edit');
    setEditingSet(set);
    setSelectedFile(null);
    setModalOpen(true);
  };

  const handleModalSubmit = async () => {
    try {
      const values = await modalForm.validateFields();
      setSubmitting(true);

      if (modalMode === 'create') {
        const fd = new FormData();
        fd.append('title', values.title);
        fd.append('theme', values.theme);
        if (values.description) fd.append('description', values.description);
        fd.append('difficultyLevel', values.difficultyLevel);
        fd.append('isPublic', String(values.isPublic ?? true));
        fd.append('isActive', String(values.isActive ?? true));
        if (values.rewardAssignmentMode) {
          fd.append('rewardAssignmentMode', values.rewardAssignmentMode);
        }
        if (selectedFile) fd.append('imageFile', selectedFile);
        await authApi.post(endpoints.vocabularySets, fd, {
          headers: { 'Content-Type': 'multipart/form-data' },
        });
        message.success('Vocabulary set created');
      } else {
        if (!editingSet) return;
        const fd = new FormData();
        fd.append('title', values.title);
        fd.append('theme', values.theme);
        fd.append('description', values.description ?? '');
        fd.append('difficultyLevel', values.difficultyLevel);
        fd.append('isActive', String(values.isActive ?? true));
        if (selectedFile) fd.append('imageFile', selectedFile);
        await authApi.put(`${endpoints.vocabularySets}/${editingSet.id}`, fd, {
          headers: { 'Content-Type': 'multipart/form-data' },
        });
        message.success('Vocabulary set updated');
      }

      setModalOpen(false);
      fetchSets(currentPage, pageSize);
    } catch (err: unknown) {
      if (err && typeof err === 'object' && 'errorFields' in err) return;
      const errDetail = (err as { response?: { data?: string | { detail?: string; message?: string; Message?: string } } })?.response?.data;
      const msg = typeof errDetail === 'string'
        ? errDetail
        : errDetail?.detail || errDetail?.message || errDetail?.Message;
      message.error(msg || `Failed to ${modalMode === 'create' ? 'create' : 'update'} vocabulary set`);
    } finally {
      setSubmitting(false);
    }
  };

  // Client-side filtering
  const filtered = sets.filter(s => {
    const matchSearch = !searchText || s.title.toLowerCase().includes(searchText.toLowerCase());
    const matchDiff = !diffFilter || (s.difficultyLevel ?? '').startsWith(diffFilter);
    const matchVis = !visFilter || (visFilter === 'public' ? s.isPublic : !s.isPublic);
    return matchSearch && matchDiff && matchVis;
  });

  const columns = [
    {
      title: 'Cover',
      dataIndex: 'imageUrl',
      key: 'imageUrl',
      width: 54,
      render: (url: string) => url
        ? <img src={url} alt="" style={{ width: 36, height: 36, borderRadius: 6, objectFit: 'cover', border: '1px solid var(--border)' }} />
        : <div style={{ width: 36, height: 36, borderRadius: 6, background: 'var(--bg-muted)', border: '1px solid var(--border)' }} />,
    },
    {
      title: 'Title',
      dataIndex: 'title',
      key: 'title',
      render: (text: string, record: VocabularySet) => (
        <div>
          <button
            onClick={() => router.push(`/vocabularies/${record.id}`)}
            style={{ background: 'none', border: 'none', padding: 0, cursor: 'pointer', textAlign: 'left' }}
          >
            <span style={{ fontSize: 13, fontWeight: 500, color: 'var(--accent)', textDecoration: 'none' }}>
              {text}
            </span>
          </button>
          {record.description && (
            <div style={{ fontSize: 11, color: 'var(--text-muted)', marginTop: 1 }}>
              {record.description.length > 50 ? record.description.slice(0, 50) + '…' : record.description}
            </div>
          )}
        </div>
      ),
    },
    {
      title: 'Theme',
      dataIndex: 'theme',
      key: 'theme',
      width: 100,
      render: (theme: string) => (
        <span style={{ fontSize: 12, color: 'var(--text-secondary)' }}>{theme}</span>
      ),
    },
    {
      title: 'Difficulty',
      dataIndex: 'difficultyLevel',
      key: 'difficultyLevel',
      width: 90,
      render: (level: string) => <DifficultyTag level={level} />,
    },
    {
      title: 'Words',
      key: 'wordCount',
      width: 68,
      render: (_: unknown, record: VocabularySet) => (
        <span style={{ fontSize: 12, color: 'var(--text-secondary)', fontVariantNumeric: 'tabular-nums' }}>
          {record.vocabularyIds?.length ?? record.totalVocabularies ?? 0}
        </span>
      ),
    },
    {
      title: 'Visibility',
      dataIndex: 'isPublic',
      key: 'isPublic',
      width: 110,
      render: (isPublic: boolean, record: VocabularySet) => (
        <Space size={4}>
          <Tag color={isPublic ? 'green' : 'default'} style={{ marginInlineEnd: 0 }}>
            {isPublic ? 'Public' : 'Private'}
          </Tag>
          {!record.isActive && <Tag color="red" style={{ marginInlineEnd: 0 }}>Inactive</Tag>}
        </Space>
      ),
    },
    {
      title: 'Created',
      dataIndex: 'createdAt',
      key: 'createdAt',
      width: 100,
      render: (d: string) => (
        <span style={{ fontSize: 12, color: 'var(--text-muted)', fontVariantNumeric: 'tabular-nums' }}>
          {dayjs(d).format('YYYY-MM-DD')}
        </span>
      ),
    },
    {
      title: '',
      key: 'action',
      width: 96,
      render: (_: unknown, record: VocabularySet) => (
        <Space size={0}>
          <Tooltip title="Edit">
            <Button
              type="text"
              size="small"
              icon={<EditOutlined />}
              onClick={() => openEdit(record)}
              style={{ color: 'var(--text-muted)' }}
            />
          </Tooltip>
          <Tooltip title="View details">
            <Button
              type="text"
              size="small"
              icon={<EyeOutlined />}
              onClick={() => router.push(`/vocabularies/${record.id}`)}
              style={{ color: 'var(--text-muted)' }}
            />
          </Tooltip>
          <Popconfirm
            title="Delete this set?"
            onConfirm={() => handleDelete(record.id)}
            okText="Delete"
            okButtonProps={{ danger: true }}
            cancelText="Cancel"
          >
            <Button type="text" size="small" danger icon={<DeleteOutlined />} />
          </Popconfirm>
        </Space>
      ),
    },
  ];

  return (
    <div>
      {/* Page Header */}
      <div className="page-header">
        <div>
          <h1 className="page-title">Vocabulary Library</h1>
          <p className="page-subtitle">Manage vocabulary sets, content, and AI generation.</p>
        </div>
        <Space size={8}>
          <Button size="small" icon={<PlusOutlined />} onClick={openCreate}>
            Create Set
          </Button>
          <Button
            type="primary"
            size="small"
            icon={<RobotOutlined />}
            onClick={() => setIsAiModalVisible(true)}
          >
            AI Generate
          </Button>
        </Space>
      </div>

      {/* Main Card */}
      <div style={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 8, overflow: 'hidden' }}>
        {/* Filter Bar */}
        <div style={{ padding: '12px 16px', borderBottom: '1px solid var(--border)', display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'center' }}>
          <Input
            placeholder="Search by title…"
            allowClear
            value={searchText}
            onChange={e => setSearchText(e.target.value)}
            style={{ maxWidth: 240 }}
            size="small"
            prefix={<SearchOutlined style={{ color: 'var(--text-muted)' }} />}
          />
          <Select
            placeholder="Difficulty"
            allowClear
            size="small"
            style={{ width: 120 }}
            onChange={setDiffFilter}
            options={[
              { value: 'Easy', label: 'Easy' },
              { value: 'Medium', label: 'Medium' },
              { value: 'Hard', label: 'Hard' },
            ]}
          />
          <Select
            placeholder="Visibility"
            allowClear
            size="small"
            style={{ width: 110 }}
            onChange={setVisFilter}
            options={[
              { value: 'public', label: 'Public' },
              { value: 'private', label: 'Private' },
            ]}
          />
          <span style={{ fontSize: 12, color: 'var(--text-muted)', marginLeft: 'auto' }}>
            {filtered.length} set{filtered.length !== 1 ? 's' : ''}
          </span>
        </div>

        <Table
          columns={columns}
          dataSource={filtered}
          rowKey="id"
          loading={loading}
          size="small"
          pagination={{
            current: currentPage,
            pageSize,
            total: hasMore ? currentPage * pageSize + 1 : currentPage * pageSize,
            onChange: (p, s) => { setCurrentPage(p); setPageSize(s); },
            showSizeChanger: true,
            style: { padding: '8px 16px' },
          }}
        />
      </div>

      <AiGenerationModal
        open={isAiModalVisible}
        onCancel={() => setIsAiModalVisible(false)}
        onSuccess={() => { setIsAiModalVisible(false); fetchSets(currentPage, pageSize); }}
      />

      {/* Create / Edit Modal */}
      <Modal
        title={modalMode === 'create' ? 'Create Vocabulary Set' : 'Edit Vocabulary Set'}
        open={modalOpen}
        onOk={handleModalSubmit}
        onCancel={() => setModalOpen(false)}
        confirmLoading={submitting}
        okText={modalMode === 'create' ? 'Create' : 'Save Changes'}
        width={520}
        destroyOnHidden
      >
        <Form
          form={modalForm}
          layout="vertical"
          style={{ marginTop: 8 }}
          initialValues={
            editingSet
              ? {
                  title: editingSet.title,
                  description: editingSet.description,
                  theme: editingSet.theme,
                  difficultyLevel: editingSet.difficultyLevel?.split(' ')[0] ?? 'Easy',
                  isActive: editingSet.isActive,
                }
              : {
                  difficultyLevel: 'Easy',
                  theme: 'DailyLife',
                  isPublic: true,
                  isActive: true,
                  rewardAssignmentMode: 'AutoAvailable',
                }
          }
        >
          <Form.Item
            label="Biome Background / Cover Image (16:9)"
            extra="Dùng làm ảnh bìa bộ từ và hình nền không gian phiên học LearningSession theo Biome tương ứng."
            style={{ marginBottom: 12 }}
          >
            <Space align="start" wrap>
              <ImageUploader
                value={modalMode === 'edit' ? editingSet?.imageUrl : undefined}
                file={selectedFile}
                onChange={setSelectedFile}
              />
              <Button icon={<ExperimentOutlined />} onClick={() => setAiBgOpen(true)}>
                Generate Biome Background (AI)
              </Button>
            </Space>
          </Form.Item>

          <Form.Item
            name="title"
            label="Title"
            rules={[{ required: true, message: 'Title is required' }, { max: 100 }]}
          >
            <Input maxLength={100} showCount />
          </Form.Item>

          <Form.Item name="description" label="Description">
            <Input.TextArea rows={2} maxLength={300} showCount />
          </Form.Item>

          <Row gutter={12}>
            <Col span={14}>
              <Form.Item name="theme" label="Theme" rules={[{ required: true }]}>
                <Select options={THEME_OPTIONS} showSearch optionFilterProp="label" />
              </Form.Item>
            </Col>
            <Col span={10}>
              <Form.Item name="difficultyLevel" label="Difficulty" rules={[{ required: true }]}>
                <Select options={DIFFICULTY_OPTIONS} />
              </Form.Item>
            </Col>
          </Row>

          <Row gutter={24}>
            {modalMode === 'create' && (
              <Col span={24}>
                <Form.Item
                  name="rewardAssignmentMode"
                  label="Reward Pet Assignment Mode"
                  extra="AutoAvailable works even with fewer than 21 pets in DB; AutoStrict21 enforces the full 10/5/3/2/1 rarity quota."
                >
                  <Select
                    options={[
                      { value: 'AutoAvailable', label: 'AutoAvailable (Recommended for clean/partial DB)' },
                      { value: 'AutoStrict21', label: 'AutoStrict21 (Require full 21 pets: 10C/5U/3R/2E/1L)' },
                      { value: 'Manual', label: 'Manual (Configure reward pets later)' },
                    ]}
                  />
                </Form.Item>
              </Col>
            )}
            {modalMode === 'create' && (
              <Col>
                <Form.Item name="isPublic" label="Public" valuePropName="checked">
                  <Switch />
                </Form.Item>
              </Col>
            )}
            <Col>
              <Form.Item name="isActive" label="Active" valuePropName="checked">
                <Switch />
              </Form.Item>
            </Col>
          </Row>
        </Form>
      </Modal>

      <AiImageGeneratorModal
        open={aiBgOpen}
        onClose={() => setAiBgOpen(false)}
        defaultPrompt={aiBgOpen && modalOpen ? buildSetBiomePrompt() : undefined}
        defaultAspectRatio="16:9"
        referenceHint={aiBgOpen && modalOpen ? getSetBiomeHint() : undefined}
        onUseFile={(file) => {
          setSelectedFile(file);
        }}
      />
    </div>
  );
}

'use client';

import React, { useState, useEffect, useCallback } from 'react';
import {
  Table, Button, Select, Modal, Form, Input, InputNumber, Switch,
  App, Space, Popconfirm, Tag, DatePicker, Row, Col, Alert,
} from 'antd';
import { PlusOutlined, EditOutlined, DeleteOutlined, TeamOutlined, UploadOutlined } from '@ant-design/icons';
import axios from 'axios';
import dayjs from 'dayjs';
import utc from 'dayjs/plugin/utc';
import { authApi, endpoints } from '@/services/api';
import BulkImportModal from '@/components/BulkImportModal';

dayjs.extend(utc);

const QUEST_TYPE_STYLE: Record<string, { color: string; bg: string }> = {
  Learn:         { color: '#0369A1', bg: '#F0F9FF' },
  Review:        { color: '#6D28D9', bg: '#F5F3FF' },
  Accuracy:      { color: '#B45309', bg: '#FFFBEB' },
  Catch:         { color: '#15803D', bg: '#F0FDF4' },
  Pronunciation: { color: '#BE185D', bg: '#FDF2F8' },
};

const ACHIEVEMENT_CONDITION_RULES: Record<string, { progressUnit: string; sourceEventType: string; label: string }> = {
  MasterWords:           { progressUnit: 'LearnedVocabularySense', sourceEventType: 'M04.VocabularySenseFirstLearnedV1',  label: 'Master Words' },
  DailyStreak:           { progressUnit: 'ConsecutiveStudyDay',    sourceEventType: 'M07.StudyDayMaintainedV1',          label: 'Daily Streak' },
  CompletedSet:          { progressUnit: 'CompletedLearningSet',   sourceEventType: 'M03.LearningSetCompletedV1',        label: 'Completed Set' },
  CatchedPets:           { progressUnit: 'AcquiredPet',            sourceEventType: 'M06.PetAcquiredV1',                 label: 'Catched Pets' },
  GymDefeated:           { progressUnit: 'DefeatedGym',            sourceEventType: 'M08.GymFirstDefeatedV1',            label: 'Gym Defeated' },
  PronunciationMastered: { progressUnit: 'QualifiedPronunciation', sourceEventType: 'M05.PronunciationResultReleasedV1', label: 'Pronunciation Mastered' },
};

const VISIBILITY_OPTIONS = [
  { value: 'Public', label: 'Public' },
  { value: 'TeaserUntilUnlocked', label: 'Teaser Until Unlocked' },
  { value: 'SecretUntilUnlocked', label: 'Secret Until Unlocked' },
];

interface LookupItem {
  id: number;
  name: string;
  rarity?: string;
  type?: string;
}

function TypeBadge({ type }: { type: string }) {
  const s = QUEST_TYPE_STYLE[type] ?? { color: 'var(--text-muted)', bg: 'var(--bg-muted)' };
  return (
    <span style={{ fontSize: 11, fontWeight: 600, padding: '2px 7px', borderRadius: 4, color: s.color, background: s.bg }}>
      {type}
    </span>
  );
}

type TabKey = 'quests' | 'achievements';

interface QuestAchievementModalBodyProps {
  activeTab: TabKey;
  editingQuest: any;
  editingAchievement: any;
  itemsCatalog: LookupItem[];
  petsCatalog: LookupItem[];
  onCancel: () => void;
  onSaved: () => void;
}

function QuestAchievementModalBody({
  activeTab,
  editingQuest,
  editingAchievement,
  itemsCatalog,
  petsCatalog,
  onCancel,
  onSaved,
}: QuestAchievementModalBodyProps) {
  const [form] = Form.useForm();
  const { message } = App.useApp();
  const [rewardTypeValue, setRewardTypeValue] = useState<string>(editingQuest?.rewardType ?? 'XP');
  const [submitting, setSubmitting] = useState(false);

  const visibilityWatch = Form.useWatch('visibility', form);
  const seasonCodeWatch = Form.useWatch('seasonCode', form);
  const isEditing = Boolean(editingQuest || editingAchievement);

  const handleAchievementConditionChange = (conditionType: string) => {
    const rule = ACHIEVEMENT_CONDITION_RULES[conditionType];
    if (rule) {
      form.setFieldsValue({
        progressUnit: rule.progressUnit,
        sourceEventType: rule.sourceEventType,
      });
    }
  };

  const handleSubmit = async (values: any) => {
    setSubmitting(true);
    try {
      if (activeTab === 'quests') {
        if (editingQuest) {
          await authApi.put(`${endpoints.adminQuests}/${editingQuest.id}`, values);
          message.success('Quest updated');
        } else {
          await authApi.post(endpoints.adminQuests, values);
          message.success('Quest created');
        }
      } else {
        const hasSeason = Boolean(values.seasonCode?.trim());
        const payload = {
          name: values.name?.trim(),
          description: values.description?.trim() || null,
          learningValue: values.learningValue?.trim(),
          conditionType: values.conditionType,
          conditionValue: values.conditionValue,
          tierGroupCode: values.tierGroupCode?.trim(),
          tierOrder: values.tierOrder ?? 1,
          sourceEventType: values.sourceEventType,
          progressUnit: values.progressUnit,
          effectiveFromUtc: (values.effectiveFromUtc ?? dayjs.utc()).utc().toISOString(),
          effectiveUntilUtc: values.effectiveUntilUtc ? values.effectiveUntilUtc.utc().toISOString() : null,
          visibility: values.visibility ?? 'Public',
          hiddenHint: values.visibility === 'TeaserUntilUnlocked' ? values.hiddenHint?.trim() : null,
          seasonCode: hasSeason ? values.seasonCode.trim() : null,
          rewardClaimUntilUtc: hasSeason && values.rewardClaimUntilUtc ? values.rewardClaimUntilUtc.utc().toISOString() : null,
          rewardPackageCode: values.rewardPackageCode?.trim(),
          definitionVersion: values.definitionVersion?.trim(),
          rewardItemId: null,
          rewardXp: 0,
        };
        if (editingAchievement) {
          await authApi.put(`${endpoints.adminAchievements}/${editingAchievement.id}`, payload);
          message.success('Achievement updated');
        } else {
          await authApi.post(endpoints.adminAchievements, payload);
          message.success('Achievement created');
        }
      }
      onSaved();
    } catch (err: unknown) {
      let errMsg = 'Failed to save';
      if (axios.isAxiosError(err)) {
        const d = err.response?.data as { detail?: string; message?: string; Message?: string; title?: string } | string | undefined;
        errMsg = typeof d === 'string' ? d : d?.detail || d?.message || d?.Message || d?.title || errMsg;
      }
      message.error(errMsg);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Form
      form={form}
      layout="vertical"
      onFinish={handleSubmit}
      style={{ marginTop: 16 }}
      initialValues={
        activeTab === 'quests'
          ? editingQuest
            ? {
                title: editingQuest.title,
                description: editingQuest.description,
                questType: editingQuest.questType,
                targetValue: editingQuest.targetValue,
                rewardType: editingQuest.rewardType,
                rewardValue: editingQuest.rewardValue,
                rewardReferenceId: editingQuest.rewardReferenceId,
                isActive: editingQuest.isActive,
              }
            : { questType: 'Learn', rewardType: 'XP', targetValue: 5, rewardValue: 50 }
          : editingAchievement
            ? (() => {
                const cond = editingAchievement.conditionType ?? 'MasterWords';
                const rule = ACHIEVEMENT_CONDITION_RULES[cond] ?? ACHIEVEMENT_CONDITION_RULES.MasterWords;
                return {
                  name: editingAchievement.name,
                  description: editingAchievement.description,
                  learningValue: editingAchievement.learningValue,
                  conditionType: cond,
                  conditionValue: editingAchievement.conditionValue,
                  tierGroupCode: editingAchievement.tierGroupCode,
                  tierOrder: editingAchievement.tierOrder ?? 1,
                  progressUnit: editingAchievement.progressUnit ?? rule.progressUnit,
                  sourceEventType: editingAchievement.sourceEventType ?? rule.sourceEventType,
                  effectiveFromUtc: editingAchievement.effectiveFromUtc ? dayjs.utc(editingAchievement.effectiveFromUtc) : dayjs.utc(),
                  effectiveUntilUtc: editingAchievement.effectiveUntilUtc ? dayjs.utc(editingAchievement.effectiveUntilUtc) : null,
                  visibility: editingAchievement.visibility ?? 'Public',
                  hiddenHint: editingAchievement.hiddenHint,
                  seasonCode: editingAchievement.seasonCode,
                  rewardClaimUntilUtc: editingAchievement.rewardClaimUntilUtc ? dayjs.utc(editingAchievement.rewardClaimUntilUtc) : null,
                  rewardPackageCode: editingAchievement.rewardPackageCode ?? 'REWARD_PKG_DEFAULT',
                  definitionVersion: editingAchievement.definitionVersion ?? '1.0.0',
                };
              })()
            : {
                conditionType: 'MasterWords',
                conditionValue: 10,
                progressUnit: ACHIEVEMENT_CONDITION_RULES.MasterWords.progressUnit,
                sourceEventType: ACHIEVEMENT_CONDITION_RULES.MasterWords.sourceEventType,
                tierGroupCode: 'MASTERY_WORDS',
                tierOrder: 1,
                visibility: 'Public',
                effectiveFromUtc: dayjs.utc(),
                rewardPackageCode: 'REWARD_PKG_DEFAULT',
                definitionVersion: '1.0.0',
              }
      }
    >
      {activeTab === 'quests' ? (
        <>
          <Form.Item name="title" label="Quest Title" rules={[{ required: true }]}><Input /></Form.Item>
          <Form.Item name="description" label="Description"><Input.TextArea rows={2} /></Form.Item>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="questType" label="Type" rules={[{ required: true }]}>
                <Select
                  options={[
                    { value: 'Learn', label: 'Learn Words' },
                    { value: 'Review', label: 'Review Words' },
                    { value: 'Accuracy', label: 'Accuracy' },
                    { value: 'Catch', label: 'Catch Pets' },
                    { value: 'Pronunciation', label: 'Pronunciation' },
                  ]}
                />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="targetValue" label="Target Value" rules={[{ required: true }]}>
                <InputNumber style={{ width: '100%' }} min={1} />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="rewardType" label="Reward Type" rules={[{ required: true }]}>
                <Select
                  onChange={(v) => { setRewardTypeValue(v); form.setFieldValue('rewardReferenceId', undefined); }}
                  options={[
                    { value: 'XP', label: 'XP' },
                    { value: 'AP', label: 'AP' },
                    { value: 'Item', label: 'Item' },
                    { value: 'Pet', label: 'Pet' },
                  ]}
                />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="rewardValue" label="Reward Value" rules={[{ required: true }]}>
                <InputNumber style={{ width: '100%' }} min={1} />
              </Form.Item>
            </Col>
          </Row>
          {(rewardTypeValue === 'Item' || rewardTypeValue === 'Pet') && (
            <Form.Item name="rewardReferenceId" label={`Select ${rewardTypeValue}`} rules={[{ required: true }]}>
              <Select
                showSearch
                placeholder={`Select ${rewardTypeValue.toLowerCase()}...`}
                optionFilterProp="label"
                options={(rewardTypeValue === 'Item' ? itemsCatalog : petsCatalog).map((entry) => ({
                  value: entry.id,
                  label: `${entry.name} (#${entry.id}${entry.rarity ? ` · ${entry.rarity}` : entry.type ? ` · ${entry.type}` : ''})`,
                }))}
              />
            </Form.Item>
          )}
          {isEditing && (
            <Form.Item name="isActive" label="Active" valuePropName="checked"><Switch /></Form.Item>
          )}
        </>
      ) : (
        <>
          <Alert
            type="info"
            showIcon
            style={{ marginBottom: 12, fontSize: 12 }}
            title="Follows LongTermAchievementDefinitionPolicy: ProgressUnit and SourceEventType are mapped automatically from ConditionType; codes use UPPERCASE (A-Z, 0-9, _, :, -)."
          />
          <Row gutter={12}>
            <Col span={14}>
              <Form.Item name="name" label="Achievement Name" rules={[{ required: true, max: 200 }]}><Input /></Form.Item>
            </Col>
            <Col span={10}>
              <Form.Item
                name="definitionVersion"
                label="Definition Version"
                rules={[
                  { required: true },
                  { pattern: /^[0-9]+\.[0-9]+(?:\.[0-9]+)?$/, message: 'Format e.g. 1.0.0' },
                ]}
              >
                <Input placeholder="1.0.0" />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="learningValue" label="Learning Value (learning objective)" rules={[{ required: true, max: 300 }]}>
            <Input placeholder="e.g. Master 50 core vocabulary senses across study sessions" />
          </Form.Item>
          <Form.Item name="description" label="Description"><Input.TextArea rows={2} /></Form.Item>
          <Row gutter={12}>
            <Col span={8}>
              <Form.Item name="conditionType" label="Condition Type" rules={[{ required: true }]}>
                <Select
                  onChange={handleAchievementConditionChange}
                  options={Object.entries(ACHIEVEMENT_CONDITION_RULES).map(([k, v]) => ({
                    value: k,
                    label: v.label,
                  }))}
                />
              </Form.Item>
            </Col>
            <Col span={6}>
              <Form.Item name="conditionValue" label="Target" rules={[{ required: true }]}>
                <InputNumber style={{ width: '100%' }} min={1} />
              </Form.Item>
            </Col>
            <Col span={6}>
              <Form.Item name="tierGroupCode" label="Tier Group Code" rules={[{ required: true, max: 100 }]}>
                <Input placeholder="MASTERY_WORDS" />
              </Form.Item>
            </Col>
            <Col span={4}>
              <Form.Item name="tierOrder" label="Tier Order" rules={[{ required: true }]}>
                <InputNumber style={{ width: '100%' }} min={1} />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="progressUnit" label="Progress Unit (Auto)" rules={[{ required: true }]}>
                <Input readOnly />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="sourceEventType" label="Source Event (Auto)" rules={[{ required: true }]}>
                <Input readOnly />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item
                name="rewardPackageCode"
                label="Reward Package Code"
                rules={[
                  { required: true },
                  { pattern: /^[A-Z][A-Z0-9_:-]{2,99}$/, message: 'Must match ^[A-Z][A-Z0-9_:-]{2,99}$' },
                ]}
              >
                <Input placeholder="REWARD_PKG_DEFAULT" />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="visibility" label="Visibility" rules={[{ required: true }]}>
                <Select options={VISIBILITY_OPTIONS} />
              </Form.Item>
            </Col>
          </Row>
          {visibilityWatch === 'TeaserUntilUnlocked' && (
            <Form.Item name="hiddenHint" label="Hidden Hint (required for Teaser)" rules={[{ required: true, max: 300 }]}>
              <Input placeholder="Hint displayed before unlocking" />
            </Form.Item>
          )}
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="effectiveFromUtc" label="Effective From (UTC)" rules={[{ required: true }]}>
                <DatePicker showTime style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item
                name="seasonCode"
                label="Season Code (optional)"
                rules={[{ pattern: /^[A-Z][A-Z0-9_:-]{2,99}$/, message: 'Must match ^[A-Z][A-Z0-9_:-]{2,99}$' }]}
              >
                <Input placeholder="e.g. SPRING_2026" allowClear />
              </Form.Item>
            </Col>
          </Row>
          {(seasonCodeWatch && seasonCodeWatch.trim().length > 0) && (
            <Row gutter={12}>
              <Col span={12}>
                <Form.Item name="effectiveUntilUtc" label="Season End (UTC)" rules={[{ required: true }]}>
                  <DatePicker showTime style={{ width: '100%' }} />
                </Form.Item>
              </Col>
              <Col span={12}>
                <Form.Item name="rewardClaimUntilUtc" label="Reward Claim Deadline (UTC)" rules={[{ required: true }]}>
                  <DatePicker showTime style={{ width: '100%' }} />
                </Form.Item>
              </Col>
            </Row>
          )}
        </>
      )}
      <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8, marginTop: 16 }}>
        <Button onClick={onCancel} disabled={submitting}>Cancel</Button>
        <Button type="primary" htmlType="submit" loading={submitting}>
          {isEditing ? 'Save' : 'Create'}
        </Button>
      </div>
    </Form>
  );
}

export default function QuestsPage() {
  const [activeTab, setActiveTab] = useState<TabKey>('quests');
  const [quests, setQuests] = useState<any[]>([]);
  const [achievements, setAchievements] = useState<any[]>([]);
  const [itemsCatalog, setItemsCatalog] = useState<LookupItem[]>([]);
  const [petsCatalog, setPetsCatalog] = useState<LookupItem[]>([]);
  const [statusFilter, setStatusFilter] = useState<string>('all');
  const [loading, setLoading] = useState(false);
  const [initializingUsers, setInitializingUsers] = useState(false);
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [bulkOpen, setBulkOpen] = useState(false);
  const [editingQuest, setEditingQuest] = useState<any>(null);
  const [editingAchievement, setEditingAchievement] = useState<any>(null);
  const { message } = App.useApp();

  const fetchData = useCallback(async () => {
    setLoading(true);
    try {
      if (activeTab === 'quests') {
        const params = statusFilter === 'all' ? undefined : { isActive: statusFilter === 'active' };
        const res = await authApi.get(endpoints.adminQuests, { params });
        setQuests(res.data);
      } else {
        const res = await authApi.get(endpoints.adminAchievements, { params: { page: 1, size: 100 } });
        setAchievements(res.data);
      }
    } catch { message.error('Failed to fetch data'); }
    finally { setLoading(false); }
  }, [activeTab, statusFilter, message]);

  const fetchLookups = useCallback(async () => {
    try {
      const [itemsRes, petsRes] = await Promise.all([
        authApi.get<LookupItem[]>(endpoints.items),
        authApi.get<LookupItem[]>(endpoints.adminPets, { params: { pageSize: 500 } }),
      ]);
      setItemsCatalog(Array.isArray(itemsRes.data) ? itemsRes.data : []);
      setPetsCatalog(Array.isArray(petsRes.data) ? petsRes.data : []);
    } catch { /* silent */ }
  }, []);

  useEffect(() => { fetchData(); }, [fetchData]);
  useEffect(() => { fetchLookups(); }, [fetchLookups]);

  const openCreate = () => {
    setEditingQuest(null);
    setEditingAchievement(null);
    setIsModalOpen(true);
  };

  const openEditQuest = (record: any) => {
    setEditingQuest(record);
    setEditingAchievement(null);
    setIsModalOpen(true);
  };

  const openEditAchievement = (record: any) => {
    setEditingAchievement(record);
    setEditingQuest(null);
    setIsModalOpen(true);
  };

  const handleInitializeUsersAchievements = async () => {
    setInitializingUsers(true);
    try {
      const res = await authApi.post<{ initializedUsers: number }>(endpoints.adminAchievementsInitializeUsers);
      message.success(`Initialized achievements for ${res.data?.initializedUsers ?? 0} user(s).`);
    } catch {
      message.error('Failed to initialize user achievements');
    } finally {
      setInitializingUsers(false);
    }
  };

  const handleDeleteQuest = async (id: number) => {
    try {
      await authApi.delete(`${endpoints.adminQuests}/${id}`);
      message.success('Quest deleted');
      fetchData();
    } catch { message.error('Failed to delete quest'); }
  };

  const handleDeleteAchievement = async (id: number) => {
    try {
      await authApi.delete(`${endpoints.adminAchievements}/${id}`);
      message.success('Achievement deleted');
      fetchData();
    } catch { message.error('Failed to delete achievement'); }
  };

  const toggleQuest = async (id: number) => {
    try {
      await authApi.patch(`${endpoints.adminQuests}/${id}/toggle`);
      fetchData();
    } catch { message.error('Failed to update'); }
  };

  const questColumns = [
    { title: 'Quest Title', dataIndex: 'title', key: 'title', render: (v: string) => <span style={{ fontWeight: 500, fontSize: 13 }}>{v}</span> },
    { title: 'Type', dataIndex: 'questType', key: 'questType', width: 120, render: (v: string) => <TypeBadge type={v} /> },
    { title: 'Target', dataIndex: 'targetValue', key: 'targetValue', width: 70, render: (v: number) => <span style={{ fontSize: 12, color: 'var(--text-muted)', fontVariantNumeric: 'tabular-nums' }}>{v}</span> },
    { title: 'Reward Type', dataIndex: 'rewardType', key: 'rewardType', width: 100, render: (v: string) => <TypeBadge type={v} /> },
    { title: 'Reward', dataIndex: 'rewardValue', key: 'rewardValue', width: 80, render: (v: number) => <span style={{ fontSize: 12, fontVariantNumeric: 'tabular-nums' }}>{v}</span> },
    { title: 'Ref ID', dataIndex: 'rewardReferenceId', key: 'rewardReferenceId', width: 70, render: (v: number) => <span style={{ fontSize: 12 }}>{v ?? '—'}</span> },
    {
      title: 'Active',
      dataIndex: 'isActive',
      key: 'isActive',
      width: 70,
      render: (v: boolean, record: any) => (
        <Switch checked={v} size="small" onChange={() => toggleQuest(record.id)} />
      ),
    },
    {
      title: '',
      key: 'actions',
      width: 90,
      render: (_: any, record: any) => (
        <Space size={4}>
          <Button size="small" icon={<EditOutlined />} onClick={() => openEditQuest(record)} />
          <Popconfirm title="Delete this quest?" okText="Delete" okButtonProps={{ danger: true }} onConfirm={() => handleDeleteQuest(record.id)}>
            <Button size="small" danger icon={<DeleteOutlined />} />
          </Popconfirm>
        </Space>
      ),
    },
  ];

  const achievementColumns = [
    {
      title: 'Achievement',
      dataIndex: 'name',
      key: 'name',
      render: (v: string, r: any) => (
        <div>
          <div style={{ fontWeight: 500, fontSize: 13 }}>{v}</div>
          <div style={{ fontSize: 11, color: 'var(--text-muted)' }}>{r.learningValue}</div>
        </div>
      ),
    },
    {
      title: 'Tier',
      key: 'tier',
      width: 140,
      render: (_: unknown, r: any) => (
        <span style={{ fontSize: 12 }}>
          <Tag>{r.tierGroupCode ?? '—'}</Tag> #{r.tierOrder ?? 1}
        </span>
      ),
    },
    { title: 'Condition', dataIndex: 'conditionType', key: 'conditionType', width: 150, render: (v: string) => <TypeBadge type={v} /> },
    { title: 'Target', dataIndex: 'conditionValue', key: 'conditionValue', width: 70, render: (v: number) => <span style={{ fontSize: 12, fontVariantNumeric: 'tabular-nums' }}>{v}</span> },
    { title: 'Package', dataIndex: 'rewardPackageCode', key: 'rewardPackageCode', width: 160, render: (v: string) => <code style={{ fontSize: 11 }}>{v || '—'}</code> },
    { title: 'Ver', dataIndex: 'definitionVersion', key: 'definitionVersion', width: 70, render: (v: string) => <span style={{ fontSize: 12 }}>{v || '—'}</span> },
    {
      title: '',
      key: 'actions',
      width: 90,
      render: (_: any, record: any) => (
        <Space size={4}>
          <Button size="small" icon={<EditOutlined />} onClick={() => openEditAchievement(record)} />
          <Popconfirm title="Delete this achievement?" okText="Delete" okButtonProps={{ danger: true }} onConfirm={() => handleDeleteAchievement(record.id)}>
            <Button size="small" danger icon={<DeleteOutlined />} />
          </Popconfirm>
        </Space>
      ),
    },
  ];

  const tabs: { key: TabKey; label: string }[] = [
    { key: 'quests', label: 'Daily Quests' },
    { key: 'achievements', label: 'Achievements' },
  ];

  const isEditing = editingQuest || editingAchievement;
  const modalTitle = isEditing
    ? `Edit ${activeTab === 'quests' ? 'Quest' : 'Achievement'}`
    : `Create ${activeTab === 'quests' ? 'Quest' : 'Achievement'}`;

  return (
    <div>
      {/* Page Header */}
      <div className="page-header">
        <div>
          <h1 className="page-title">Quests & Achievements</h1>
          <p className="page-subtitle">Configure daily quests and long-term achievement milestones.</p>
        </div>
        <Space size={8}>
          {activeTab === 'achievements' && (
            <Popconfirm
              title="Initialize achievement trackers for all existing users?"
              onConfirm={handleInitializeUsersAchievements}
              okText="Initialize"
            >
              <Button size="small" icon={<TeamOutlined />} loading={initializingUsers}>
                Initialize Users
              </Button>
            </Popconfirm>
          )}
          <Button size="small" icon={<UploadOutlined />} onClick={() => setBulkOpen(true)}>
            Bulk Import {activeTab === 'quests' ? 'Quests' : 'Achievements'}
          </Button>
          <Button
            type="primary"
            size="small"
            icon={<PlusOutlined />}
            onClick={openCreate}
          >
            Create {activeTab === 'quests' ? 'Quest' : 'Achievement'}
          </Button>
        </Space>
      </div>

      {/* Tabs + Filters */}
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 12 }}>
        <div style={{ display: 'flex', gap: 4 }}>
          {tabs.map(tab => (
            <button
              key={tab.key}
              onClick={() => setActiveTab(tab.key)}
              style={{
                padding: '5px 14px',
                borderRadius: 6,
                border: activeTab === tab.key ? '1px solid var(--accent-border)' : '1px solid var(--border)',
                background: activeTab === tab.key ? 'var(--accent-subtle)' : 'var(--bg-surface)',
                color: activeTab === tab.key ? 'var(--accent)' : 'var(--text-secondary)',
                fontWeight: activeTab === tab.key ? 600 : 400,
                fontSize: 13,
                cursor: 'pointer',
                transition: 'all 0.15s',
              }}
            >
              {tab.label}
            </button>
          ))}
        </div>
        {activeTab === 'quests' && (
          <Select
            size="small"
            value={statusFilter}
            onChange={setStatusFilter}
            style={{ width: 130 }}
            options={[
              { value: 'all', label: 'All Quests' },
              { value: 'active', label: 'Active Only' },
              { value: 'inactive', label: 'Inactive Only' },
            ]}
          />
        )}
      </div>

      {/* Table */}
      <div style={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 8, overflow: 'hidden' }}>
        <Table
          dataSource={activeTab === 'quests' ? quests : achievements}
          columns={activeTab === 'quests' ? questColumns : achievementColumns}
          rowKey="id"
          loading={loading}
          size="small"
          pagination={{ pageSize: 15, style: { padding: '8px 16px' } }}
        />
      </div>

      {/* Create/Edit Modal */}
      <Modal
        title={modalTitle}
        open={isModalOpen}
        onCancel={() => { setIsModalOpen(false); setEditingQuest(null); setEditingAchievement(null); }}
        footer={null}
        width={activeTab === 'achievements' ? 680 : 460}
        destroyOnHidden
      >
        {isModalOpen && (
          <QuestAchievementModalBody
            activeTab={activeTab}
            editingQuest={editingQuest}
            editingAchievement={editingAchievement}
            itemsCatalog={itemsCatalog}
            petsCatalog={petsCatalog}
            onCancel={() => { setIsModalOpen(false); setEditingQuest(null); setEditingAchievement(null); }}
            onSaved={() => {
              setIsModalOpen(false);
              setEditingQuest(null);
              setEditingAchievement(null);
              fetchData();
            }}
          />
        )}
      </Modal>

      <BulkImportModal
        open={bulkOpen}
        onClose={() => setBulkOpen(false)}
        title={activeTab === 'quests' ? 'Bulk Import Daily Quests' : 'Bulk Import Achievements'}
        subtitle={
          activeTab === 'quests'
            ? 'QuestType: Learn, Review, Accuracy, Catch, Pronunciation | RewardType: XP, AP, Item, Pet.'
            : 'ProgressUnit & SourceEventType are auto-mapped from ConditionType when autoMapProgressRule is true.'
        }
        templateFilePrefix={activeTab === 'quests' ? 'wordsoul-daily-quests' : 'wordsoul-achievements'}
        csvSchema={
          activeTab === 'quests'
            ? { numericFields: ['targetValue', 'rewardValue', 'rewardReferenceId'] }
            : {
                numericFields: ['conditionValue', 'tierOrder'],
                booleanFields: ['autoMapProgressRule'],
              }
        }
        sampleRows={
          activeTab === 'quests'
            ? [
                {
                  title: 'Learn 5 New Words',
                  description: 'Complete at least 5 new vocabulary cards today.',
                  questType: 'Learn',
                  targetValue: 5,
                  rewardType: 'XP',
                  rewardValue: 50,
                },
                {
                  title: 'Review 10 Cards',
                  description: 'Complete 10 spaced-repetition review questions.',
                  questType: 'Review',
                  targetValue: 10,
                  rewardType: 'AP',
                  rewardValue: 20,
                },
              ]
            : [
                {
                  name: 'First 10 Words',
                  description: 'Learn your first 10 words cleanly.',
                  learningValue: 'Build initial active vocabulary foundation.',
                  conditionType: 'MasterWords',
                  conditionValue: 10,
                  tierGroupCode: 'MASTERY_WORDS',
                  tierOrder: 1,
                  autoMapProgressRule: true,
                  visibility: 'Public',
                  rewardPackageCode: 'REWARD_PKG_TIER1',
                  definitionVersion: '1.0.0',
                },
              ]
        }
        onSubmitBulk={async (rows, dryRun) => {
          if (activeTab === 'quests') {
            const { data } = await authApi.post(endpoints.adminQuestsBulk, { quests: rows, dryRun });
            return data;
          }
          const { data } = await authApi.post(endpoints.adminAchievementsBulk, { achievements: rows, dryRun });
          return data;
        }}
        onSuccess={() => fetchData()}
      />
    </div>
  );
}



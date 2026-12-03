'use client';

import React, { useState, useEffect, useCallback, useRef } from 'react';
import {
  Alert, App, Button, Col, Form, Input, InputNumber, Modal, Popconfirm,
  Row, Select, Space, Switch, Table, Tag,
} from 'antd';
import {
  DeleteOutlined, EditOutlined, PlusOutlined, RobotOutlined, UploadOutlined,
} from '@ant-design/icons';
import axios from 'axios';
import { authApi, endpoints } from '@/services/api';
import BulkImportModal from '@/components/BulkImportModal';

interface PetLookup {
  id: number;
  name: string;
  rarity: string;
  isActive?: boolean;
  imageUrl?: string;
}

interface AdminGymLeaderPet {
  id: number;
  slotIndex?: number;
  nickname?: string;
  level: number;
  botAccuracy: number;
  botAvgResponseMs: number;
  pet?: PetLookup;
}

interface AdminGymLeader {
  id: number;
  gymOrder: number;
  name: string;
  title?: string;
  description: string;
  badgeName?: string;
  avatarUrl?: string;
  badgeImageUrl?: string;
  theme?: string;
  requiredCefrLevel?: string;
  xpThreshold: number;
  vocabThreshold?: number;
  requiredLevel?: number;
  requiredSrsMasteredWords?: number;
  prerequisiteRoomId?: number | null;
  isActive: boolean;
  xpReward?: number;
  questionCount?: number;
  gymLeaderPets: AdminGymLeaderPet[];
}

interface PetSlotForm {
  petId?: number;
  nickname?: string;
  level: number;
  botAccuracy: number;
  botAvgResponseMs: number;
}

const THEMES = [
  'DailyLife', 'Nature', 'Food', 'Weather', 'Technology', 'Travel', 'Health',
  'Sports', 'Business', 'Science', 'Art', 'Communication', 'Mystery', 'Dark',
  'Academic', 'Challenge', 'TrapWords', 'System', 'Custom',
];
const CEFR_LEVELS = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];

function extractApiError(err: unknown, fallback: string): string {
  if (axios.isAxiosError(err)) {
    const d = err.response?.data as { message?: string; Message?: string; code?: string; Code?: string; detail?: string } | string | undefined;
    if (typeof d === 'string') return d;
    if (d?.message || d?.Message) return d.message ?? d.Message!;
    if (d?.detail) return d.detail;
    if (d?.code || d?.Code) return d.code ?? d.Code!;
  }
  return fallback;
}

export default function GymsPage() {
  const [gyms, setGyms] = useState<AdminGymLeader[]>([]);
  const [pets, setPets] = useState<PetLookup[]>([]);
  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);

  // Create / Edit modal
  const [modalOpen, setModalOpen] = useState(false);
  const [editingGym, setEditingGym] = useState<AdminGymLeader | null>(null);
  const [form] = Form.useForm();

  // Boss pets (3 slots) modal
  const [petsModalOpen, setPetsModalOpen] = useState(false);
  const [petsTargetGym, setPetsTargetGym] = useState<AdminGymLeader | null>(null);
  const [slots, setSlots] = useState<PetSlotForm[]>([
    { level: 10, botAccuracy: 0.65, botAvgResponseMs: 5000 },
    { level: 12, botAccuracy: 0.70, botAvgResponseMs: 4500 },
    { level: 15, botAccuracy: 0.75, botAvgResponseMs: 4000 },
  ]);
  const [activateIfReady, setActivateIfReady] = useState(true);
  const [savingPets, setSavingPets] = useState(false);

  // Bulk modal
  const [bulkOpen, setBulkOpen] = useState(false);
  const handledDeepLinkRef = useRef(false);

  const { message } = App.useApp();

  const fetchData = useCallback(async () => {
    setLoading(true);
    try {
      const [gymsRes, petsRes] = await Promise.all([
        authApi.get<AdminGymLeader[]>(endpoints.adminGyms),
        authApi.get<PetLookup[]>(endpoints.adminPets, { params: { pageSize: 500 } }),
      ]);
      const gymList = Array.isArray(gymsRes.data) ? gymsRes.data : [];
      setGyms(gymList);
      setPets(Array.isArray(petsRes.data) ? petsRes.data : []);

      if (!handledDeepLinkRef.current && typeof window !== 'undefined') {
        const params = new URLSearchParams(window.location.search);
        const editIdParam = params.get('editId');
        const editPetsIdParam = params.get('editPetsId');
        if (editIdParam || editPetsIdParam) {
          handledDeepLinkRef.current = true;
          if (editPetsIdParam) {
            const target = gymList.find(g => g.id === Number(editPetsIdParam));
            if (target) {
              setPetsTargetGym(target);
              const existing = target.gymLeaderPets ?? [];
              const nextSlots: PetSlotForm[] = [0, 1, 2].map(idx => {
                const match = existing.find((gp, i) => (gp.slotIndex ?? i) === idx) ?? existing[idx];
                return {
                  petId: match?.pet?.id,
                  nickname: match?.nickname ?? '',
                  level: match?.level ?? 10 + idx * 2,
                  botAccuracy: match?.botAccuracy ?? 0.65 + idx * 0.05,
                  botAvgResponseMs: match?.botAvgResponseMs ?? 5000 - idx * 500,
                };
              });
              setSlots(nextSlots);
              setActivateIfReady(true);
              setPetsModalOpen(true);
            }
          } else if (editIdParam) {
            const target = gymList.find(g => g.id === Number(editIdParam));
            if (target) {
              setEditingGym(target);
              setModalOpen(true);
            }
          }
          window.history.replaceState(null, '', '/gyms');
        }
      }
    } catch {
      message.error('Failed to fetch gyms');
    } finally {
      setLoading(false);
    }
  }, [message]);

  useEffect(() => { fetchData(); }, [fetchData]);

  const activePets = pets.filter(p => p.isActive !== false);

  const openCreate = () => {
    setEditingGym(null);
    setModalOpen(true);
  };

  const openEdit = (record: AdminGymLeader) => {
    setEditingGym(record);
    setModalOpen(true);
  };

  const openPetsModal = (record: AdminGymLeader) => {
    setPetsTargetGym(record);
    const existing = record.gymLeaderPets ?? [];
    const nextSlots: PetSlotForm[] = [0, 1, 2].map(idx => {
      const match = existing.find((gp, i) => (gp.slotIndex ?? i) === idx) ?? existing[idx];
      return {
        petId: match?.pet?.id,
        nickname: match?.nickname ?? '',
        level: match?.level ?? 10 + idx * 2,
        botAccuracy: match?.botAccuracy ?? 0.65 + idx * 0.05,
        botAvgResponseMs: match?.botAvgResponseMs ?? 5000 - idx * 500,
      };
    });
    setSlots(nextSlots);
    setActivateIfReady(true);
    setPetsModalOpen(true);
  };

  const handleSaveGym = async (values: Record<string, unknown>) => {
    setSaving(true);
    try {
      if (!editingGym) {
        await authApi.post(endpoints.adminGyms, {
          gymOrder: values.gymOrder,
          name: values.name,
          title: values.title,
          description: values.description,
          badgeName: values.badgeName,
          avatarUrl: (values.avatarUrl as string | undefined)?.trim() || null,
          badgeImageUrl: (values.badgeImageUrl as string | undefined)?.trim() || null,
          theme: values.theme,
          requiredCefrLevel: values.requiredCefrLevel,
          xpThreshold: values.xpThreshold ?? 0,
          vocabThreshold: values.vocabThreshold ?? 0,
          requiredLevel: values.requiredLevel ?? 1,
          requiredSrsMasteredWords: values.requiredSrsMasteredWords ?? 0,
          prerequisiteGymLeaderId: values.prerequisiteRoomId ?? null,
          isActive: Boolean(values.isActive),
          requiredMemoryState: 'Learning',
          xpReward: values.xpReward ?? 200,
          questionCount: values.questionCount ?? 10,
          cooldownHours: values.cooldownHours ?? 12,
          pets: [],
        });
        message.success('Gym created. Next, assign 3 boss pets to activate it.');
      } else {
        const nextPrereq = (values.prerequisiteRoomId as number | undefined) ?? null;
        const nextActive = Boolean(values.isActive);
        if (nextPrereq !== (editingGym.prerequisiteRoomId ?? null) || nextActive !== editingGym.isActive) {
          await authApi.put(`${endpoints.adminGyms}/${editingGym.id}/dependency`, {
            prerequisiteRoomId: nextPrereq,
            isActive: nextActive,
          });
        }
        await authApi.put(endpoints.adminGymDetail(editingGym.id), {
          name: values.name,
          title: values.title,
          badgeName: values.badgeName,
          avatarUrl: (values.avatarUrl as string | undefined)?.trim() || null,
          badgeImageUrl: (values.badgeImageUrl as string | undefined)?.trim() || null,
          theme: values.theme,
          requiredCefrLevel: values.requiredCefrLevel,
          gymOrder: values.gymOrder,
          description: values.description,
          xpThreshold: values.xpThreshold ?? 0,
          vocabThreshold: values.vocabThreshold ?? 0,
          requiredLevel: values.requiredLevel ?? 1,
          requiredSrsMasteredWords: values.requiredSrsMasteredWords ?? 0,
          xpReward: values.xpReward ?? 200,
          questionCount: values.questionCount ?? 10,
          cooldownHours: values.cooldownHours ?? 12,
          aiReactionTimeMs: values.aiReactionTimeMs ?? 5000,
          botAccuracy: values.botAccuracy ?? 0.65,
          isActive: nextActive,
        });
        message.success('Gym updated');
      }
      setModalOpen(false);
      await fetchData();
    } catch (err) {
      message.error(extractApiError(err, 'Failed to save gym'));
    } finally {
      setSaving(false);
    }
  };

  const handleSaveBossPets = async () => {
    if (!petsTargetGym) return;
    if (slots.some(s => !s.petId)) {
      message.error('Please select a pet for all 3 boss slots (0, 1, and 2).');
      return;
    }

    setSavingPets(true);
    try {
      await authApi.put(endpoints.adminGymPets(petsTargetGym.id), {
        pets: slots.map((s, idx) => ({
          slotIndex: idx,
          petId: s.petId,
          nickname: s.nickname?.trim() || null,
          level: s.level,
          botAccuracy: s.botAccuracy,
          botAvgResponseMs: s.botAvgResponseMs,
        })),
        activateIfReady,
      });
      message.success('Saved 3 boss pets lineup');
      setPetsModalOpen(false);
      await fetchData();
    } catch (err) {
      message.error(extractApiError(err, 'Failed to save boss pets'));
    } finally {
      setSavingPets(false);
    }
  };

  const handleDeleteOrDeactivate = async (record: AdminGymLeader) => {
    try {
      const { data } = await authApi.delete<{ deleted: boolean; deactivated: boolean }>(endpoints.adminGymDetail(record.id));
      message.success(data?.deleted ? `Deleted "${record.name}"` : `Deactivated "${record.name}" (battle history preserved)`);
      await fetchData();
    } catch (err) {
      message.error(extractApiError(err, 'Failed to delete gym'));
    }
  };

  const columns = [
    {
      title: '#',
      dataIndex: 'gymOrder',
      width: 52,
      render: (order: number) => <span style={{ fontWeight: 600 }}>#{order}</span>,
    },
    {
      title: 'Gym Name',
      key: 'name',
      render: (_: unknown, r: AdminGymLeader) => (
        <div>
          <div style={{ fontWeight: 600, fontSize: 13 }}>{r.name}</div>
          <div style={{ fontSize: 11, color: 'var(--text-muted)' }}>{r.title || r.badgeName || '—'}</div>
        </div>
      ),
    },
    {
      title: 'Boss Pets',
      key: 'petsReady',
      width: 120,
      render: (_: unknown, r: AdminGymLeader) => {
        const count = r.gymLeaderPets?.length ?? 0;
        return (
          <Tag color={count === 3 ? 'green' : 'orange'}>
            {count}/3 {count === 3 ? 'Ready' : 'Needed'}
          </Tag>
        );
      },
    },
    {
      title: 'Status',
      dataIndex: 'isActive',
      width: 90,
      render: (active: boolean) => <Tag color={active ? 'green' : 'default'}>{active ? 'ACTIVE' : 'PAUSED'}</Tag>,
    },
    {
      title: 'Requires',
      dataIndex: 'prerequisiteRoomId',
      width: 120,
      render: (prereqId?: number | null) => {
        if (prereqId == null) return <Tag>Root</Tag>;
        const match = gyms.find(g => g.id === prereqId);
        return match ? `${match.name} (#${match.gymOrder})` : `#${prereqId}`;
      },
    },
    {
      title: 'Gate (XP / Lv)',
      key: 'gate',
      width: 120,
      render: (_: unknown, r: AdminGymLeader) => (
        <span style={{ fontSize: 12 }}>
          {r.xpThreshold?.toLocaleString() ?? 0} XP · Lv {r.requiredLevel ?? 1}
        </span>
      ),
    },
    {
      title: 'Bot AI',
      key: 'ai',
      width: 130,
      render: (_: unknown, r: AdminGymLeader) => {
        const acc = r.gymLeaderPets?.[0]?.botAccuracy;
        const ms = r.gymLeaderPets?.[0]?.botAvgResponseMs;
        if (acc == null) return <span style={{ fontSize: 12, color: 'var(--text-muted)' }}>—</span>;
        return <span style={{ fontSize: 12 }}>{Math.round(acc * 100)}% · {ms}ms</span>;
      },
    },
    {
      title: 'Actions',
      key: 'actions',
      width: 180,
      render: (_: unknown, record: AdminGymLeader) => (
        <Space size={4}>
          <Button size="small" icon={<RobotOutlined />} onClick={() => openPetsModal(record)}>
            3 Pets
          </Button>
          <Button size="small" icon={<EditOutlined />} onClick={() => openEdit(record)} />
          <Popconfirm
            title={`Remove or deactivate "${record.name}"?`}
            description="Gyms without battles are deleted; otherwise deactivated."
            onConfirm={() => handleDeleteOrDeactivate(record)}
            okText="Confirm"
            okButtonProps={{ danger: true }}
          >
            <Button size="small" danger icon={<DeleteOutlined />} />
          </Popconfirm>
        </Space>
      ),
    },
  ];

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">Gym Operations</h1>
          <p className="page-subtitle">Create gyms, configure 3-pet boss lineups, manage unlock graph, and adjust bot AI.</p>
        </div>
        <Space>
          <Button size="small" icon={<UploadOutlined />} onClick={() => setBulkOpen(true)}>
            Bulk Import Gyms
          </Button>
          <Button type="primary" size="small" icon={<PlusOutlined />} onClick={openCreate}>
            Create Gym
          </Button>
        </Space>
      </div>

      <div style={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 8, overflow: 'hidden' }}>
        <Table
          dataSource={gyms}
          columns={columns}
          rowKey="id"
          loading={loading}
          size="small"
          pagination={false}
          expandable={{
            expandedRowRender: (record: AdminGymLeader) => (
              <div style={{ padding: '12px 16px', background: 'var(--bg-muted)', borderTop: '1px solid var(--border)' }}>
                <div style={{ fontSize: 12, fontWeight: 600, color: 'var(--text-muted)', textTransform: 'uppercase', marginBottom: 8 }}>
                  Boss Lineup
                </div>
                <div style={{ display: 'flex', gap: 12, flexWrap: 'wrap' }}>
                  {record.gymLeaderPets?.map((gp, idx) => (
                    <div
                      key={gp.id ?? idx}
                      style={{
                        display: 'flex',
                        alignItems: 'center',
                        gap: 8,
                        background: 'var(--bg-surface)',
                        border: '1px solid var(--border)',
                        borderRadius: 6,
                        padding: '6px 10px',
                      }}
                    >
                      {gp.pet?.imageUrl && (
                        <img src={gp.pet.imageUrl} alt="" style={{ width: 28, height: 28, borderRadius: 4, objectFit: 'contain' }} />
                      )}
                      <div>
                        <div style={{ fontSize: 12, fontWeight: 500 }}>
                          Slot {(gp.slotIndex ?? idx) + 1}: {gp.pet?.name ?? 'Unknown'}
                        </div>
                        <div style={{ fontSize: 11, color: 'var(--text-muted)' }}>
                          Lvl {gp.level} · Acc {Math.round(gp.botAccuracy * 100)}% · {gp.botAvgResponseMs}ms
                        </div>
                      </div>
                    </div>
                  ))}
                  {!record.gymLeaderPets?.length && (
                    <span style={{ fontSize: 12, color: 'var(--text-muted)' }}>No boss pets assigned yet. Click &quot;3 Pets&quot; to configure.</span>
                  )}
                </div>
              </div>
            ),
          }}
        />
      </div>

      {/* Create / Edit Gym Modal */}
      <Modal
        title={editingGym ? `Edit Gym — ${editingGym.name}` : 'Create Gym Leader'}
        open={modalOpen}
        onCancel={() => setModalOpen(false)}
        onOk={() => form.submit()}
        okText={editingGym ? 'Save' : 'Create'}
        confirmLoading={saving}
        width={620}
        destroyOnHidden
      >
        <Form
          form={form}
          layout="vertical"
          onFinish={handleSaveGym}
          style={{ marginTop: 12 }}
          initialValues={
            editingGym
              ? {
                  gymOrder: editingGym.gymOrder,
                  name: editingGym.name,
                  title: editingGym.title,
                  badgeName: editingGym.badgeName,
                  avatarUrl: editingGym.avatarUrl ?? '',
                  badgeImageUrl: editingGym.badgeImageUrl ?? '',
                  theme: editingGym.theme ?? 'DailyLife',
                  requiredCefrLevel: editingGym.requiredCefrLevel ?? 'A1',
                  description: editingGym.description,
                  xpThreshold: editingGym.xpThreshold,
                  vocabThreshold: editingGym.vocabThreshold ?? 0,
                  requiredLevel: editingGym.requiredLevel ?? 1,
                  requiredSrsMasteredWords: editingGym.requiredSrsMasteredWords ?? 0,
                  xpReward: editingGym.xpReward ?? 200,
                  questionCount: editingGym.questionCount ?? 10,
                  cooldownHours: 12,
                  prerequisiteRoomId: editingGym.prerequisiteRoomId ?? undefined,
                  isActive: editingGym.isActive,
                  aiReactionTimeMs: editingGym.gymLeaderPets?.[0]?.botAvgResponseMs ?? 5000,
                  botAccuracy: editingGym.gymLeaderPets?.[0]?.botAccuracy ?? 0.65,
                }
              : {
                  gymOrder: gyms.length > 0 ? Math.max(...gyms.map(g => g.gymOrder ?? 0)) + 1 : 1,
                  theme: 'DailyLife',
                  requiredCefrLevel: 'A1',
                  xpThreshold: 0,
                  vocabThreshold: 0,
                  requiredLevel: 1,
                  requiredSrsMasteredWords: 0,
                  xpReward: 200,
                  questionCount: 10,
                  cooldownHours: 12,
                  aiReactionTimeMs: 5000,
                  botAccuracy: 0.65,
                  isActive: false,
                }
          }
        >
          <Row gutter={12}>
            <Col span={6}>
              <Form.Item name="gymOrder" label="Gym Order" rules={[{ required: true }]}>
                <InputNumber min={1} max={1000} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col span={9}>
              <Form.Item name="name" label="Leader Name" rules={[{ required: true }]}>
                <Input placeholder="e.g. Warden Ignis" />
              </Form.Item>
            </Col>
            <Col span={9}>
              <Form.Item name="title" label="Title" rules={[{ required: true }]}>
                <Input placeholder="e.g. Keeper of the Hearth" />
              </Form.Item>
            </Col>
          </Row>

          <Row gutter={12}>
            <Col span={8}>
              <Form.Item name="badgeName" label="Badge Name" rules={[{ required: true }]}>
                <Input placeholder="e.g. Hearth Badge" />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="theme" label="Theme" rules={[{ required: true }]}>
                <Select showSearch options={THEMES.map(t => ({ value: t, label: t }))} />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="requiredCefrLevel" label="CEFR Level" rules={[{ required: true }]}>
                <Select options={CEFR_LEVELS.map(c => ({ value: c, label: c }))} />
              </Form.Item>
            </Col>
          </Row>

          <Form.Item name="description" label="Description" rules={[{ required: true }]}>
            <Input.TextArea rows={2} />
          </Form.Item>

          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="avatarUrl" label="Warden Portrait URL (64x64)">
                <Input placeholder="https://... or /assets/wardens/warden_dailylife_portrait.png" />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="badgeImageUrl" label="Seal / Badge Image URL (32x32)">
                <Input placeholder="https://... or /assets/seals/seal_dailylife.png" />
              </Form.Item>
            </Col>
          </Row>

          <Row gutter={12}>
            <Col span={6}><Form.Item name="xpThreshold" label="Required XP"><InputNumber min={0} style={{ width: '100%' }} /></Form.Item></Col>
            <Col span={6}><Form.Item name="vocabThreshold" label="Min Vocab"><InputNumber min={0} style={{ width: '100%' }} /></Form.Item></Col>
            <Col span={6}><Form.Item name="requiredLevel" label="Min Player Lv"><InputNumber min={1} style={{ width: '100%' }} /></Form.Item></Col>
            <Col span={6}><Form.Item name="requiredSrsMasteredWords" label="SRS Mastered"><InputNumber min={0} style={{ width: '100%' }} /></Form.Item></Col>
          </Row>

          <Row gutter={12}>
            <Col span={8}><Form.Item name="xpReward" label="XP Reward"><InputNumber min={0} style={{ width: '100%' }} /></Form.Item></Col>
            <Col span={8}><Form.Item name="questionCount" label="Questions"><InputNumber min={1} max={50} style={{ width: '100%' }} /></Form.Item></Col>
            <Col span={8}><Form.Item name="cooldownHours" label="Cooldown (hrs)"><InputNumber min={0} max={168} style={{ width: '100%' }} /></Form.Item></Col>
          </Row>

          <Row gutter={12}>
            <Col span={16}>
              <Form.Item name="prerequisiteRoomId" label="Prerequisite Gym">
                <Select
                  allowClear
                  showSearch
                  placeholder="None (Root Gym)"
                  optionFilterProp="label"
                  options={gyms
                    .filter(g => !editingGym || g.id !== editingGym.id)
                    .map(g => ({ value: g.id, label: `#${g.gymOrder} ${g.name} (${g.isActive ? 'Active' : 'Paused'})` }))}
                />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="isActive" label="Active (needs 3 pets)" valuePropName="checked">
                <Switch />
              </Form.Item>
            </Col>
          </Row>

          {editingGym && (
            <Row gutter={12}>
              <Col span={12}>
                <Form.Item name="aiReactionTimeMs" label="AI Reaction Time (ms)">
                  <InputNumber min={500} max={30000} step={250} style={{ width: '100%' }} />
                </Form.Item>
              </Col>
              <Col span={12}>
                <Form.Item name="botAccuracy" label="Bot Accuracy (0.1 – 1.0)">
                  <InputNumber min={0.1} max={1} step={0.05} style={{ width: '100%' }} />
                </Form.Item>
              </Col>
            </Row>
          )}
        </Form>
      </Modal>

      {/* Configure 3 Boss Pets Modal */}
      <Modal
        title={`Configure 3 Boss Pets — ${petsTargetGym?.name ?? ''}`}
        open={petsModalOpen}
        onCancel={() => setPetsModalOpen(false)}
        onOk={handleSaveBossPets}
        okText="Save 3 Boss Pets"
        confirmLoading={savingPets}
        width={680}
        destroyOnHidden
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 12, fontSize: 12 }}
          title="An active Gym battle requires exactly 3 active boss pets (Slots 1, 2, 3)."
        />
        <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          {slots.map((slot, idx) => (
            <div key={idx} style={{ border: '1px solid var(--border)', borderRadius: 6, padding: 10 }}>
              <div style={{ fontWeight: 600, fontSize: 12, marginBottom: 8 }}>Boss Slot {idx + 1}</div>
              <Row gutter={8}>
                <Col span={9}>
                  <Select
                    showSearch
                    style={{ width: '100%' }}
                    placeholder="Select active pet..."
                    value={slot.petId}
                    optionFilterProp="label"
                    onChange={val => setSlots(prev => prev.map((s, i) => (i === idx ? { ...s, petId: val } : s)))}
                    options={activePets.map(p => ({ value: p.id, label: `${p.name} (#${p.id} · ${p.rarity})` }))}
                  />
                </Col>
                <Col span={5}>
                  <Input
                    placeholder="Nickname"
                    value={slot.nickname}
                    onChange={e => setSlots(prev => prev.map((s, i) => (i === idx ? { ...s, nickname: e.target.value } : s)))}
                  />
                </Col>
                <Col span={3}>
                  <InputNumber
                    min={1}
                    max={100}
                    style={{ width: '100%' }}
                    prefix="Lv"
                    value={slot.level}
                    onChange={v => setSlots(prev => prev.map((s, i) => (i === idx ? { ...s, level: Number(v ?? 10) } : s)))}
                  />
                </Col>
                <Col span={3}>
                  <InputNumber
                    min={0.1}
                    max={1}
                    step={0.05}
                    style={{ width: '100%' }}
                    value={slot.botAccuracy}
                    onChange={v => setSlots(prev => prev.map((s, i) => (i === idx ? { ...s, botAccuracy: Number(v ?? 0.65) } : s)))}
                  />
                </Col>
                <Col span={4}>
                  <InputNumber
                    min={500}
                    max={30000}
                    step={250}
                    style={{ width: '100%' }}
                    value={slot.botAvgResponseMs}
                    onChange={v => setSlots(prev => prev.map((s, i) => (i === idx ? { ...s, botAvgResponseMs: Number(v ?? 5000) } : s)))}
                  />
                </Col>
              </Row>
            </div>
          ))}
          <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            <Switch checked={activateIfReady} onChange={setActivateIfReady} />
            <span style={{ fontSize: 12 }}>Activate Gym immediately after saving 3 boss pets</span>
          </div>
        </div>
      </Modal>

      <BulkImportModal
        open={bulkOpen}
        onClose={() => setBulkOpen(false)}
        title="Bulk Import Gyms"
        subtitle="Tip: Use JSON format to include the 3 boss pets inline via `petName` (or import paused CSV gyms and configure 3 Pets via UI)."
        templateFilePrefix="wordsoul-gyms"
        csvSchema={{
          numericFields: ['gymOrder', 'xpThreshold', 'vocabThreshold', 'requiredLevel', 'requiredSrsMasteredWords', 'xpReward', 'questionCount', 'cooldownHours', 'prerequisiteGymOrder'],
          booleanFields: ['isActive'],
        }}
        sampleRows={[
          {
            gymOrder: 1,
            name: 'Warden Ignis',
            title: 'Keeper of Basics',
            description: 'First arena trial focusing on core everyday vocabulary.',
            badgeName: 'Spark Badge',
            theme: 'DailyLife',
            requiredCefrLevel: 'A1',
            xpThreshold: 0,
            vocabThreshold: 0,
            requiredLevel: 1,
            requiredSrsMasteredWords: 0,
            isActive: false,
            xpReward: 200,
            questionCount: 10,
            cooldownHours: 12,
            pets: [],
          },
        ]}
        onSubmitBulk={async (rows, dryRun) => {
          const { data } = await authApi.post(endpoints.adminGymsBulk, { gyms: rows, dryRun });
          return data;
        }}
        onSuccess={() => fetchData()}
      />
    </div>
  );
}

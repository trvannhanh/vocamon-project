'use client';

import React, { useState, useEffect } from 'react';
import { Table, Button, Modal, Form, Input, InputNumber, App, Switch, Tag } from 'antd';
import { EditOutlined } from '@ant-design/icons';
import { authApi, endpoints } from '@/services/api';

interface AdminPet {
  id: number;
  name: string;
  imageUrl?: string;
}

interface AdminGymLeaderPet {
  id: number;
  level: number;
  botAccuracy: number;
  botAvgResponseMs: number;
  pet?: AdminPet;
}

interface AdminGymLeader {
  id: number;
  name: string;
  description: string;
  badgeImageUrl?: string;
  xpThreshold: number;
  prerequisiteRoomId?: number;
  isActive: boolean;
  gymLeaderPets: AdminGymLeaderPet[];
}

interface GymFormValues {
  name: string;
  description: string;
  xpThreshold: number;
  aiReactionTimeMs: number;
  botAccuracy: number;
  prerequisiteRoomId?: number;
  isActive: boolean;
}

export default function GymsPage() {
  const [gyms, setGyms] = useState<AdminGymLeader[]>([]);
  const [loading, setLoading] = useState(false);
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingGym, setEditingGym] = useState<AdminGymLeader | null>(null);
  const [form] = Form.useForm();
  const { message } = App.useApp();

  const fetchGyms = async () => {
    setLoading(true);
    try {
      const res = await authApi.get<AdminGymLeader[]>(endpoints.adminGyms);
      setGyms(res.data);
    } catch { message.error('Failed to fetch gyms'); }
    finally { setLoading(false); }
  };

  useEffect(() => {
    let cancelled = false;
    authApi.get<AdminGymLeader[]>(endpoints.adminGyms)
      .then(res => { if (!cancelled) setGyms(res.data); })
      .catch(() => { if (!cancelled) message.error('Failed to fetch gyms'); })
      .finally(() => { if (!cancelled) setLoading(false); });
    return () => { cancelled = true; };
  }, [message]);

  const handleUpdate = async (values: GymFormValues) => {
    if (!editingGym) return;
    try {
      const { prerequisiteRoomId, isActive, ...gymValues } = values;
      await authApi.put(`${endpoints.adminGyms}/${editingGym.id}/dependency`, {
        prerequisiteRoomId: prerequisiteRoomId ?? null,
        isActive,
      });
      await authApi.put(`${endpoints.adminGyms}/${editingGym.id}`, gymValues);
      message.success('Gym updated');
      setIsModalOpen(false);
      fetchGyms();
    } catch { message.error('Failed to update gym'); }
  };

  const openEdit = (record: AdminGymLeader) => {
    setEditingGym(record);
    form.setFieldsValue({
      ...record,
      aiReactionTimeMs: record.gymLeaderPets?.[0]?.botAvgResponseMs ?? 2000,
      botAccuracy: record.gymLeaderPets?.[0]?.botAccuracy ?? 0.6,
    });
    setIsModalOpen(true);
  };

  const columns = [
    {
      title: 'Badge',
      dataIndex: 'badgeImageUrl',
      key: 'badge',
      width: 56,
      render: (url: string) => url
        ? <img src={url} alt="" style={{ width: 36, height: 36, objectFit: 'contain', borderRadius: 4, border: '1px solid var(--border)' }} />
        : <div style={{ width: 36, height: 36, borderRadius: 4, background: 'var(--bg-muted)', border: '1px solid var(--border)' }} />,
    },
    {
      title: 'Gym Name',
      dataIndex: 'name',
      key: 'name',
      render: (v: string) => <span style={{ fontWeight: 500, fontSize: 13 }}>{v}</span>,
    },
    {
      title: 'Status',
      dataIndex: 'isActive',
      key: 'isActive',
      width: 90,
      render: (active: boolean) => <Tag color={active ? 'green' : 'default'}>{active ? 'ACTIVE' : 'PAUSED'}</Tag>,
    },
    {
      title: 'Requires',
      dataIndex: 'prerequisiteRoomId',
      key: 'prerequisiteRoomId',
      width: 90,
      render: (id?: number) => id == null ? 'Root' : `#${id}`,
    },
    {
      title: 'Required XP',
      dataIndex: 'xpThreshold',
      key: 'xpThreshold',
      width: 110,
      render: (v: number) => <span style={{ fontSize: 12, fontVariantNumeric: 'tabular-nums' }}>{v?.toLocaleString()}</span>,
    },
    {
      title: 'AI Reaction Time',
      key: 'aiReactionTimeMs',
      width: 140,
      render: (_: unknown, record: AdminGymLeader) => {
        const ms = record.gymLeaderPets?.[0]?.botAvgResponseMs;
        return ms != null
          ? <span style={{ fontSize: 12, color: 'var(--text-muted)', fontVariantNumeric: 'tabular-nums' }}>{ms}ms</span>
          : <span style={{ fontSize: 12, color: 'var(--text-muted)' }}>—</span>;
      },
    },
    {
      title: 'Bot Accuracy',
      key: 'botAccuracy',
      width: 110,
      render: (_: unknown, record: AdminGymLeader) => {
        const acc = record.gymLeaderPets?.[0]?.botAccuracy;
        if (acc == null) return <span style={{ fontSize: 12, color: 'var(--text-muted)' }}>—</span>;
        const pct = Math.round(acc * 100);
        return (
          <span style={{
            fontSize: 12, fontWeight: 600, fontVariantNumeric: 'tabular-nums',
            color: pct >= 80 ? 'var(--danger)' : pct >= 60 ? 'var(--warning)' : 'var(--success)',
          }}>
            {pct}%
          </span>
        );
      },
    },
    {
      title: '',
      key: 'action',
      width: 60,
      render: (_: unknown, record: AdminGymLeader) => (
        <Button
          type="text"
          size="small"
          icon={<EditOutlined />}
          onClick={() => openEdit(record)}
          style={{ color: 'var(--text-muted)' }}
        />
      ),
    },
  ];

  return (
    <div>
      {/* Page Header */}
      <div className="page-header">
        <div>
          <h1 className="page-title">Gym Operations</h1>
          <p className="page-subtitle">Configure gym difficulty, AI reaction speed, and bot accuracy.</p>
        </div>
      </div>

      {/* Table */}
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
                <div style={{ fontSize: 12, fontWeight: 600, color: 'var(--text-muted)', textTransform: 'uppercase', letterSpacing: '0.05em', marginBottom: 10 }}>
                  Boss Lineup
                </div>
                <div style={{ display: 'flex', gap: 12, flexWrap: 'wrap' }}>
                  {record.gymLeaderPets?.map((gp: AdminGymLeaderPet) => (
                    <div
                      key={gp.id}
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
                        <div style={{ fontSize: 12, fontWeight: 500, color: 'var(--text-primary)' }}>{gp.pet?.name}</div>
                        <div style={{ fontSize: 11, color: 'var(--text-muted)' }}>Lvl {gp.level}</div>
                        <div style={{ fontSize: 11, color: 'var(--text-muted)' }}>
                          Acc {Math.round(gp.botAccuracy * 100)}% &middot; {gp.botAvgResponseMs}ms
                        </div>
                      </div>
                    </div>
                  ))}
                  {!record.gymLeaderPets?.length && (
                    <span style={{ fontSize: 12, color: 'var(--text-muted)' }}>No pets configured.</span>
                  )}
                </div>
              </div>
            ),
            rowExpandable: (record: AdminGymLeader) => record.gymLeaderPets?.length > 0,
          }}
        />
      </div>

      {/* Edit Modal */}
      <Modal
        title={`Edit — ${editingGym?.name}`}
        open={isModalOpen}
        onCancel={() => setIsModalOpen(false)}
        onOk={() => form.submit()}
        okText="Save"
        width={400}
      >
        <Form form={form} layout="vertical" onFinish={handleUpdate} style={{ marginTop: 16 }}>
          <Form.Item name="name" label="Gym Name" rules={[{ required: true }]}><Input /></Form.Item>
          <Form.Item name="description" label="Description"><Input.TextArea rows={2} /></Form.Item>
          <Form.Item name="xpThreshold" label="Required XP">
            <InputNumber style={{ width: '100%' }} min={0} />
          </Form.Item>
          <Form.Item name="prerequisiteRoomId" label="Prerequisite Room ID" extra="Leave empty for a root room. Cycles are rejected by the API.">
            <InputNumber style={{ width: '100%' }} min={1} />
          </Form.Item>
          <Form.Item name="isActive" label="Available for battles" valuePropName="checked">
            <Switch />
          </Form.Item>
          <Form.Item
            name="aiReactionTimeMs"
            label="AI Reaction Time (ms)"
            extra="Lower = faster AI response. Minimum 500ms."
          >
            <InputNumber style={{ width: '100%' }} min={500} step={100} />
          </Form.Item>
          <Form.Item
            name="botAccuracy"
            label="Bot Accuracy (0.0 – 1.0)"
            extra="Probability the bot answers correctly per question. Applied to all pets."
          >
            <InputNumber style={{ width: '100%' }} min={0} max={1} step={0.05} />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  );
}

'use client';

import React, { useEffect, useState } from 'react';
import {
  Alert,
  App,
  Button,
  Form,
  Input,
  InputNumber,
  Modal,
  Space,
  Table,
  Tag,
} from 'antd';
import {
  CheckCircleOutlined,
  PlusOutlined,
  ReloadOutlined,
  StopOutlined,
  EyeOutlined,
} from '@ant-design/icons';
import { authApi, endpoints } from '@/services/api';
import { useAuth } from '@/contexts/AuthContext';
import dayjs from 'dayjs';

interface CombatRulesetSnapshot {
  schemaVersion: string;
  version: string;
  damageFormulaVersion: string;
  turnTimeLimitMs: number;
  roundTransitionDelayMs: number;
  pveRoundCount: number;
  pvpRoundCount: number;
  maxCombatTurns: number;
  baseAttack: number;
  bossCounterAttack: number;
  baseCriticalChance: number;
  criticalMultiplier: number;
  comboBonusPerPriorCorrectAnswer: number;
  maximumComboBonus: number;
}

interface CombatRulesetVersionDto {
  version: string;
  snapshotDigest: string;
  isActive: boolean;
  createdAtUtc: string;
  activatedAtUtc?: string | null;
  deactivatedAtUtc?: string | null;
  snapshot: CombatRulesetSnapshot;
}

const DEFAULT_SNAPSHOT: CombatRulesetSnapshot = {
  schemaVersion: 'M08-RULESET-SNAPSHOT-1.0',
  version: 'v1.1.0',
  damageFormulaVersion: 'M08-STANDARD-MATCH-RULES-1.0',
  turnTimeLimitMs: 10000,
  roundTransitionDelayMs: 2500,
  pveRoundCount: 10,
  pvpRoundCount: 7,
  maxCombatTurns: 20,
  baseAttack: 100,
  bossCounterAttack: 30,
  baseCriticalChance: 0.1,
  criticalMultiplier: 1.5,
  comboBonusPerPriorCorrectAnswer: 0.1,
  maximumComboBonus: 0.5,
};

export default function CombatRulesetsPage() {
  const { user } = useAuth();
  const { message } = App.useApp();
  const [versions, setVersions] = useState<CombatRulesetVersionDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [publishOpen, setPublishOpen] = useState(false);
  const [inspectRow, setInspectRow] = useState<CombatRulesetVersionDto | null>(null);
  const [disableOpen, setDisableOpen] = useState(false);
  const [disableReason, setDisableReason] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [form] = Form.useForm<CombatRulesetSnapshot>();

  const loadVersions = async () => {
    setLoading(true);
    try {
      const { data } = await authApi.get<CombatRulesetVersionDto[]>(endpoints.combatRulesets);
      setVersions(data ?? []);
    } catch {
      message.error('Failed to load combat rulesets');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    let active = true;
    (async () => {
      if (user?.role !== 'SuperAdmin') {
        if (active) setLoading(false);
        return;
      }
      try {
        const { data } = await authApi.get<CombatRulesetVersionDto[]>(endpoints.combatRulesets);
        if (active) setVersions(data ?? []);
      } catch {
        if (active) message.error('Failed to load combat rulesets');
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => { active = false; };
  }, [user, message]);

  if (user?.role !== 'SuperAdmin') {
    return (
      <div style={{ maxWidth: 480, margin: '40px auto' }}>
        <Alert
          type="error"
          showIcon
          message="Access Restricted"
          description="Combat Rulesets management is only accessible to SuperAdmins."
        />
      </div>
    );
  }

  const activeVersion = versions.find(v => v.isActive);

  const handlePublish = async (values: CombatRulesetSnapshot) => {
    setSubmitting(true);
    try {
      await authApi.post(endpoints.combatRulesets, { snapshot: values });
      message.success(`Published ruleset ${values.version}`);
      setPublishOpen(false);
      await loadVersions();
    } catch (err: unknown) {
      const msg = (err as { response?: { data?: { message?: string; Message?: string } } })?.response?.data?.message
        || (err as { response?: { data?: { Message?: string } } })?.response?.data?.Message;
      message.error(msg || 'Failed to publish combat ruleset');
    } finally {
      setSubmitting(false);
    }
  };

  const handleActivate = async (version: string) => {
    try {
      await authApi.put(endpoints.activateCombatRuleset(version));
      message.success(`Activated combat ruleset ${version}`);
      await loadVersions();
    } catch (err: unknown) {
      const msg = (err as { response?: { data?: { message?: string } } })?.response?.data?.message;
      message.error(msg || 'Failed to activate ruleset');
    }
  };

  const handleEmergencyDisable = async () => {
    if (!disableReason.trim()) {
      message.warning('Reason is required for emergency disable.');
      return;
    }
    setSubmitting(true);
    try {
      await authApi.post(endpoints.emergencyDisableCombatRulesets, { reason: disableReason.trim() });
      message.warning('Emergency disabled active combat rulesets.');
      setDisableOpen(false);
      setDisableReason('');
      await loadVersions();
    } catch (err: unknown) {
      const msg = (err as { response?: { data?: { message?: string } } })?.response?.data?.message;
      message.error(msg || 'Failed to emergency disable rulesets');
    } finally {
      setSubmitting(false);
    }
  };

  const columns = [
    {
      title: 'Version',
      dataIndex: 'version',
      render: (v: string, r: CombatRulesetVersionDto) => (
        <Space>
          <span style={{ fontWeight: 600 }}>{v}</span>
          {r.isActive && <Tag color="green">Active</Tag>}
        </Space>
      ),
    },
    {
      title: 'Formula / Schema',
      render: (_: unknown, r: CombatRulesetVersionDto) => (
        <div style={{ fontSize: 12 }}>
          <div>{r.snapshot.damageFormulaVersion}</div>
          <div style={{ color: 'var(--text-muted)', fontSize: 11 }}>{r.snapshot.schemaVersion}</div>
        </div>
      ),
    },
    {
      title: 'Rounds (PvE / PvP)',
      render: (_: unknown, r: CombatRulesetVersionDto) => (
        <span>{r.snapshot.pveRoundCount} / {r.snapshot.pvpRoundCount} rounds ({r.snapshot.turnTimeLimitMs}ms turn)</span>
      ),
    },
    {
      title: 'Base ATK / Crit',
      render: (_: unknown, r: CombatRulesetVersionDto) => (
        <span>{r.snapshot.baseAttack} ATK · {Math.round(r.snapshot.baseCriticalChance * 100)}% crit (x{r.snapshot.criticalMultiplier})</span>
      ),
    },
    {
      title: 'Digest',
      dataIndex: 'snapshotDigest',
      render: (d: string) => <code style={{ fontSize: 11 }}>{d.slice(0, 12)}…</code>,
    },
    {
      title: 'Created',
      dataIndex: 'createdAtUtc',
      render: (d: string) => dayjs(d).format('YYYY-MM-DD HH:mm'),
    },
    {
      title: 'Actions',
      width: 210,
      render: (_: unknown, r: CombatRulesetVersionDto) => (
        <Space>
          <Button size="small" icon={<EyeOutlined />} onClick={() => setInspectRow(r)}>
            Inspect
          </Button>
          {!r.isActive && (
            <Button
              size="small"
              type="primary"
              icon={<CheckCircleOutlined />}
              onClick={() => handleActivate(r.version)}
            >
              Activate
            </Button>
          )}
        </Space>
      ),
    },
  ];

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">Combat Rulesets</h1>
          <p className="page-subtitle">Publish, inspect, and activate versioned PvE/PvP combat snapshots.</p>
        </div>
        <Space>
          <Button size="small" icon={<ReloadOutlined />} onClick={loadVersions} loading={loading}>
            Refresh
          </Button>
          {activeVersion && (
            <Button size="small" danger icon={<StopOutlined />} onClick={() => setDisableOpen(true)}>
              Emergency Disable
            </Button>
          )}
          <Button
            type="primary"
            size="small"
            icon={<PlusOutlined />}
            onClick={() => {
              form.setFieldsValue(activeVersion?.snapshot ? { ...activeVersion.snapshot, version: 'v1.1.0' } : DEFAULT_SNAPSHOT);
              setPublishOpen(true);
            }}
          >
            Publish Version
          </Button>
        </Space>
      </div>

      {!loading && !activeVersion && (
        <Alert
          type="warning"
          showIcon
          style={{ marginBottom: 14 }}
          message="No Active Combat Ruleset"
          description="Battle start (Gym & PvP) requires an active combat ruleset version. Publish or activate one below."
        />
      )}

      <Table
        columns={columns}
        dataSource={versions}
        rowKey="version"
        loading={loading}
        size="small"
        pagination={{ pageSize: 15, hideOnSinglePage: true }}
      />

      <Modal
        open={publishOpen}
        onCancel={() => setPublishOpen(false)}
        title="Publish New Combat Ruleset Version"
        onOk={() => form.submit()}
        confirmLoading={submitting}
        width={640}
      >
        <Form form={form} layout="vertical" onFinish={handlePublish} initialValues={DEFAULT_SNAPSHOT}>
          <Space style={{ display: 'flex', width: '100%' }} align="start">
            <Form.Item name="version" label="Version (vX.Y.Z)" rules={[{ required: true }]} style={{ flex: 1 }}>
              <Input placeholder="v1.1.0" />
            </Form.Item>
            <Form.Item name="schemaVersion" label="Schema Version" rules={[{ required: true }]} style={{ flex: 1 }}>
              <Input />
            </Form.Item>
            <Form.Item name="damageFormulaVersion" label="Damage Formula" rules={[{ required: true }]} style={{ flex: 1 }}>
              <Input />
            </Form.Item>
          </Space>
          <Space style={{ display: 'flex' }} wrap>
            <Form.Item name="turnTimeLimitMs" label="Turn Time (ms)" rules={[{ required: true }]}>
              <InputNumber min={1000} max={120000} />
            </Form.Item>
            <Form.Item name="roundTransitionDelayMs" label="Transition Delay (ms)" rules={[{ required: true }]}>
              <InputNumber min={0} max={30000} />
            </Form.Item>
            <Form.Item name="pveRoundCount" label="PvE Rounds" rules={[{ required: true }]}>
              <InputNumber min={1} max={30} />
            </Form.Item>
            <Form.Item name="pvpRoundCount" label="PvP Rounds" rules={[{ required: true }]}>
              <InputNumber min={1} max={30} />
            </Form.Item>
            <Form.Item name="maxCombatTurns" label="Max Turns" rules={[{ required: true }]}>
              <InputNumber min={1} max={100} />
            </Form.Item>
          </Space>
          <Space style={{ display: 'flex' }} wrap>
            <Form.Item name="baseAttack" label="Base Attack" rules={[{ required: true }]}>
              <InputNumber min={1} />
            </Form.Item>
            <Form.Item name="bossCounterAttack" label="Boss Counter ATK" rules={[{ required: true }]}>
              <InputNumber min={1} />
            </Form.Item>
            <Form.Item name="baseCriticalChance" label="Crit Chance (0-1)" rules={[{ required: true }]}>
              <InputNumber min={0} max={1} step={0.05} />
            </Form.Item>
            <Form.Item name="criticalMultiplier" label="Crit Multiplier" rules={[{ required: true }]}>
              <InputNumber min={1} max={5} step={0.1} />
            </Form.Item>
            <Form.Item name="comboBonusPerPriorCorrectAnswer" label="Combo Step" rules={[{ required: true }]}>
              <InputNumber min={0} max={2} step={0.05} />
            </Form.Item>
            <Form.Item name="maximumComboBonus" label="Max Combo Bonus" rules={[{ required: true }]}>
              <InputNumber min={0} max={5} step={0.1} />
            </Form.Item>
          </Space>
        </Form>
      </Modal>

      <Modal
        open={!!inspectRow}
        onCancel={() => setInspectRow(null)}
        footer={<Button onClick={() => setInspectRow(null)}>Close</Button>}
        title={`Snapshot JSON — ${inspectRow?.version ?? ''}`}
        width={620}
      >
        <pre style={{ background: 'var(--bg-muted)', padding: 12, borderRadius: 6, overflowX: 'auto', fontSize: 12 }}>
          {inspectRow ? JSON.stringify(inspectRow.snapshot, null, 2) : ''}
        </pre>
      </Modal>

      <Modal
        open={disableOpen}
        onCancel={() => setDisableOpen(false)}
        title="Emergency Disable Combat Rulesets"
        okButtonProps={{ danger: true }}
        okText="Disable New Matches"
        confirmLoading={submitting}
        onOk={handleEmergencyDisable}
      >
        <p style={{ fontSize: 13 }}>This deactivates the active combat ruleset and blocks new Gym/PvP battle launches until a ruleset is activated again.</p>
        <Input.TextArea
          rows={3}
          value={disableReason}
          onChange={e => setDisableReason(e.target.value)}
          placeholder="Incident or maintenance reason..."
        />
      </Modal>
    </div>
  );
}

'use client';

import React, { useEffect, useMemo, useState } from 'react';
import {
  Alert, App, Button, Card, Col, DatePicker, Drawer, Empty, Input, InputNumber,
  Modal, Progress, Row, Select, Space, Statistic, Switch, Table, Tag, Tooltip, Typography,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  DollarOutlined, EditOutlined, EyeOutlined, GiftOutlined, ReloadOutlined,
  SearchOutlined, SettingOutlined, StopOutlined, ThunderboltOutlined, WarningOutlined,
} from '@ant-design/icons';
import {
  Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip as RechartsTooltip, XAxis, YAxis,
} from 'recharts';
import dayjs from 'dayjs';
import axios from 'axios';
import { authApi, endpoints } from '@/services/api';
import { useAuth } from '@/contexts/AuthContext';
import { formatMicroUsd } from '@/utils/aiStudio';
import {
  CAPABILITY_LABELS,
  microUsdToUsd,
  TIER_COLORS,
  usdToMicroUsd,
  type PagedUserBudgetList,
  type UserBudgetListItem,
  type UserBudgetOverview,
  type UserBudgetSnapshot,
  type UserBudgetTierConfig,
} from '@/types/userBudget';
import UserBudgetUsagePanel from '@/components/UserBudgetUsagePanel';
import { UserBudgetBonusModal, UserBudgetPolicyModal } from '@/components/UserBudgetModals';

const { Text } = Typography;

// ── Tier Configuration Modal Body ─────────────────────────────────────────────

interface EditableTierRow {
  tierCode: string;
  monthlyBudgetUsd: number;
  dailyAiCoachLimit: number;
  dailyPronunciationLimit: number;
  dailyAiVocabLimit: number;
  dailyAiMediaLimit: number;
}

function TierConfigModalBody({
  initialTiers,
  isSuperAdmin,
  onClose,
  onSaved,
}: {
  initialTiers: UserBudgetTierConfig[];
  isSuperAdmin: boolean;
  onClose: () => void;
  onSaved: (updated: UserBudgetTierConfig[]) => void;
}) {
  const { message } = App.useApp();
  const [rows, setRows] = useState<EditableTierRow[]>(() =>
    initialTiers.map(t => ({
      tierCode: t.tierCode,
      monthlyBudgetUsd: microUsdToUsd(t.monthlyBudgetMicroUsd),
      dailyAiCoachLimit: t.dailyAiCoachLimit,
      dailyPronunciationLimit: t.dailyPronunciationLimit,
      dailyAiVocabLimit: t.dailyAiVocabLimit,
      dailyAiMediaLimit: t.dailyAiMediaLimit,
    })),
  );
  const [saving, setSaving] = useState(false);

  const updateRow = <K extends keyof EditableTierRow>(
    tierCode: string,
    field: K,
    value: EditableTierRow[K],
  ) => {
    setRows(prev => prev.map(r => (r.tierCode === tierCode ? { ...r, [field]: value } : r)));
  };

  const handleSave = async () => {
    setSaving(true);
    try {
      const payload = {
        tiers: rows.map(r => ({
          tierCode: r.tierCode,
          monthlyBudgetMicroUsd: usdToMicroUsd(r.monthlyBudgetUsd),
          dailyAiCoachLimit: Math.max(0, r.dailyAiCoachLimit),
          dailyPronunciationLimit: Math.max(0, r.dailyPronunciationLimit),
          dailyAiVocabLimit: Math.max(0, r.dailyAiVocabLimit),
          dailyAiMediaLimit: Math.max(0, r.dailyAiMediaLimit),
        })),
      };
      const { data } = await authApi.put<UserBudgetTierConfig[]>(endpoints.userBudgetTiers, payload);
      message.success('Tier defaults updated live');
      onSaved(data);
      onClose();
    } catch (err) {
      let msg = 'Failed to update tiers';
      if (axios.isAxiosError(err)) {
        const d = err.response?.data as { message?: string; Message?: string } | undefined;
        msg = d?.message ?? d?.Message ?? msg;
      }
      message.error(msg);
    } finally {
      setSaving(false);
    }
  };

  return (
    <div>
      <Alert
        type="info"
        showIcon
        style={{ marginBottom: 12, fontSize: 12 }}
        title={
          isSuperAdmin
            ? 'Changes apply immediately via SystemConfigurations without restarting the API. Users without custom overrides inherit their tier limits.'
            : 'Read-only view. Only SuperAdmin can modify global tier limits.'
        }
      />
      <Table
        dataSource={rows}
        rowKey="tierCode"
        size="small"
        pagination={false}
        columns={[
          {
            title: 'Tier',
            dataIndex: 'tierCode',
            width: 110,
            render: (code: string) => <Tag color={TIER_COLORS[code] ?? 'default'}>{code}</Tag>,
          },
          {
            title: 'Monthly Cap (USD)',
            dataIndex: 'monthlyBudgetUsd',
            width: 135,
            render: (v: number, r) => (
              <InputNumber
                size="small"
                min={0}
                step={0.05}
                precision={4}
                prefix="$"
                disabled={!isSuperAdmin}
                value={v}
                onChange={(nv) => updateRow(r.tierCode, 'monthlyBudgetUsd', nv ?? 0)}
                style={{ width: '100%' }}
              />
            ),
          },
          {
            title: 'AI Coach / day',
            dataIndex: 'dailyAiCoachLimit',
            width: 110,
            render: (v: number, r) => (
              <InputNumber
                size="small"
                min={0}
                disabled={!isSuperAdmin}
                value={v}
                onChange={(nv) => updateRow(r.tierCode, 'dailyAiCoachLimit', nv ?? 0)}
                style={{ width: '100%' }}
              />
            ),
          },
          {
            title: 'Pronunciation / day',
            dataIndex: 'dailyPronunciationLimit',
            width: 130,
            render: (v: number, r) => (
              <InputNumber
                size="small"
                min={0}
                disabled={!isSuperAdmin}
                value={v}
                onChange={(nv) => updateRow(r.tierCode, 'dailyPronunciationLimit', nv ?? 0)}
                style={{ width: '100%' }}
              />
            ),
          },
          {
            title: 'AI Vocab / day',
            dataIndex: 'dailyAiVocabLimit',
            width: 110,
            render: (v: number, r) => (
              <InputNumber
                size="small"
                min={0}
                disabled={!isSuperAdmin}
                value={v}
                onChange={(nv) => updateRow(r.tierCode, 'dailyAiVocabLimit', nv ?? 0)}
                style={{ width: '100%' }}
              />
            ),
          },
          {
            title: 'AI Media / day',
            dataIndex: 'dailyAiMediaLimit',
            width: 110,
            render: (v: number, r) => (
              <InputNumber
                size="small"
                min={0}
                disabled={!isSuperAdmin}
                value={v}
                onChange={(nv) => updateRow(r.tierCode, 'dailyAiMediaLimit', nv ?? 0)}
                style={{ width: '100%' }}
              />
            ),
          },
        ]}
      />
      <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8, marginTop: 14 }}>
        <Button onClick={onClose}>Close</Button>
        {isSuperAdmin && (
          <Button type="primary" loading={saving} onClick={handleSave}>
            Save Tier Defaults
          </Button>
        )}
      </div>
    </div>
  );
}

// ── Main Page ─────────────────────────────────────────────────────────────────

export default function UserBudgetsPage() {
  const { message } = App.useApp();
  const { user } = useAuth();
  const isSuperAdmin = user?.role === 'SuperAdmin';

  const [periodMonth, setPeriodMonth] = useState(() => dayjs().format('YYYY-MM'));
  const [searchInput, setSearchInput] = useState('');
  const [search, setSearch] = useState('');
  const [tierFilter, setTierFilter] = useState<string | undefined>();
  const [onlyBlocked, setOnlyBlocked] = useState(false);
  const [minUtilization, setMinUtilization] = useState<number | undefined>();
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(15);
  const [reloadTick, setReloadTick] = useState(0);

  const [overview, setOverview] = useState<UserBudgetOverview | null>(null);
  const [tiers, setTiers] = useState<UserBudgetTierConfig[]>([]);
  const [usersPage, setUsersPage] = useState<PagedUserBudgetList | null>(null);
  const [loadingOverview, setLoadingOverview] = useState(true);
  const [loadingUsers, setLoadingUsers] = useState(true);

  // Modals & Drawer
  const [tiersOpen, setTiersOpen] = useState(false);
  const [inspectUser, setInspectUser] = useState<{ id: number; label: string } | null>(null);
  const [policyTarget, setPolicyTarget] = useState<{ userId: number; label: string; snapshot: UserBudgetSnapshot } | null>(null);
  const [bonusTarget, setBonusTarget] = useState<{ userId: number; label: string; budgetMicroUsd: number } | null>(null);

  const triggerReload = () => {
    setLoadingOverview(true);
    setLoadingUsers(true);
    setReloadTick(t => t + 1);
  };

  useEffect(() => {
    let cancelled = false;
    const load = async () => {
      try {
        const [ovRes, tierRes] = await Promise.all([
          authApi.get<UserBudgetOverview>(endpoints.userBudgetsOverview, {
            params: { periodMonth, top: 10 },
          }),
          authApi.get<UserBudgetTierConfig[]>(endpoints.userBudgetTiers),
        ]);
        if (!cancelled) {
          setOverview(ovRes.data);
          setTiers(tierRes.data);
        }
      } catch {
        if (!cancelled) message.error('Failed to load user budget overview');
      } finally {
        if (!cancelled) setLoadingOverview(false);
      }
    };
    load();
    return () => {
      cancelled = true;
    };
  }, [periodMonth, reloadTick, message]);

  useEffect(() => {
    let cancelled = false;
    const load = async () => {
      try {
        const params: Record<string, unknown> = { periodMonth, page, pageSize, onlyBlocked };
        if (search) params.search = search;
        if (tierFilter) params.tier = tierFilter;
        if (minUtilization != null) params.minUtilization = minUtilization;
        const { data } = await authApi.get<PagedUserBudgetList>(endpoints.userBudgetsUsers, { params });
        if (!cancelled) setUsersPage(data);
      } catch {
        if (!cancelled) message.error('Failed to load user budget list');
      } finally {
        if (!cancelled) setLoadingUsers(false);
      }
    };
    load();
    return () => {
      cancelled = true;
    };
  }, [periodMonth, search, tierFilter, onlyBlocked, minUtilization, page, pageSize, reloadTick, message]);

  const openPolicyForUser = async (row: UserBudgetListItem) => {
    try {
      const { data } = await authApi.get<{ snapshot: UserBudgetSnapshot }>(
        endpoints.userBudgetDetail(row.userId),
        { params: { periodMonth, page: 1, pageSize: 1 } },
      );
      setPolicyTarget({
        userId: row.userId,
        label: row.username || row.email,
        snapshot: data.snapshot,
      });
    } catch {
      message.error('Failed to load user budget snapshot');
    }
  };

  const systemUtilPercent = useMemo(() => {
    if (!overview || overview.systemMonthlyBudgetMicroUsd <= 0) return 0;
    return Math.min(
      100,
      Number(((overview.totalUsersMonthlyUsedMicroUsd * 100) / overview.systemMonthlyBudgetMicroUsd).toFixed(2)),
    );
  }, [overview]);

  const cacheHitRate = useMemo(() => {
    if (!overview || overview.totalRequests <= 0) return 0;
    return Math.round((overview.totalCacheHits / overview.totalRequests) * 100);
  }, [overview]);

  const topUserChartData = useMemo(
    () =>
      (overview?.topUsers ?? []).map(u => ({
        name: u.username || `#${u.userId}`,
        usedUsd: microUsdToUsd(u.monthlyUsedMicroUsd),
        capUsd: microUsdToUsd(u.effectiveMonthlyBudgetMicroUsd),
      })),
    [overview],
  );

  const capabilityChartData = useMemo(
    () =>
      (overview?.byCapability ?? []).map(c => ({
        name: CAPABILITY_LABELS[c.capability] ?? c.capability,
        usedUsd: microUsdToUsd(c.usedMicroUsd),
        requests: c.requestCount,
      })),
    [overview],
  );

  const columns: ColumnsType<UserBudgetListItem> = [
    {
      title: 'User',
      key: 'user',
      render: (_, r) => (
        <div>
          <Space size={6}>
            <Text strong>{r.username || `#${r.userId}`}</Text>
            <Tag style={{ margin: 0, fontSize: 10 }}>{r.role}</Tag>
          </Space>
          <div style={{ fontSize: 11, color: 'var(--text-muted)' }}>{r.email}</div>
        </div>
      ),
    },
    {
      title: 'Tier',
      dataIndex: 'tierCode',
      width: 110,
      render: (tier: string) => <Tag color={TIER_COLORS[tier] ?? 'default'}>{tier}</Tag>,
    },
    {
      title: 'Monthly Budget Usage',
      key: 'usage',
      width: 240,
      render: (_, r) => {
        const pct = Math.min(100, Number(r.utilizationPercent));
        return (
          <div>
            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12 }}>
              <span>{formatMicroUsd(r.monthlyUsedMicroUsd)}</span>
              <span style={{ color: 'var(--text-muted)' }}>/ {formatMicroUsd(r.effectiveMonthlyBudgetMicroUsd)}</span>
            </div>
            <Progress
              percent={pct}
              size="small"
              status={pct >= 100 ? 'exception' : pct >= 80 ? 'active' : 'normal'}
            />
          </div>
        );
      },
    },
    {
      title: 'Requests / Blocked',
      key: 'req',
      width: 140,
      render: (_, r) => (
        <Space size={6}>
          <Text>{r.totalRequests}</Text>
          {r.blockedCount > 0 && <Tag color="red" style={{ margin: 0 }}>{r.blockedCount} blocked</Tag>}
        </Space>
      ),
    },
    {
      title: 'Status',
      key: 'status',
      width: 120,
      render: (_, r) =>
        r.isAiBlocked ? (
          <Tooltip title={r.blockedUntilUtc ? `Until ${dayjs(r.blockedUntilUtc).format('YYYY-MM-DD HH:mm')}` : 'Indefinite'}>
            <Tag color="error" icon={<StopOutlined />}>Blocked</Tag>
          </Tooltip>
        ) : (
          <Tag color="success">Active</Tag>
        ),
    },
    {
      title: 'Actions',
      key: 'actions',
      width: 130,
      render: (_, r) => (
        <Space size={4}>
          <Tooltip title="Inspect usage & ledger">
            <Button
              size="small"
              type="text"
              icon={<EyeOutlined />}
              onClick={() => setInspectUser({ id: r.userId, label: r.username || r.email })}
            />
          </Tooltip>
          <Tooltip title="Edit tier / quota / block">
            <Button
              size="small"
              type="text"
              icon={<EditOutlined />}
              onClick={() => openPolicyForUser(r)}
            />
          </Tooltip>
          {isSuperAdmin && (
            <Tooltip title="Grant monthly bonus">
              <Button
                size="small"
                type="text"
                icon={<GiftOutlined />}
                onClick={() =>
                  setBonusTarget({
                    userId: r.userId,
                    label: r.username || r.email,
                    budgetMicroUsd: r.effectiveMonthlyBudgetMicroUsd,
                  })
                }
              />
            </Tooltip>
          )}
        </Space>
      ),
    },
  ];

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">User Budgets &amp; Usage</h1>
          <p className="page-subtitle">
            Monitor per-user AI &amp; Speech consumption, manage tiers, enforce quotas, and grant support bonuses.
          </p>
        </div>
        <Space wrap>
          <DatePicker
            picker="month"
            allowClear={false}
            value={dayjs(`${periodMonth}-01`)}
            onChange={(d) => {
              if (!d) return;
              setPeriodMonth(d.format('YYYY-MM'));
              setPage(1);
              setLoadingOverview(true);
              setLoadingUsers(true);
            }}
          />
          <Button icon={<SettingOutlined />} onClick={() => setTiersOpen(true)}>
            {isSuperAdmin ? 'Configure Tiers' : 'View Tiers'}
          </Button>
          <Button icon={<ReloadOutlined />} loading={loadingOverview || loadingUsers} onClick={triggerReload}>
            Refresh
          </Button>
        </Space>
      </div>

      {/* KPI Row */}
      <Row gutter={[14, 14]} style={{ marginBottom: 16 }}>
        <Col xs={24} sm={12} lg={6}>
          <Card size="small" loading={loadingOverview && !overview}>
            <Statistic
              title="Total User Spend vs System Cap"
              value={overview ? formatMicroUsd(overview.totalUsersMonthlyUsedMicroUsd) : '—'}
              prefix={<DollarOutlined />}
              suffix={
                overview ? (
                  <Text type="secondary" style={{ fontSize: 12 }}>
                    / {formatMicroUsd(overview.systemMonthlyBudgetMicroUsd)}
                  </Text>
                ) : null
              }
            />
            <Progress
              percent={systemUtilPercent}
              size="small"
              status={systemUtilPercent >= 100 ? 'exception' : systemUtilPercent >= 80 ? 'active' : 'normal'}
              style={{ marginTop: 6 }}
            />
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card size="small" loading={loadingOverview && !overview}>
            <Statistic
              title="Requests (Cache Hit Rate)"
              value={overview?.totalRequests ?? 0}
              prefix={<ThunderboltOutlined />}
              suffix={<Tag color="cyan" style={{ marginLeft: 4 }}>{cacheHitRate}% cached</Tag>}
            />
            <Text type="secondary" style={{ fontSize: 12 }}>
              {overview?.totalCacheHits ?? 0} calls served free from cache
            </Text>
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card size="small" loading={loadingOverview && !overview}>
            <Statistic
              title="Warning Users (>= 80%)"
              value={overview?.warningUsersCount ?? 0}
              prefix={<WarningOutlined style={{ color: '#f59e0b' }} />}
            />
            <Text type="secondary" style={{ fontSize: 12 }}>
              Nearing monthly budget cap
            </Text>
          </Card>
        </Col>
        <Col xs={24} sm={12} lg={6}>
          <Card size="small" loading={loadingOverview && !overview}>
            <Statistic
              title="Blocked Users"
              value={overview?.blockedUsersCount ?? 0}
              prefix={<StopOutlined style={{ color: '#ef4444' }} />}
            />
            <Text type="secondary" style={{ fontSize: 12 }}>
              {overview?.totalBlockedRequests ?? 0} blocked attempts this month
            </Text>
          </Card>
        </Col>
      </Row>

      {/* Charts Row */}
      <Row gutter={[14, 14]} style={{ marginBottom: 16 }}>
        <Col xs={24} lg={12}>
          <Card title="Top Users by Monthly Spend (USD)" size="small" loading={loadingOverview && !overview}>
            {topUserChartData.length > 0 ? (
              <div style={{ width: '100%', height: 240 }}>
                <ResponsiveContainer>
                  <BarChart data={topUserChartData} margin={{ top: 8, right: 12, left: 0, bottom: 8 }}>
                    <CartesianGrid strokeDasharray="3 3" />
                    <XAxis dataKey="name" tick={{ fontSize: 11 }} />
                    <YAxis tick={{ fontSize: 11 }} />
                    <RechartsTooltip />
                    <Bar dataKey="usedUsd" name="Used ($)" fill="#6366f1" radius={[4, 4, 0, 0]} />
                    <Bar dataKey="capUsd" name="Cap ($)" fill="#e2e8f0" radius={[4, 4, 0, 0]} />
                  </BarChart>
                </ResponsiveContainer>
              </div>
            ) : (
              <Empty description="No user spend recorded for this month" style={{ padding: 24 }} />
            )}
          </Card>
        </Col>
        <Col xs={24} lg={12}>
          <Card title="Monthly Spend by Capability (USD)" size="small" loading={loadingOverview && !overview}>
            {capabilityChartData.some(c => c.usedUsd > 0 || c.requests > 0) ? (
              <div style={{ width: '100%', height: 240 }}>
                <ResponsiveContainer>
                  <BarChart data={capabilityChartData} margin={{ top: 8, right: 12, left: 0, bottom: 8 }}>
                    <CartesianGrid strokeDasharray="3 3" />
                    <XAxis dataKey="name" tick={{ fontSize: 11 }} />
                    <YAxis tick={{ fontSize: 11 }} />
                    <RechartsTooltip />
                    <Bar dataKey="usedUsd" name="Spent ($)" fill="#10b981" radius={[4, 4, 0, 0]} />
                  </BarChart>
                </ResponsiveContainer>
              </div>
            ) : (
              <Empty description="No capability usage recorded yet" style={{ padding: 24 }} />
            )}
          </Card>
        </Col>
      </Row>

      {/* Filters */}
      <Card size="small">
        <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap', alignItems: 'center', marginBottom: 14 }}>
          <Input
            prefix={<SearchOutlined />}
            placeholder="Search username or email..."
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
            onPressEnter={() => {
              setSearch(searchInput.trim());
              setPage(1);
              setLoadingUsers(true);
            }}
            allowClear
            onClear={() => {
              setSearchInput('');
              setSearch('');
              setPage(1);
              setLoadingUsers(true);
            }}
            style={{ width: 240 }}
          />
          <Select
            placeholder="Filter by Tier"
            allowClear
            value={tierFilter}
            onChange={(v) => {
              setTierFilter(v);
              setPage(1);
              setLoadingUsers(true);
            }}
            style={{ width: 150 }}
            options={tiers.map(t => ({ value: t.tierCode, label: t.tierCode }))}
          />
          <Select
            placeholder="Min Utilization"
            allowClear
            value={minUtilization}
            onChange={(v) => {
              setMinUtilization(v);
              setPage(1);
              setLoadingUsers(true);
            }}
            style={{ width: 160 }}
            options={[
              { value: 50, label: '>= 50% used' },
              { value: 80, label: '>= 80% warning' },
              { value: 100, label: '100% exhausted' },
            ]}
          />
          <Space size={6}>
            <Switch
              checked={onlyBlocked}
              onChange={(v) => {
                setOnlyBlocked(v);
                setPage(1);
                setLoadingUsers(true);
              }}
            />
            <Text style={{ fontSize: 13 }}>Blocked only</Text>
          </Space>
        </div>

        <Table
          dataSource={usersPage?.items ?? []}
          columns={columns}
          rowKey="userId"
          loading={loadingUsers}
          size="small"
          pagination={{
            current: page,
            pageSize,
            total: usersPage?.totalCount ?? 0,
            showSizeChanger: true,
            showTotal: (t) => `${t} users`,
            onChange: (p, ps) => {
              setPage(p);
              setPageSize(ps);
              setLoadingUsers(true);
            },
          }}
        />
      </Card>

      {/* Inspect User Ledger Drawer */}
      <Drawer
        open={inspectUser != null}
        onClose={() => setInspectUser(null)}
        title={`Usage & Ledger — ${inspectUser?.label ?? ''}`}
        styles={{ wrapper: { width: 560 } }}
        destroyOnHidden
      >
        {inspectUser && (
          <UserBudgetUsagePanel
            userId={inspectUser.id}
            initialPeriodMonth={periodMonth}
            onPolicyChanged={triggerReload}
          />
        )}
      </Drawer>

      {/* Tier Configuration Modal */}
      <Modal
        open={tiersOpen}
        onCancel={() => setTiersOpen(false)}
        footer={null}
        title="Default User Budget Tiers"
        width={780}
        destroyOnHidden
      >
        {tiersOpen && (
          <TierConfigModalBody
            initialTiers={tiers}
            isSuperAdmin={isSuperAdmin}
            onClose={() => setTiersOpen(false)}
            onSaved={(updated) => {
              setTiers(updated);
              triggerReload();
            }}
          />
        )}
      </Modal>

      {/* Quick Policy Modal */}
      <UserBudgetPolicyModal
        open={policyTarget != null}
        userId={policyTarget?.userId ?? null}
        userLabel={policyTarget?.label}
        snapshot={policyTarget?.snapshot ?? null}
        tiers={tiers}
        onClose={() => setPolicyTarget(null)}
        onSaved={triggerReload}
      />

      {/* Quick Bonus Modal */}
      <UserBudgetBonusModal
        open={bonusTarget != null}
        userId={bonusTarget?.userId ?? null}
        userLabel={bonusTarget?.label}
        currentBudgetMicroUsd={bonusTarget?.budgetMicroUsd ?? 0}
        onClose={() => setBonusTarget(null)}
        onSaved={triggerReload}
      />
    </div>
  );
}

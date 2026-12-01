'use client';

import React, { useCallback, useEffect, useState } from 'react';
import {
  Alert, Button, DatePicker, Empty, Progress, Space, Spin, Table, Tag, Typography,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  EditOutlined, GiftOutlined, ReloadOutlined, StopOutlined,
} from '@ant-design/icons';
import dayjs from 'dayjs';
import { authApi, endpoints } from '@/services/api';
import { useAuth } from '@/contexts/AuthContext';
import { formatMicroUsd } from '@/utils/aiStudio';
import {
  CAPABILITY_LABELS,
  STATUS_COLORS,
  TIER_COLORS,
  type UserBudgetDetail,
  type UserBudgetTierConfig,
  type UserUsageCapabilitySnapshot,
  type UserUsageLedgerItem,
} from '@/types/userBudget';
import { UserBudgetBonusModal, UserBudgetPolicyModal } from './UserBudgetModals';

const { Text } = Typography;

export interface UserBudgetUsagePanelProps {
  userId: number;
  initialPeriodMonth?: string;
  compact?: boolean;
  onPolicyChanged?: () => void;
}

export default function UserBudgetUsagePanel({
  userId,
  initialPeriodMonth,
  compact = false,
  onPolicyChanged,
}: UserBudgetUsagePanelProps) {
  const { user } = useAuth();
  const isSuperAdmin = user?.role === 'SuperAdmin';

  const [periodMonth, setPeriodMonth] = useState(
    initialPeriodMonth || dayjs().format('YYYY-MM'),
  );
  const [page, setPage] = useState(1);
  const [detail, setDetail] = useState<UserBudgetDetail | null>(null);
  const [tiers, setTiers] = useState<UserBudgetTierConfig[]>([]);
  const [loading, setLoading] = useState(true);
  const [policyOpen, setPolicyOpen] = useState(false);
  const [bonusOpen, setBonusOpen] = useState(false);
  const [reloadTick, setReloadTick] = useState(0);

  const reload = useCallback(() => setReloadTick(t => t + 1), []);

  useEffect(() => {
    let cancelled = false;
    const load = async () => {
      try {
        const [detailRes, tiersRes] = await Promise.all([
          authApi.get<UserBudgetDetail>(endpoints.userBudgetDetail(userId), {
            params: { periodMonth, page, pageSize: compact ? 8 : 15 },
          }),
          authApi.get<UserBudgetTierConfig[]>(endpoints.userBudgetTiers),
        ]);
        if (!cancelled) {
          setDetail(detailRes.data);
          setTiers(tiersRes.data);
        }
      } catch {
        if (!cancelled) setDetail(null);
      } finally {
        if (!cancelled) setLoading(false);
      }
    };
    load();
    return () => {
      cancelled = true;
    };
  }, [userId, periodMonth, page, compact, reloadTick]);

  const handleSaved = () => {
    setLoading(true);
    reload();
    onPolicyChanged?.();
  };

  if (loading && !detail) {
    return (
      <div style={{ display: 'flex', justifyContent: 'center', padding: 36 }}>
        <Spin />
      </div>
    );
  }

  if (!detail) {
    return <Empty description="Unable to load budget & usage details" style={{ padding: 24 }} />;
  }

  const snap = detail.snapshot;
  const pct = Math.min(100, Number(snap.utilizationPercent));

  const capColumns: ColumnsType<UserUsageCapabilitySnapshot> = [
    {
      title: 'Capability',
      dataIndex: 'capability',
      render: (cap) => <Text strong style={{ fontSize: 12 }}>{CAPABILITY_LABELS[cap as keyof typeof CAPABILITY_LABELS] ?? cap}</Text>,
    },
    {
      title: 'Today',
      key: 'today',
      width: 90,
      render: (_, r) => (
        <Tag color={r.dailyLimit > 0 && r.dailyUsed >= r.dailyLimit ? 'red' : 'default'} style={{ margin: 0 }}>
          {r.dailyUsed} / {r.dailyLimit}
        </Tag>
      ),
    },
    {
      title: 'Month Req (Cache)',
      key: 'req',
      width: 120,
      render: (_, r) => (
        <span style={{ fontSize: 12 }}>
          {r.monthlyRequests}
          {r.monthlyCacheHits > 0 && <Tag color="cyan" style={{ marginLeft: 4, fontSize: 10 }}>{r.monthlyCacheHits} hit</Tag>}
        </span>
      ),
    },
    {
      title: 'Spent',
      dataIndex: 'monthlyUsedMicroUsd',
      width: 85,
      align: 'right',
      render: (v: number) => <Text style={{ fontSize: 12 }}>{formatMicroUsd(v)}</Text>,
    },
  ];

  const ledgerColumns: ColumnsType<UserUsageLedgerItem> = [
    {
      title: 'Time',
      dataIndex: 'createdAtUtc',
      width: 105,
      render: (t: string) => <Text type="secondary" style={{ fontSize: 11 }}>{dayjs(t).format('MM-DD HH:mm')}</Text>,
    },
    {
      title: 'Capability / Model',
      key: 'cap',
      render: (_, r) => (
        <div>
          <Text strong style={{ fontSize: 11 }}>
            {CAPABILITY_LABELS[r.capability] ?? r.capability}
          </Text>
          <div style={{ fontSize: 10, color: 'var(--text-muted)' }}>{r.modelVersion}</div>
        </div>
      ),
    },
    {
      title: 'Cost',
      dataIndex: 'finalMicroUsd',
      width: 80,
      align: 'right',
      render: (v: number, r) => (
        <span style={{ fontSize: 11 }}>
          {r.cacheHit ? <Tag color="cyan" style={{ margin: 0, fontSize: 10 }}>$0 hit</Tag> : formatMicroUsd(v)}
        </span>
      ),
    },
    {
      title: 'Status',
      dataIndex: 'status',
      width: 82,
      render: (s) => <Tag color={STATUS_COLORS[s as keyof typeof STATUS_COLORS] ?? 'default'} style={{ margin: 0, fontSize: 10 }}>{s}</Tag>,
    },
  ];

  return (
    <div style={{ padding: compact ? '12px 4px' : 0 }}>
      {/* Controls */}
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, flexWrap: 'wrap', marginBottom: 12 }}>
        <Space size={6}>
          <DatePicker
            picker="month"
            size="small"
            allowClear={false}
            value={dayjs(`${periodMonth}-01`)}
            onChange={(d) => {
              if (!d) return;
              setPeriodMonth(d.format('YYYY-MM'));
              setPage(1);
              setLoading(true);
            }}
          />
          <Button
            size="small"
            icon={<ReloadOutlined />}
            loading={loading}
            onClick={() => {
              setLoading(true);
              reload();
            }}
          />
        </Space>
        <Space size={6}>
          <Button size="small" icon={<EditOutlined />} onClick={() => setPolicyOpen(true)}>
            Policy
          </Button>
          {isSuperAdmin && (
            <Button size="small" type="primary" ghost icon={<GiftOutlined />} onClick={() => setBonusOpen(true)}>
              Bonus
            </Button>
          )}
        </Space>
      </div>

      {/* Block warning */}
      {snap.isAiBlocked && (
        <Alert
          type="error"
          showIcon
          icon={<StopOutlined />}
          style={{ marginBottom: 12, fontSize: 12 }}
          title={`AI access blocked${snap.blockedUntilUtc ? ` until ${dayjs(snap.blockedUntilUtc).format('YYYY-MM-DD HH:mm')}` : ''}${snap.blockedReason ? ` — ${snap.blockedReason}` : ''}`}
        />
      )}

      {/* Monthly summary card */}
      <div
        style={{
          background: 'var(--bg-surface)',
          border: '1px solid var(--border)',
          borderRadius: 8,
          padding: '12px 14px',
          marginBottom: 14,
        }}
      >
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 6 }}>
          <Space size={6}>
            <Tag color={TIER_COLORS[snap.tierCode] ?? 'default'} style={{ margin: 0 }}>{snap.tierCode}</Tag>
            {snap.monthlyBudgetMicroUsdOverride != null && (
              <Tag color="geekblue" style={{ margin: 0, fontSize: 10 }}>Custom Override</Tag>
            )}
          </Space>
          <Text strong style={{ fontSize: 13 }}>
            {formatMicroUsd(snap.monthlyUsedMicroUsd)} / {formatMicroUsd(snap.effectiveMonthlyBudgetMicroUsd)}
          </Text>
        </div>
        <Progress
          percent={pct}
          size="small"
          status={pct >= 100 ? 'exception' : pct >= 80 ? 'active' : 'normal'}
        />
        <div style={{ fontSize: 11, color: 'var(--text-muted)', marginTop: 2 }}>
          Resets: {dayjs(snap.resetAtUtc).format('YYYY-MM-DD')} UTC
        </div>
      </div>

      {/* Capability quotas */}
      <Text strong style={{ fontSize: 12, display: 'block', marginBottom: 6 }}>
        Capability Quotas &amp; Spend
      </Text>
      <Table
        dataSource={snap.capabilities}
        columns={capColumns}
        rowKey="capability"
        size="small"
        pagination={false}
        style={{ marginBottom: 16 }}
      />

      {/* Usage ledger */}
      <Text strong style={{ fontSize: 12, display: 'block', marginBottom: 6 }}>
        Usage Ledger ({detail.totalLedgerCount})
      </Text>
      <Table
        dataSource={detail.ledgerEntries}
        columns={ledgerColumns}
        rowKey="id"
        size="small"
        loading={loading}
        pagination={{
          current: page,
          pageSize: compact ? 8 : 15,
          total: detail.totalLedgerCount,
          size: 'small',
          onChange: (p) => {
            setPage(p);
            setLoading(true);
          },
        }}
      />

      <UserBudgetPolicyModal
        open={policyOpen}
        userId={userId}
        userLabel={detail.username || detail.email}
        snapshot={snap}
        tiers={tiers}
        onClose={() => setPolicyOpen(false)}
        onSaved={handleSaved}
      />

      <UserBudgetBonusModal
        open={bonusOpen}
        userId={userId}
        userLabel={detail.username || detail.email}
        currentBudgetMicroUsd={snap.effectiveMonthlyBudgetMicroUsd}
        onClose={() => setBonusOpen(false)}
        onSaved={handleSaved}
      />
    </div>
  );
}

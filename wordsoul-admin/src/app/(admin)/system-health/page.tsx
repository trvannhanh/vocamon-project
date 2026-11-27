'use client';

import React, { useState, useEffect } from 'react';
import { Button, Alert, App } from 'antd';
import { ReloadOutlined } from '@ant-design/icons';
import { authApi, endpoints } from '@/services/api';
import { useAuth } from '@/contexts/AuthContext';
import dayjs from 'dayjs';

interface HealthStats {
  status: string;
  uptime: string;
  uptimeSeconds?: number;
  database: string;
  redis?: string;
  activeBattles?: number;
  timestamp: string;
}

function HealthRow({
  label,
  value,
  status,
}: {
  label: string;
  value: string;
  status: 'healthy' | 'warning' | 'error' | 'neutral';
}) {
  const dotColor = {
    healthy: 'var(--success)',
    warning: 'var(--warning)',
    error: 'var(--danger)',
    neutral: 'var(--text-muted)',
  }[status];

  return (
    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', padding: '9px 0', borderBottom: '1px solid var(--border)' }}>
      <span style={{ fontSize: 13, color: 'var(--text-secondary)' }}>{label}</span>
      <span style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: 13, fontWeight: 500, color: 'var(--text-primary)' }}>
        <span style={{ width: 7, height: 7, borderRadius: '50%', background: dotColor, display: 'inline-block', flexShrink: 0 }} />
        {value}
      </span>
    </div>
  );
}

export default function SystemHealthPage() {
  const { user } = useAuth();
  const [health, setHealth] = useState<HealthStats | null>(null);
  const [loading, setLoading] = useState(false);
  const [maintenanceBusy, setMaintenanceBusy] = useState<string | null>(null);
  const { message } = App.useApp();

  const fetchHealth = async () => {
    setLoading(true);
    try {
      const { data } = await authApi.get<HealthStats>(endpoints.systemHealth);
      setHealth(data);
    } catch {
      message.error('Failed to load system health');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (user?.role !== 'SuperAdmin') return;
    let active = true;
    (async () => {
      try {
        const { data } = await authApi.get<HealthStats>(endpoints.systemHealth);
        if (active) setHealth(data);
      } catch {
        if (active) message.error('Failed to load system health');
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
          message="Access Restricted"
          description="This page is only accessible to SuperAdmins."
          type="error"
          showIcon
        />
      </div>
    );
  }

  const getDbStatus = (): 'healthy' | 'error' | 'neutral' => {
    if (!health) return 'neutral';
    return health.database === 'Connected' || health.database === 'Healthy' ? 'healthy' : 'error';
  };

  const getRedisStatus = (): 'healthy' | 'warning' | 'error' | 'neutral' => {
    if (!health?.redis) return 'neutral';
    if (health.redis === 'Connected') return 'healthy';
    if (health.redis === 'NotConfigured') return 'warning';
    return 'error';
  };

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">System Health</h1>
          <p className="page-subtitle">Monitor live database/Redis connectivity, active battles, and run maintenance tasks.</p>
        </div>
        <Button size="small" icon={<ReloadOutlined />} onClick={fetchHealth} loading={loading}>
          Refresh
        </Button>
      </div>

      {/* Health strip */}
      <div
        style={{
          display: 'grid',
          gridTemplateColumns: 'repeat(auto-fill, minmax(190px, 1fr))',
          gap: 10,
          marginBottom: 20,
        }}
      >
        {[
          {
            label: 'API Status',
            value: health?.status ?? '—',
            status: (health?.status === 'Healthy' ? 'healthy' : health?.status === 'Degraded' ? 'warning' : health ? 'error' : 'neutral') as 'healthy' | 'warning' | 'error' | 'neutral',
          },
          {
            label: 'Database',
            value: health?.database ?? '—',
            status: getDbStatus(),
          },
          {
            label: 'Redis Cache',
            value: health?.redis ?? '—',
            status: getRedisStatus(),
          },
          {
            label: 'Process Uptime',
            value: health?.uptime ?? '—',
            status: (health ? 'healthy' : 'neutral') as 'healthy' | 'neutral',
          },
          {
            label: 'Last Checked',
            value: health ? dayjs(health.timestamp).format('HH:mm:ss') : '—',
            status: 'neutral' as const,
          },
        ].map(item => (
          <div
            key={item.label}
            style={{
              background: 'var(--bg-surface)',
              border: '1px solid var(--border)',
              borderRadius: 8,
              padding: '12px 16px',
            }}
          >
            <div style={{ fontSize: 11, fontWeight: 600, color: 'var(--text-muted)', textTransform: 'uppercase', letterSpacing: '0.05em', marginBottom: 6 }}>
              {item.label}
            </div>
            <div style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: 14, fontWeight: 600, color: 'var(--text-primary)' }}>
              <span
                style={{
                  width: 7,
                  height: 7,
                  borderRadius: '50%',
                  background:
                    item.status === 'healthy'
                      ? 'var(--success)'
                      : item.status === 'warning'
                        ? 'var(--warning)'
                        : item.status === 'error'
                          ? 'var(--danger)'
                          : 'var(--text-muted)',
                  display: 'inline-block',
                  flexShrink: 0,
                }}
              />
              {item.value}
            </div>
          </div>
        ))}
      </div>

      {/* Maintenance & Live Runtime */}
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 14 }}>
        <div style={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 8, overflow: 'hidden' }}>
          <div style={{ padding: '12px 16px', borderBottom: '1px solid var(--border)' }}>
            <span style={{ fontSize: 13, fontWeight: 600, color: 'var(--text-primary)' }}>Maintenance</span>
          </div>
          <div style={{ padding: '12px 16px', display: 'flex', flexDirection: 'column', gap: 10 }}>
            <div
              style={{
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'center',
                padding: '10px 12px',
                borderRadius: 6,
                background: 'var(--danger-bg)',
                border: '1px solid #FECACA',
              }}
            >
              <div>
                <div style={{ fontSize: 13, fontWeight: 500, color: 'var(--text-primary)' }}>Flush Redis Cache</div>
                <div style={{ fontSize: 11, color: 'var(--text-muted)', marginTop: 2 }}>
                  Delete cached `wordsoul:*` keys in the configured Redis instance.
                </div>
              </div>
              <Button
                size="small"
                danger
                loading={maintenanceBusy === 'redis'}
                disabled={health?.redis === 'Disconnected'}
                onClick={async () => {
                  setMaintenanceBusy('redis');
                  try {
                    const { data } = await authApi.post<{ message?: string }>(endpoints.redisFlush);
                    message.success(data?.message || 'Redis cache flushed');
                  } catch (err: unknown) {
                    const msg = (err as { response?: { data?: { message?: string } } })?.response?.data?.message;
                    message.error(msg || 'Failed to flush Redis cache');
                  } finally {
                    setMaintenanceBusy(null);
                  }
                }}
              >
                Flush
              </Button>
            </div>
            <div
              style={{
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'center',
                padding: '10px 12px',
                borderRadius: 6,
                background: 'var(--bg-muted)',
                border: '1px solid var(--border)',
              }}
            >
              <div>
                <div style={{ fontSize: 13, fontWeight: 500, color: 'var(--text-primary)' }}>Database Cleanup</div>
                <div style={{ fontSize: 11, color: 'var(--text-muted)', marginTop: 2 }}>
                  Clear expired refresh tokens and prune system/activity logs older than 365 days.
                </div>
              </div>
              <Button
                size="small"
                loading={maintenanceBusy === 'db'}
                onClick={async () => {
                  setMaintenanceBusy('db');
                  try {
                    const { data } = await authApi.post<{ message?: string }>(endpoints.dbCleanup);
                    message.success(data?.message || 'Cleanup completed');
                  } catch {
                    message.error('Database cleanup failed');
                  } finally {
                    setMaintenanceBusy(null);
                  }
                }}
              >
                Run
              </Button>
            </div>
          </div>
        </div>

        {/* Runtime Hub Summary */}
        <div style={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 8, overflow: 'hidden' }}>
          <div style={{ padding: '12px 16px', borderBottom: '1px solid var(--border)' }}>
            <span style={{ fontSize: 13, fontWeight: 600, color: 'var(--text-primary)' }}>Realtime &amp; Battle Runtime</span>
          </div>
          <div style={{ padding: '4px 16px' }}>
            <HealthRow
              label="Active Battle Sessions"
              value={health ? `${health.activeBattles ?? 0} in-progress / paused` : '—'}
              status={health ? 'healthy' : 'neutral'}
            />
            <HealthRow
              label="Notification Hub (/notificationHub)"
              value={health?.status === 'Healthy' || health?.status === 'Degraded' ? 'Endpoint Mapped' : 'Unavailable'}
              status={health?.database === 'Connected' ? 'healthy' : 'neutral'}
            />
            <HealthRow
              label="Battle Hub (/battleHub)"
              value={health?.database === 'Connected' ? 'Endpoint Mapped' : 'Unavailable'}
              status={health?.database === 'Connected' ? 'healthy' : 'neutral'}
            />
          </div>
        </div>
      </div>
    </div>
  );
}

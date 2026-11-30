'use client';

import React, { useState, useEffect, useCallback } from 'react';
import { Form, Input, InputNumber, Switch, Button, Alert, App, Tag } from 'antd';
import { ReloadOutlined, SaveOutlined } from '@ant-design/icons';
import { authApi, endpoints } from '@/services/api';
import { useAuth } from '@/contexts/AuthContext';

interface SystemConfig {
  key: string;
  value: string;
  dataType: string;
  description: string;
  category: string;
  minValue?: number;
  maxValue?: number;
  isLiveEditable: boolean;
  lastUpdatedAt: string;
  lastUpdatedBy?: string;
}

// ── Section component ─────────────────────────────────────────────────────────
function ConfigSection({
  title,
  description,
  configs,
}: {
  title: string;
  description?: string;
  configs: SystemConfig[];
}) {
  return (
    <div style={{ marginBottom: 24 }}>
      <div style={{ marginBottom: 14 }}>
        <div style={{ fontSize: 13, fontWeight: 600, color: 'var(--text-primary)', marginBottom: 2 }}>{title}</div>
        {description && <div style={{ fontSize: 12, color: 'var(--text-muted)' }}>{description}</div>}
      </div>
      <div
        style={{
          display: 'grid',
          gridTemplateColumns: 'repeat(auto-fill, minmax(280px, 1fr))',
          gap: 12,
        }}
      >
        {configs.map(c => (
          <div
            key={c.key}
            style={{
              background: 'var(--bg-muted)',
              border: '1px solid var(--border)',
              borderRadius: 6,
              padding: '10px 12px',
            }}
          >
            <Form.Item
              name={c.key}
              valuePropName={c.dataType === 'Boolean' ? 'checked' : 'value'}
              label={
                <div>
                  <span style={{ fontSize: 12, fontWeight: 600, color: 'var(--text-primary)', fontFamily: 'monospace' }}>
                    {c.key}
                  </span>
                  {!c.isLiveEditable && (
                    <Tag color="default" style={{ marginLeft: 6, fontSize: 10 }}>
                      managed
                    </Tag>
                  )}
                  {c.description && (
                    <div style={{ fontSize: 11, color: 'var(--text-muted)', fontWeight: 400, fontFamily: 'inherit', marginTop: 1 }}>
                      {c.description}
                    </div>
                  )}
                </div>
              }
              style={{ marginBottom: 0 }}
            >
              {c.dataType === 'Boolean' ? (
                <Switch size="small" disabled={!c.isLiveEditable} />
              ) : c.dataType === 'Integer' || c.dataType === 'Float' ? (
                <InputNumber
                  size="small"
                  style={{ width: '100%' }}
                  step={c.dataType === 'Float' ? 0.01 : 1}
                  min={c.minValue}
                  max={c.maxValue}
                  disabled={!c.isLiveEditable}
                />
              ) : (
                <Input size="small" disabled={!c.isLiveEditable} />
              )}
            </Form.Item>
          </div>
        ))}
      </div>
    </div>
  );
}

// ── Page ──────────────────────────────────────────────────────────────────────
export default function SystemConfigPage() {
  const { user } = useAuth();
  const [configs, setConfigs] = useState<SystemConfig[]>([]);
  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [form] = Form.useForm();
  const { message } = App.useApp();

  const fetchConfigs = useCallback(async () => {
    setLoading(true);
    try {
      const { data } = await authApi.get<SystemConfig[]>(endpoints.systemConfig);
      setConfigs(data);
      const initialValues: Record<string, unknown> = {};
      data.forEach(c => {
        if (c.dataType === 'Boolean') {
          initialValues[c.key] = c.value.toLowerCase() === 'true';
        } else if (c.dataType === 'Integer' || c.dataType === 'Float') {
          initialValues[c.key] = Number(c.value);
        } else {
          initialValues[c.key] = c.value;
        }
      });
      form.setFieldsValue(initialValues);
    } catch {
      message.error('Failed to load configurations');
    } finally {
      setLoading(false);
    }
  }, [form, message]);

  useEffect(() => {
    if (user?.role !== 'SuperAdmin') return;

    const timeoutId = window.setTimeout(() => {
      void fetchConfigs();
    }, 0);

    return () => window.clearTimeout(timeoutId);
  }, [fetchConfigs, user?.role]);

  const onFinish = async (values: Record<string, unknown>) => {
    setSaving(true);
    try {
      const updated = configs.map(c => ({
        key: c.key,
        value: String(values[c.key]),
      }));
      await authApi.put(endpoints.systemConfig, updated);
      message.success('Configuration saved');
      fetchConfigs();
    } catch {
      message.error('Failed to save configuration');
    } finally {
      setSaving(false);
    }
  };

  if (user?.role !== 'SuperAdmin') {
    return (
      <div style={{ maxWidth: 480, margin: '40px auto' }}>
        <Alert
          title="Access Restricted"
          description="This page is only accessible to SuperAdmins."
          type="error"
          showIcon
        />
      </div>
    );
  }

  const generalConfigs  = configs.filter(c => c.category === 'GENERAL');
  const learningConfigs = configs.filter(c => c.category === 'LEARNING');
  const srsConfigs      = configs.filter(c => c.category === 'SRS');
  const gameConfigs     = configs.filter(c => c.category === 'GAME_BALANCE');
  const systemConfigs   = configs.filter(c => c.category === 'SYSTEM');

  return (
    <div>
      {/* Page Header */}
      <div className="page-header">
        <div>
          <h1 className="page-title">System Configuration</h1>
          <p className="page-subtitle">Manage core algorithm parameters and game balance constants.</p>
        </div>
        <div style={{ display: 'flex', gap: 8 }}>
          <Button size="small" icon={<ReloadOutlined />} onClick={fetchConfigs} loading={loading}>
            Refresh
          </Button>
          <Button
            type="primary"
            size="small"
            icon={<SaveOutlined />}
            onClick={() => form.submit()}
            loading={saving}
          >
            Save Changes
          </Button>
        </div>
      </div>

      <Alert
        title="Caution: Live Configuration"
        description="Changes to SRS constants take effect immediately and will affect next-review interval calculations for all active users."
        type="warning"
        showIcon
        style={{ marginBottom: 20, borderRadius: 8 }}
      />

      <Form form={form} layout="vertical" onFinish={onFinish} disabled={loading || saving}>
        {generalConfigs.length > 0 && (
          <div style={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 8, padding: '20px 24px', marginBottom: 16 }}>
            <ConfigSection
              title="General"
              description="Application-level settings such as registration, display name, and maintenance mode."
              configs={generalConfigs}
            />
          </div>
        )}
        {learningConfigs.length > 0 && (
          <div style={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 8, padding: '20px 24px', marginBottom: 16 }}>
            <ConfigSection
              title="Learning Session"
              description="Controls session size and learning flow parameters."
              configs={learningConfigs}
            />
          </div>
        )}
        <div style={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 8, padding: '20px 24px', marginBottom: 16 }}>
          <ConfigSection
            title="SRS Algorithm (SM-2 & FSRS Shadow)"
            description="Controls spaced repetition scheduling (SM-2) and FSRS-5 shadow retention settings."
            configs={srsConfigs}
          />
        </div>
        <div style={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 8, padding: '20px 24px', marginBottom: 16 }}>
          <ConfigSection
            title="Game Balance & Rewards"
            description="Controls XP multipliers, AP economy, and progression thresholds."
            configs={gameConfigs}
          />
        </div>
        <div style={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 8, padding: '20px 24px' }}>
          <ConfigSection
            title="System Settings"
            description="Controls background jobs, logs retention, and system-level operations."
            configs={systemConfigs}
          />
        </div>
      </Form>
    </div>
  );
}

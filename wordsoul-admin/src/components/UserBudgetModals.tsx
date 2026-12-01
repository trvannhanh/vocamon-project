'use client';

import React, { useState } from 'react';
import {
  Alert, App, Button, Col, DatePicker, Form, Input, InputNumber, Modal, Row, Select, Space, Switch, Tag, Typography,
} from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import axios from 'axios';
import { authApi, endpoints } from '@/services/api';
import { formatMicroUsd } from '@/utils/aiStudio';
import {
  microUsdToUsd,
  TIER_COLORS,
  usdToMicroUsd,
  type UserBudgetSnapshot,
  type UserBudgetTierConfig,
} from '@/types/userBudget';

const { Text } = Typography;

function extractError(err: unknown, fallback: string): string {
  if (!axios.isAxiosError(err)) return fallback;
  const data = err.response?.data as { message?: string; Message?: string; detail?: string; title?: string } | undefined;
  return data?.message ?? data?.Message ?? data?.detail ?? data?.title ?? fallback;
}

// ── Policy Modal ──────────────────────────────────────────────────────────────

interface PolicyModalProps {
  open: boolean;
  userId: number | null;
  userLabel?: string;
  snapshot: UserBudgetSnapshot | null;
  tiers: UserBudgetTierConfig[];
  onClose: () => void;
  onSaved: (updated: UserBudgetSnapshot) => void;
}

interface PolicyFormValues {
  tierCode: string;
  monthlyBudgetUsdOverride?: number | null;
  dailyAiCoachLimitOverride?: number | null;
  dailyPronunciationLimitOverride?: number | null;
  dailyAiVocabLimitOverride?: number | null;
  isAiBlocked: boolean;
  blockedReason?: string;
  blockedUntil?: Dayjs | null;
}

function PolicyModalBody({
  userId,
  snapshot,
  tiers,
  onClose,
  onSaved,
}: {
  userId: number;
  snapshot: UserBudgetSnapshot;
  tiers: UserBudgetTierConfig[];
  onClose: () => void;
  onSaved: (updated: UserBudgetSnapshot) => void;
}) {
  const { message } = App.useApp();
  const [form] = Form.useForm<PolicyFormValues>();
  const [saving, setSaving] = useState(false);
  const isBlocked = Form.useWatch('isAiBlocked', form);

  const handleSubmit = async () => {
    try {
      const values = await form.validateFields();
      setSaving(true);
      const { data } = await authApi.put<UserBudgetSnapshot>(endpoints.userBudgetPolicy(userId), {
        tierCode: values.tierCode,
        monthlyBudgetMicroUsdOverride:
          values.monthlyBudgetUsdOverride == null
            ? null
            : usdToMicroUsd(values.monthlyBudgetUsdOverride),
        dailyAiCoachLimitOverride: values.dailyAiCoachLimitOverride ?? null,
        dailyPronunciationLimitOverride: values.dailyPronunciationLimitOverride ?? null,
        dailyAiVocabLimitOverride: values.dailyAiVocabLimitOverride ?? null,
        isAiBlocked: Boolean(values.isAiBlocked),
        blockedReason: values.isAiBlocked ? values.blockedReason?.trim() || null : null,
        blockedUntilUtc:
          values.isAiBlocked && values.blockedUntil ? values.blockedUntil.toISOString() : null,
      });
      message.success('User budget policy updated');
      onSaved(data);
      onClose();
    } catch (err) {
      if (err && typeof err === 'object' && 'errorFields' in err) return;
      message.error(extractError(err, 'Failed to update budget policy'));
    } finally {
      setSaving(false);
    }
  };

  return (
    <Form
      form={form}
      layout="vertical"
      style={{ marginTop: 12 }}
      initialValues={{
        tierCode: snapshot.tierCode || 'Free',
        monthlyBudgetUsdOverride:
          snapshot.monthlyBudgetMicroUsdOverride == null
            ? null
            : microUsdToUsd(snapshot.monthlyBudgetMicroUsdOverride),
        dailyAiCoachLimitOverride: snapshot.dailyAiCoachLimitOverride ?? null,
        dailyPronunciationLimitOverride: snapshot.dailyPronunciationLimitOverride ?? null,
        dailyAiVocabLimitOverride: snapshot.dailyAiVocabLimitOverride ?? null,
        isAiBlocked: snapshot.isAiBlocked,
        blockedReason: snapshot.blockedReason ?? '',
        blockedUntil: snapshot.blockedUntilUtc ? dayjs(snapshot.blockedUntilUtc) : null,
      }}
    >
      <Row gutter={12}>
        <Col span={12}>
          <Form.Item name="tierCode" label="Budget Tier" rules={[{ required: true }]}>
            <Select
              options={tiers.map(t => ({
                value: t.tierCode,
                label: (
                  <Space size={6}>
                    <Tag color={TIER_COLORS[t.tierCode] ?? 'default'} style={{ margin: 0 }}>
                      {t.tierCode}
                    </Tag>
                    <Text type="secondary" style={{ fontSize: 12 }}>
                      {formatMicroUsd(t.monthlyBudgetMicroUsd)}/mo
                    </Text>
                  </Space>
                ),
              }))}
            />
          </Form.Item>
        </Col>
        <Col span={12}>
          <Form.Item
            name="monthlyBudgetUsdOverride"
            label="Monthly Budget Override (USD)"
            extra="Leave blank to inherit Tier default. Set 0 to lock paid usage."
          >
            <InputNumber min={0} step={0.05} precision={4} prefix="$" style={{ width: '100%' }} placeholder="Tier default" />
          </Form.Item>
        </Col>
      </Row>

      <Row gutter={12}>
        <Col span={8}>
          <Form.Item name="dailyAiCoachLimitOverride" label="Daily AI Coach">
            <InputNumber min={0} style={{ width: '100%' }} placeholder="Default" />
          </Form.Item>
        </Col>
        <Col span={8}>
          <Form.Item name="dailyPronunciationLimitOverride" label="Daily Pronunciation">
            <InputNumber min={0} style={{ width: '100%' }} placeholder="Default" />
          </Form.Item>
        </Col>
        <Col span={8}>
          <Form.Item name="dailyAiVocabLimitOverride" label="Daily AI Vocab">
            <InputNumber min={0} style={{ width: '100%' }} placeholder="Default" />
          </Form.Item>
        </Col>
      </Row>

      <Form.Item name="isAiBlocked" label="Block AI & Speech Access" valuePropName="checked">
        <Switch />
      </Form.Item>

      {isBlocked && (
        <Row gutter={12}>
          <Col span={14}>
            <Form.Item name="blockedReason" label="Block Reason">
              <Input maxLength={300} placeholder="e.g. Automated abuse detected" />
            </Form.Item>
          </Col>
          <Col span={10}>
            <Form.Item name="blockedUntil" label="Blocked Until (UTC, optional)">
              <DatePicker showTime style={{ width: '100%' }} placeholder="Indefinite" />
            </Form.Item>
          </Col>
        </Row>
      )}

      <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8, marginTop: 8 }}>
        <Button onClick={onClose}>Cancel</Button>
        <Button type="primary" loading={saving} onClick={handleSubmit}>
          Save Policy
        </Button>
      </div>
    </Form>
  );
}

export function UserBudgetPolicyModal({
  open,
  userId,
  userLabel,
  snapshot,
  tiers,
  onClose,
  onSaved,
}: PolicyModalProps) {
  return (
    <Modal
      open={open}
      onCancel={onClose}
      footer={null}
      title={`Edit Budget Policy${userLabel ? ` — ${userLabel}` : ''}`}
      width={600}
      destroyOnHidden
    >
      {open && userId != null && snapshot && (
        <PolicyModalBody
          userId={userId}
          snapshot={snapshot}
          tiers={tiers}
          onClose={onClose}
          onSaved={onSaved}
        />
      )}
    </Modal>
  );
}

// ── Grant Bonus Modal (SuperAdmin) ────────────────────────────────────────────

interface BonusModalProps {
  open: boolean;
  userId: number | null;
  userLabel?: string;
  currentBudgetMicroUsd: number;
  onClose: () => void;
  onSaved: (updated: UserBudgetSnapshot) => void;
}

function BonusModalBody({
  userId,
  currentBudgetMicroUsd,
  onClose,
  onSaved,
}: {
  userId: number;
  currentBudgetMicroUsd: number;
  onClose: () => void;
  onSaved: (updated: UserBudgetSnapshot) => void;
}) {
  const { message } = App.useApp();
  const [form] = Form.useForm<{ bonusUsd: number; reason?: string }>();
  const [saving, setSaving] = useState(false);
  const bonusUsd = Form.useWatch('bonusUsd', form) ?? 0;

  const handleSubmit = async () => {
    try {
      const values = await form.validateFields();
      const bonusMicroUsd = usdToMicroUsd(values.bonusUsd);
      if (bonusMicroUsd <= 0) {
        message.warning('Bonus amount must be greater than 0.');
        return;
      }
      setSaving(true);
      const { data } = await authApi.post<UserBudgetSnapshot>(endpoints.userBudgetGrantBonus(userId), {
        bonusMicroUsd,
        reason: values.reason?.trim() || null,
      });
      message.success(`Granted +${formatMicroUsd(bonusMicroUsd)} monthly bonus`);
      onSaved(data);
      onClose();
    } catch (err) {
      if (err && typeof err === 'object' && 'errorFields' in err) return;
      message.error(extractError(err, 'Failed to grant budget bonus'));
    } finally {
      setSaving(false);
    }
  };

  return (
    <Form
      form={form}
      layout="vertical"
      style={{ marginTop: 12 }}
      initialValues={{ bonusUsd: 0.1, reason: '' }}
    >
      <Alert
        type="info"
        showIcon
        style={{ marginBottom: 12, fontSize: 12 }}
        title={`Current effective cap: ${formatMicroUsd(currentBudgetMicroUsd)} → New cap: ${formatMicroUsd(currentBudgetMicroUsd + usdToMicroUsd(bonusUsd))}`}
      />
      <Form.Item
        name="bonusUsd"
        label="Bonus Amount (USD)"
        rules={[{ required: true, message: 'Enter bonus amount' }]}
      >
        <InputNumber min={0.01} max={10} step={0.05} precision={4} prefix="$" style={{ width: '100%' }} />
      </Form.Item>
      <Space wrap style={{ marginBottom: 12 }}>
        {[0.1, 0.25, 0.5, 1.0].map(v => (
          <Button key={v} size="small" onClick={() => form.setFieldValue('bonusUsd', v)}>
            +${v.toFixed(2)}
          </Button>
        ))}
      </Space>
      <Form.Item name="reason" label="Reason (Audit Log)">
        <Input.TextArea rows={2} maxLength={300} placeholder="e.g. Support compensation / Beta reward" />
      </Form.Item>
      <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8 }}>
        <Button onClick={onClose}>Cancel</Button>
        <Button type="primary" loading={saving} onClick={handleSubmit}>
          Grant Bonus
        </Button>
      </div>
    </Form>
  );
}

export function UserBudgetBonusModal({
  open,
  userId,
  userLabel,
  currentBudgetMicroUsd,
  onClose,
  onSaved,
}: BonusModalProps) {
  return (
    <Modal
      open={open}
      onCancel={onClose}
      footer={null}
      title={`Grant Monthly Budget Bonus${userLabel ? ` — ${userLabel}` : ''}`}
      width={460}
      destroyOnHidden
    >
      {open && userId != null && (
        <BonusModalBody
          userId={userId}
          currentBudgetMicroUsd={currentBudgetMicroUsd}
          onClose={onClose}
          onSaved={onSaved}
        />
      )}
    </Modal>
  );
}

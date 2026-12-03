'use client';

import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Alert, App, Button, Card, Checkbox, Col, Descriptions, Empty, Form, Input, Modal, Progress, Radio, Row, Select, Space, Spin, Statistic, Table, Tag, Typography } from 'antd';
import { CheckOutlined, CloseOutlined, LockOutlined, ReloadOutlined, SaveOutlined, UnlockOutlined } from '@ant-design/icons';
import { isAxiosError } from 'axios';
import { useAuth } from '@/contexts/AuthContext';
import { authApi, endpoints } from '@/services/api';
import { useAiContentCollaboration } from './useAiContentCollaboration';

const { Text, Title } = Typography;

type AiContent = {
  word: string;
  meaning: string;
  pronunciation: string;
  partOfSpeech: string;
  cefrLevel: string;
  description: string;
  exampleSentence: string;
};

type Revision = {
  revisionNumber: number;
  action: string;
  actorUserId: number;
  createdAtUtc: string;
  rightsCleared: boolean;
  reason?: string;
  decisionCategory: 'OTHER' | 'COPYRIGHT' | 'PEDAGOGY' | 'SAFETY';
};

type ModerationItem = {
  id: string;
  requestedByUserId: number;
  headword: string;
  content: AiContent;
  contractVersion: string;
  modelName: string;
  modelVersion: string;
  promptTemplateId: string;
  qualityPolicyVersion: string;
  generatedAtUtc: string;
  expiresAtUtc: string;
  archivedAtUtc?: string;
  governancePolicyVersion: string;
  generationCostTokens: number;
  moderationStatus: string;
  currentRevision: number;
  versionDigest: string;
  origin: string;
  isHumanEdited: boolean;
  editedByUserId?: number;
  editedAtUtc?: string;
  revisions: Revision[];
};

type ConflictField = {
  field: string;
  baseValue?: string;
  currentValue?: string;
  attemptedValue?: string;
  kind: string;
};

const aiContentFields = new Set<keyof AiContent>([
  'word', 'meaning', 'pronunciation', 'partOfSpeech', 'cefrLevel', 'description', 'exampleSentence',
]);

function isAiContentField(field: string): field is keyof AiContent {
  return aiContentFields.has(field as keyof AiContent);
}

type VersionConflictReport = {
  conflictId: string;
  attemptedVersionDigest: string;
  currentVersionDigest: string;
  fields: ConflictField[];
  currentRecord: ModerationItem;
};

type AiContentMetrics = {
  periodStartUtc: string;
  periodEndUtc: string;
  policyVersion: string;
  totalDraftsGenerated: number;
  finalizedDrafts: number;
  pendingDrafts: number;
  expiredDrafts: number;
  directApprovals: number;
  editedApprovals: number;
  qualityRejections: number;
  safetyRejections: number;
  directApprovalRate: number;
  humanEditRate: number;
  qualityRejectionRate: number;
  safetyRejectionRate: number;
  totalGenerationOperations: number;
  totalTokensConsumed: number;
  estimatedCostMicroUsd: number;
  monthlyBudgetMicroUsd: number;
  budgetUtilizationPercent: number;
  pricingVersion: string;
  alertCodes: string[];
};

const partOfSpeechOptions = [
  'noun', 'verb', 'adjective', 'adverb', 'pronoun', 'preposition',
  'conjunction', 'interjection', 'determiner', 'auxiliaryverb', 'particle',
].map(value => ({ value, label: value }));
const cefrOptions = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'].map(value => ({ value, label: value }));

function apiError(error: unknown) {
  if (!isAxiosError(error)) return { status: 0, code: 'UNKNOWN_ERROR' };
  const data = error.response?.data as {
    code?: string;
    Code?: string;
    title?: string;
    conflict?: Omit<VersionConflictReport, 'currentRecord'> & { current: ModerationItem };
    conflictReport?: VersionConflictReport;
    details?: { conflictReport?: VersionConflictReport };
  } | undefined;
  const conflictReport = data?.conflict
    ? { ...data.conflict, currentRecord: data.conflict.current }
    : data?.conflictReport ?? data?.details?.conflictReport;
  return {
    status: error.response?.status ?? 0,
    code: data?.code ?? data?.Code ?? data?.title ?? 'REQUEST_FAILED',
    conflictReport,
  };
}

const usdFormatter = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });
const utcDateFormatter = new Intl.DateTimeFormat('en-US', { dateStyle: 'medium', timeZone: 'UTC' });

function formatUsd(microUsd: number) {
  return usdFormatter.format(microUsd / 1_000_000);
}

function formatMetricsPeriod(startUtc: string, endUtc: string) {
  return `${utcDateFormatter.format(new Date(startUtc))} – ${utcDateFormatter.format(new Date(endUtc).getTime() - 1)} UTC`;
}

export default function AiContentReviewPage() {
  const { message, modal } = App.useApp();
  const { user } = useAuth();
  const [form] = Form.useForm<AiContent>();
  const [items, setItems] = useState<ModerationItem[]>([]);
  const [metrics, setMetrics] = useState<AiContentMetrics>();
  const [metricsLoading, setMetricsLoading] = useState(true);
  const [metricsError, setMetricsError] = useState<string>();
  const [selectedId, setSelectedId] = useState<string>();
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [dirty, setDirty] = useState(false);
  const [rightsCleared, setRightsCleared] = useState(false);
  const [approvalNotes, setApprovalNotes] = useState('');
  const [conflict, setConflict] = useState<string>();
  const [conflictReport, setConflictReport] = useState<VersionConflictReport>();
  const [conflictDraft, setConflictDraft] = useState<AiContent>();
  const [rebaseChoices, setRebaseChoices] = useState<Record<string, 'current' | 'attempted'>>({});
  const [rebaseConflictId, setRebaseConflictId] = useState<string>();
  const [rebaseFromVersionDigest, setRebaseFromVersionDigest] = useState<string>();
  const [rejectOpen, setRejectOpen] = useState(false);
  const [rejectReason, setRejectReason] = useState('');
  const [rejectCategory, setRejectCategory] = useState<'OTHER' | 'COPYRIGHT' | 'PEDAGOGY' | 'SAFETY'>('PEDAGOGY');
  const [forceReleaseOpen, setForceReleaseOpen] = useState(false);
  const [forceReleaseReason, setForceReleaseReason] = useState('');

  const selected = useMemo(() => items.find(item => item.id === selectedId), [items, selectedId]);
  const formMountedRef = useRef(false);
  const pendingContentRef = useRef<AiContent | null>(null);
  const isOwnSubmission = selected && String(selected.requestedByUserId) === user?.id;
  const collaboration = useAiContentCollaboration(selectedId, isOwnSubmission !== true);
  const hasEditLease = Boolean(collaboration.snapshot?.canEdit && collaboration.snapshot?.isLeaseOwner && collaboration.snapshot?.leaseToken);
  const hasMutationAccess = Boolean(collaboration.snapshot?.canEdit && (
    !collaboration.snapshot.collaborationAvailable || hasEditLease
  ));
  const canRequestOwnRejectionLease = Boolean(
    isOwnSubmission && collaboration.snapshot?.canEdit && !dirty
  );
  const editorLocked = Boolean(selected && (!hasMutationAccess || isOwnSubmission));

  useEffect(() => {
    formMountedRef.current = Boolean(selected);
    if (selected && pendingContentRef.current) {
      form.setFieldsValue(pendingContentRef.current);
      pendingContentRef.current = null;
    }
  }, [selected, form]);

  const selectItem = useCallback((item: ModerationItem) => {
    setSelectedId(item.id);
    if (formMountedRef.current) {
      form.setFieldsValue(item.content);
      pendingContentRef.current = null;
    } else {
      pendingContentRef.current = item.content;
    }
    setDirty(false);
    setRightsCleared(false);
    setApprovalNotes('');
    setConflict(undefined);
    setConflictReport(undefined);
    setConflictDraft(undefined);
    setRebaseConflictId(undefined);
    setRebaseFromVersionDigest(undefined);
  }, [form]);

  const loadPending = useCallback(async (keepSelection = false) => {
    setLoading(true);
    try {
      const { data } = await authApi.get<ModerationItem[]>(endpoints.aiContentPending);
      setItems(data);
      const next = (keepSelection ? data.find(item => item.id === selectedId) : undefined) ?? data[0];
      if (next) selectItem(next);
      else setSelectedId(undefined);
    } catch (error) {
      message.error(`Could not load review queue (${apiError(error).code})`);
    } finally {
      setLoading(false);
    }
  }, [message, selectItem, selectedId]);

  const loadMetrics = useCallback(async () => {
    setMetricsLoading(true);
    setMetricsError(undefined);
    try {
      const { data } = await authApi.get<AiContentMetrics>(endpoints.aiContentMetrics);
      setMetrics(data);
    } catch (error) {
      const result = apiError(error);
      setMetricsError(`Could not load AI metrics (${result.code})`);
    } finally {
      setMetricsLoading(false);
    }
  }, []);

  // Initial queue synchronization intentionally owns the first loading-state transition.
  // eslint-disable-next-line react-hooks/set-state-in-effect, react-hooks/exhaustive-deps
  useEffect(() => { void loadPending(); void loadMetrics(); }, []);

  const choose = (item: ModerationItem) => {
    if (!dirty) return selectItem(item);
    modal.confirm({
      title: 'Discard unsaved edits?',
      content: 'Your current draft has not been saved.',
      okText: 'Discard',
      okButtonProps: { danger: true },
      onOk: () => selectItem(item),
    });
  };

  const refresh = () => {
    const refreshData = () => {
      void loadPending(true);
      void loadMetrics();
    };
    if (!dirty) return refreshData();
    modal.confirm({
      title: 'Discard unsaved edits?',
      content: 'Refreshing the queue will discard your current draft.',
      okText: 'Discard and refresh',
      okButtonProps: { danger: true },
      onOk: refreshData,
    });
  };

  const replaceSelected = (updated: ModerationItem) => {
    setItems(current => current.map(item => item.id === updated.id ? updated : item));
    selectItem(updated);
  };

  const handleFailure = (error: unknown, attemptedContent?: AiContent) => {
    const result = apiError(error);
    if (result.status === 409) {
      if (result.code === 'AI_CONTENT_VERSION_CONFLICT' && result.conflictReport) {
        setConflictReport(result.conflictReport);
        setConflictDraft(attemptedContent ?? form.getFieldsValue(true));
        setRebaseChoices(Object.fromEntries(result.conflictReport.fields.map(field => [
          field.field,
          field.kind === 'SERVER_ONLY' || field.kind === 'SAME_CHANGE' ? 'current' : 'attempted',
        ])));
      } else {
        setConflict('This item is locked or changed on the server. Your draft is preserved; refresh presence and try again.');
        void collaboration.load().catch(() => undefined);
      }
      return;
    }
    message.error(`${result.code} (${result.status || 'network'})`);
  };

  const keepServerVersion = () => {
    if (!conflictReport) return;
    replaceSelected(conflictReport.currentRecord);
    setConflictReport(undefined);
    setConflictDraft(undefined);
    setRebaseConflictId(undefined);
    setRebaseFromVersionDigest(undefined);
    void collaboration.acquire(conflictReport.currentRecord.id).catch(() => undefined);
  };

  const rebaseDraft = () => {
    if (!conflictReport || !conflictDraft) return;
    const content = { ...conflictReport.currentRecord.content, ...conflictDraft };
    for (const field of conflictReport.fields) {
      if (isAiContentField(field.field) && rebaseChoices[field.field] === 'current') {
        content[field.field] = conflictReport.currentRecord.content[field.field];
      }
    }
    setItems(current => current.map(item => item.id === conflictReport.currentRecord.id ? conflictReport.currentRecord : item));
    form.setFieldsValue(content);
    setDirty(true);
    setConflict(undefined);
    setRebaseConflictId(conflictReport.conflictId);
    setRebaseFromVersionDigest(conflictReport.attemptedVersionDigest);
    setConflictReport(undefined);
    setConflictDraft(undefined);
    void collaboration.acquire(conflictReport.currentRecord.id).catch(() => undefined);
  };

  const save = async () => {
    if (!selected) return;
    let content: AiContent;
    try { content = await form.validateFields(); } catch { return; }
    setSubmitting(true);
    try {
      const { data } = await authApi.put<ModerationItem>(endpoints.aiContentItem(selected.id), {
        expectedRevision: selected.currentRevision,
        expectedVersionDigest: selected.versionDigest,
        editLeaseToken: collaboration.snapshot?.leaseToken,
        rebaseConflictId,
        rebaseFromVersionDigest,
        content,
      });
      replaceSelected(data);
      await collaboration.acquire(data.id).catch(() => undefined);
      message.success('Revision saved');
    } catch (error) { handleFailure(error, content); }
    finally { setSubmitting(false); }
  };

  const approve = async () => {
    if (!selected || isOwnSubmission || !rightsCleared) return;
    setSubmitting(true);
    try {
      await authApi.post(endpoints.aiContentApprove(selected.id), {
        expectedRevision: selected.currentRevision,
        expectedVersionDigest: selected.versionDigest,
        editLeaseToken: collaboration.snapshot?.leaseToken,
        rightsCleared,
        approvalNotes: approvalNotes || undefined,
      });
      message.success('Content approved');
      await Promise.all([loadPending(), loadMetrics()]);
    } catch (error) { handleFailure(error); }
    finally { setSubmitting(false); }
  };

  const reject = async () => {
    if (!selected || !rejectReason.trim()) return;
    setSubmitting(true);
    try {
      let leaseToken = collaboration.snapshot?.leaseToken;
      if (isOwnSubmission && collaboration.snapshot?.collaborationAvailable && !leaseToken) {
        const acquired = await collaboration.acquire(selected.id);
        if (!acquired?.isLeaseOwner || !acquired.leaseToken) {
          setConflict('Another administrator is editing this record; rejection was not submitted.');
          return;
        }
        leaseToken = acquired.leaseToken;
      }
      await authApi.post(endpoints.aiContentReject(selected.id), {
        expectedRevision: selected.currentRevision,
        expectedVersionDigest: selected.versionDigest,
        editLeaseToken: leaseToken,
        reason: rejectReason.trim(),
        decisionCategory: rejectCategory,
      });
      message.success('Content rejected');
      setRejectOpen(false);
      setRejectReason('');
      setRejectCategory('PEDAGOGY');
      await Promise.all([loadPending(), loadMetrics()]);
    } catch (error) { handleFailure(error); }
    finally { setSubmitting(false); }
  };

  const extendTtl = async () => {
    if (!selected || dirty) return;
    setSubmitting(true);
    try {
      const { data } = await authApi.post<ModerationItem>(endpoints.aiContentRefresh(selected.id), {
        expectedRevision: selected.currentRevision,
        expectedVersionDigest: selected.versionDigest,
        editLeaseToken: collaboration.snapshot?.leaseToken,
      });
      replaceSelected(data);
      await collaboration.acquire(data.id).catch(() => undefined);
      message.success('Draft retention extended by 14 days');
    } catch (error) { handleFailure(error); }
    finally { setSubmitting(false); }
  };

  const forceRelease = async () => {
    if (user?.role !== 'SuperAdmin' || forceReleaseReason.trim().length < 10) return;
    setSubmitting(true);
    try {
      const released = await collaboration.forceRelease(forceReleaseReason.trim());
      if (!released?.collaborationAvailable) {
        message.error(released?.warningCode ?? 'Lease release could not be confirmed');
        return;
      }
      const acquired = await collaboration.acquire();
      if (!acquired?.isLeaseOwner) {
        message.warning('Lease was released, but another editor acquired it first.');
        return;
      }
      setForceReleaseOpen(false);
      setForceReleaseReason('');
      message.success('Editor lease released and acquired');
    } catch (error) {
      handleFailure(error);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div>
      <Space align="start" style={{ width: '100%', justifyContent: 'space-between', marginBottom: 16 }}>
        <div>
          <Title level={3} style={{ margin: 0 }}>AI content review</Title>
          <Text type="secondary">Human review is required before generated content can be materialized.</Text>
        </div>
        <Button icon={<ReloadOutlined />} onClick={refresh} loading={loading}>Refresh</Button>
      </Space>

      <Card
        size="small"
        title="AI quality & cost"
        extra={metrics && <Text type="secondary">{formatMetricsPeriod(metrics.periodStartUtc, metrics.periodEndUtc)}</Text>}
        style={{ marginBottom: 16 }}
      >
        {metricsLoading && !metrics ? (
          <div style={{ minHeight: 96, display: 'grid', placeItems: 'center' }}><Spin description="Loading AI metrics" /></div>
        ) : metricsError ? (
            <Alert
              type="error"
              showIcon
              title={metricsError}
              action={<Button size="small" onClick={() => void loadMetrics()}>Retry</Button>}
            />
        ) : metrics ? (
          <Spin spinning={metricsLoading}>
            <Space orientation="vertical" size={12} style={{ width: '100%' }}>
              <Row gutter={[16, 12]}>
                <Col xs={12} md={6}><Statistic title="Direct approval rate (DAR)" value={metrics.finalizedDrafts ? metrics.directApprovalRate : 'N/A'} precision={2} suffix={metrics.finalizedDrafts ? '%' : undefined} /><Text type="secondary">{metrics.directApprovals} drafts</Text></Col>
                <Col xs={12} md={6}><Statistic title="Human edit rate (HER)" value={metrics.finalizedDrafts ? metrics.humanEditRate : 'N/A'} precision={2} suffix={metrics.finalizedDrafts ? '%' : undefined} /><Text type="secondary">{metrics.editedApprovals} drafts</Text></Col>
                <Col xs={12} md={6}><Statistic title="Quality rejection" value={metrics.finalizedDrafts ? metrics.qualityRejectionRate : 'N/A'} precision={2} suffix={metrics.finalizedDrafts ? '%' : undefined} /><Text type="secondary">{metrics.qualityRejections} drafts</Text></Col>
                <Col xs={12} md={6}><Statistic title="Safety rejection" value={metrics.finalizedDrafts ? metrics.safetyRejectionRate : 'N/A'} precision={2} suffix={metrics.finalizedDrafts ? '%' : undefined} /><Text type="secondary">{metrics.safetyRejections} drafts</Text></Col>
              </Row>
              <Row gutter={[16, 12]} align="middle">
                <Col xs={24} md={8}>
                  <Statistic title="Estimated cost" value={formatUsd(metrics.estimatedCostMicroUsd)} />
                  <Text type="secondary">of {formatUsd(metrics.monthlyBudgetMicroUsd)} monthly budget</Text>
                </Col>
                <Col xs={24} md={8}>
                  <Text type="secondary">Budget utilization</Text>
                  <Progress
                    aria-label={`Budget utilization ${metrics.budgetUtilizationPercent.toFixed(2)} percent`}
                    percent={Math.max(0, Math.min(metrics.budgetUtilizationPercent, 100))}
                    status={metrics.budgetUtilizationPercent >= 100 ? 'exception' : 'normal'}
                    format={() => `${metrics.budgetUtilizationPercent.toFixed(2)}%`}
                  />
                </Col>
                <Col xs={24} md={8}>
                  <Text type="secondary">Alerts</Text>
                  <div style={{ marginTop: 8 }}>
                    {metrics.alertCodes.length === 0
                      ? <Tag color="success">No active alerts</Tag>
                      : <Space size={[4, 4]} wrap>{metrics.alertCodes.map(code => <Tag color="error" key={code} style={{ whiteSpace: 'normal', wordBreak: 'break-word' }}>{code}</Tag>)}</Space>}
                  </div>
                </Col>
              </Row>
            </Space>
          </Spin>
        ) : null}
      </Card>

      <Spin spinning={loading}>
        <Row gutter={[16, 16]}>
          <Col xs={24} lg={8}>
            <Card title={`Pending queue (${items.length})`} styles={{ body: { padding: 0 } }}>
              {items.length === 0 ? <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="No content awaiting review" /> : (
                <div style={{ display: 'flex', flexDirection: 'column' }}>
                  {items.map((item, idx) => (
                    <div
                      key={item.id}
                      role="button"
                      tabIndex={0}
                      onClick={() => choose(item)}
                      onKeyDown={e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); choose(item); } }}
                      style={{
                        cursor: 'pointer',
                        padding: 14,
                        background: item.id === selectedId ? 'var(--surface-hover)' : undefined,
                        borderBottom: idx < items.length - 1 ? '1px solid var(--border)' : undefined,
                      }}
                    >
                      <div style={{ marginBottom: 4 }}>
                        <Space><Text strong>{item.headword}</Text><Tag>r{item.currentRevision}</Tag></Space>
                      </div>
                      <Space orientation="vertical" size={0}>
                        <Text type="secondary">{item.content.meaning}</Text>
                        <Text type="secondary" style={{ fontSize: 12 }}>{new Date(item.generatedAtUtc).toLocaleString()}</Text>
                      </Space>
                    </div>
                  ))}
                </div>
              )}
            </Card>
          </Col>

          <Col xs={24} lg={16}>
            {!selected ? <Card><Empty description="Select an item to review" /></Card> : (
              <Space orientation="vertical" size={16} style={{ width: '100%' }}>
                {conflict && <Alert type="warning" showIcon title="Revision conflict" description={conflict} closable={{ onClose: () => setConflict(undefined) }} />}
                {isOwnSubmission && <Alert type="info" showIcon title="Separation of duties" description="You can reject this item, but another administrator must edit or approve it." />}
                {collaboration.snapshot && !collaboration.snapshot.collaborationAvailable && (
                  <Alert type="warning" showIcon title="Collaborative editing unavailable" description={collaboration.snapshot.warningCode ?? 'Live presence is unavailable. Editing remains protected by version checks until collaboration recovers.'} />
                )}
                {collaboration.snapshot?.collaborationAvailable && !collaboration.snapshot.isLeaseOwner && (
                  <Alert
                    type="warning"
                    showIcon
                    icon={<LockOutlined />}
                    title="Another administrator is editing this record"
                    description={
                      <Space orientation="vertical" size={4}>
                        <Text>{collaboration.snapshot.editorDisplayName ?? `User #${collaboration.snapshot.editorUserId ?? 'unknown'}`}</Text>
                        {collaboration.snapshot.expiresAtUtc && <Text type="secondary">Lease expires {new Date(collaboration.snapshot.expiresAtUtc).toLocaleString()}</Text>}
                        {user?.role === 'SuperAdmin' && <Button danger size="small" icon={<UnlockOutlined />} onClick={() => setForceReleaseOpen(true)}>Force release</Button>}
                      </Space>
                    }
                  />
                )}
                <Card
                  title={<Space wrap><span>{selected.headword}</span><Tag color="blue">{selected.origin}</Tag>{selected.isHumanEdited && <Tag color="gold">Human edited</Tag>}</Space>}
                  extra={<Space><Tag color={collaboration.mode === 'live' ? 'green' : collaboration.mode === 'polling' ? 'gold' : 'default'}>{collaboration.mode === 'live' ? 'Live presence' : collaboration.mode === 'polling' ? 'Polling presence' : 'Connecting'}</Tag>{hasEditLease && <Tag color="success" icon={<UnlockOutlined />}>Edit lease</Tag>}</Space>}
                >
                  <Form form={form} layout="vertical" initialValues={selected.content} disabled={editorLocked} onValuesChange={() => setDirty(true)} requiredMark="optional">
                    <Row gutter={12}>
                      <Col xs={24} md={12}><Form.Item name="word" label="Word" rules={[{ required: true }, { max: 80 }]}><Input maxLength={80} showCount /></Form.Item></Col>
                      <Col xs={24} md={12}><Form.Item name="meaning" label="Meaning" rules={[{ required: true }]}><Input /></Form.Item></Col>
                      <Col xs={24} md={12}><Form.Item name="pronunciation" label="Pronunciation" rules={[{ required: true }]}><Input /></Form.Item></Col>
                      <Col xs={12} md={6}><Form.Item name="partOfSpeech" label="Part of speech" rules={[{ required: true }]}><Select options={partOfSpeechOptions} /></Form.Item></Col>
                      <Col xs={12} md={6}><Form.Item name="cefrLevel" label="CEFR" rules={[{ required: true }]}><Select options={cefrOptions} /></Form.Item></Col>
                    </Row>
                    <Form.Item name="description" label="English definition" rules={[{ required: true }]}><Input.TextArea rows={3} /></Form.Item>
                    <Form.Item name="exampleSentence" label="Example sentence" rules={[{ required: true }]}><Input.TextArea rows={3} /></Form.Item>
                    <Button icon={<SaveOutlined />} onClick={() => void save()} loading={submitting} disabled={!dirty || editorLocked}>Save revision</Button>
                  </Form>
                </Card>

                <Card title="Generation provenance">
                  <Descriptions
                    size="small"
                    column={{ xs: 1, md: 2 }}
                    items={[
                      { key: 'model', label: 'Model', children: `${selected.modelName} / ${selected.modelVersion}` },
                      { key: 'contract', label: 'Contract', children: selected.contractVersion },
                      { key: 'prompt', label: 'Prompt template', children: selected.promptTemplateId },
                      { key: 'quality', label: 'Quality policy', children: selected.qualityPolicyVersion },
                      { key: 'requester', label: 'Requested by', children: `User #${selected.requestedByUserId}` },
                      { key: 'tokens', label: 'Tokens', children: selected.generationCostTokens },
                      { key: 'expires', label: 'Expires', children: new Date(selected.expiresAtUtc).toLocaleString() },
                      { key: 'governance', label: 'Governance', children: selected.governancePolicyVersion },
                    ]}
                  />
                </Card>

                <Card title="Moderation decision">
                  <Space orientation="vertical" style={{ width: '100%' }} size={12}>
                    <Checkbox checked={rightsCleared} onChange={event => setRightsCleared(event.target.checked)}>
                      I verified this content can be used and does not copy restricted material.
                    </Checkbox>
                    <Input.TextArea value={approvalNotes} maxLength={500} showCount rows={2} onChange={event => setApprovalNotes(event.target.value)} placeholder="Optional approval notes" />
                    <Space wrap>
                      <Button type="primary" icon={<CheckOutlined />} disabled={!hasMutationAccess || !rightsCleared || Boolean(isOwnSubmission) || dirty} loading={submitting} onClick={() => void approve()}>Approve</Button>
                      <Button danger icon={<CloseOutlined />} disabled={(!hasMutationAccess && !canRequestOwnRejectionLease) || dirty} onClick={() => setRejectOpen(true)}>Reject</Button>
                      <Button icon={<ReloadOutlined />} disabled={!hasMutationAccess || dirty} loading={submitting} onClick={() => void extendTtl()}>Extend 14 days</Button>
                      {dirty && <Text type="warning">Save the current revision before deciding.</Text>}
                    </Space>
                  </Space>
                </Card>

                <Card title="Audit trail" size="small">
                  {(selected.revisions?.length ?? 0) === 0 ? (
                    <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="No human actions yet" />
                  ) : (
                    <div style={{ display: 'flex', flexDirection: 'column' }}>
                      {[...(selected.revisions ?? [])].reverse().map((revision, idx, arr) => (
                        <div
                          key={`${revision.revisionNumber}-${revision.createdAtUtc}`}
                          style={{
                            padding: '8px 0',
                            borderBottom: idx < arr.length - 1 ? '1px solid var(--border)' : undefined,
                          }}
                        >
                          <Space wrap>
                            <Tag>{revision.action}</Tag>
                            <Tag>{revision.decisionCategory}</Tag>
                            <Text>r{revision.revisionNumber}</Text>
                            <Text type="secondary">User #{revision.actorUserId} · {new Date(revision.createdAtUtc).toLocaleString()}</Text>
                            {revision.reason && <Text>{revision.reason}</Text>}
                          </Space>
                        </div>
                      ))}
                    </div>
                  )}
                </Card>
              </Space>
            )}
          </Col>
        </Row>
      </Spin>

      <Modal title="Reject generated content" open={rejectOpen} okText="Reject" okButtonProps={{ danger: true, disabled: !rejectReason.trim() }} confirmLoading={submitting} onOk={() => void reject()} onCancel={() => { setRejectOpen(false); setRejectReason(''); setRejectCategory('PEDAGOGY'); }}>
        <Select
          aria-label="Decision category"
          value={rejectCategory}
          onChange={setRejectCategory}
          style={{ width: '100%', marginBottom: 12 }}
          options={[
            { value: 'PEDAGOGY', label: 'Pedagogy / content quality' },
            { value: 'COPYRIGHT', label: 'Copyright / licensing' },
            { value: 'SAFETY', label: 'Safety policy' },
            { value: 'OTHER', label: 'Other' },
          ]}
        />
        <Input.TextArea autoFocus rows={4} maxLength={500} showCount value={rejectReason} onChange={event => setRejectReason(event.target.value)} placeholder="Reason; use HALLUCINATION: ... or SAFETY_VIOLATION: ... to block automatic re-proposal" />
      </Modal>

      <Modal
        title="Resolve concurrent edits"
        open={Boolean(conflictReport)}
        width={920}
        okText="Rebase selected values"
        cancelText="Keep server version"
        onOk={rebaseDraft}
        onCancel={keepServerVersion}
        closable={false}
        mask={{ closable: false }}
      >
        <Alert
          type="warning"
          showIcon
          title="The record changed while you were editing"
          description="Compare each conflicting field. Rebase preserves your non-conflicting changes and lets you choose which value wins here; review the form again before saving."
          style={{ marginBottom: 16 }}
        />
        <Table<ConflictField>
          size="small"
          pagination={false}
          rowKey="field"
          dataSource={conflictReport?.fields ?? []}
          scroll={{ x: 760 }}
          columns={[
            { title: 'Field', dataIndex: 'field', width: 130, render: value => <Text code>{value}</Text> },
            { title: 'Base', dataIndex: 'baseValue', render: value => <Text type="secondary">{value || '—'}</Text> },
            { title: 'Server now', dataIndex: 'currentValue', render: value => value || '—' },
            { title: 'Your draft', dataIndex: 'attemptedValue', render: value => value || '—' },
            { title: 'Use', width: 190, render: (_, field) => (
              <Radio.Group
                value={rebaseChoices[field.field] ?? (field.kind === 'SERVER_ONLY' ? 'current' : 'attempted')}
                disabled={!isAiContentField(field.field)}
                onChange={event => setRebaseChoices(current => ({ ...current, [field.field]: event.target.value }))}
                options={[{ label: 'Server', value: 'current' }, { label: 'Mine', value: 'attempted' }]}
                optionType="button"
                buttonStyle="solid"
              />
            ) },
          ]}
        />
      </Modal>

      <Modal
        title="Force release editor lease"
        open={forceReleaseOpen}
        okText="Force release"
        okButtonProps={{ danger: true, disabled: user?.role !== 'SuperAdmin' || forceReleaseReason.trim().length < 10 }}
        confirmLoading={submitting}
        onOk={() => void forceRelease()}
        onCancel={() => { setForceReleaseOpen(false); setForceReleaseReason(''); }}
      >
        <Alert type="warning" showIcon title="SuperAdmin override" description="Use this only when the current editor is unavailable. The action and reason are audited." style={{ marginBottom: 12 }} />
        <Input.TextArea autoFocus rows={3} minLength={10} maxLength={500} showCount value={forceReleaseReason} onChange={event => setForceReleaseReason(event.target.value)} placeholder="Required reason (at least 10 characters)" />
      </Modal>
    </div>
  );
}

'use client';

import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { Alert, App, Button, Card, Checkbox, Col, Descriptions, Empty, Form, Input, List, Modal, Row, Select, Space, Spin, Tag, Typography } from 'antd';
import { CheckOutlined, CloseOutlined, ReloadOutlined, SaveOutlined } from '@ant-design/icons';
import { isAxiosError } from 'axios';
import { useAuth } from '@/contexts/AuthContext';
import { authApi, endpoints } from '@/services/api';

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
  origin: string;
  isHumanEdited: boolean;
  editedByUserId?: number;
  editedAtUtc?: string;
  revisions: Revision[];
};

const partOfSpeechOptions = [
  'noun', 'verb', 'adjective', 'adverb', 'pronoun', 'preposition',
  'conjunction', 'interjection', 'determiner', 'auxiliaryverb', 'particle',
].map(value => ({ value, label: value }));
const cefrOptions = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'].map(value => ({ value, label: value }));

function apiError(error: unknown) {
  if (!isAxiosError(error)) return { status: 0, code: 'UNKNOWN_ERROR' };
  const data = error.response?.data as { code?: string; Code?: string; title?: string } | undefined;
  return { status: error.response?.status ?? 0, code: data?.code ?? data?.Code ?? data?.title ?? 'REQUEST_FAILED' };
}

export default function AiContentReviewPage() {
  const { message, modal } = App.useApp();
  const { user } = useAuth();
  const [form] = Form.useForm<AiContent>();
  const [items, setItems] = useState<ModerationItem[]>([]);
  const [selectedId, setSelectedId] = useState<string>();
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [dirty, setDirty] = useState(false);
  const [rightsCleared, setRightsCleared] = useState(false);
  const [approvalNotes, setApprovalNotes] = useState('');
  const [conflict, setConflict] = useState<string>();
  const [rejectOpen, setRejectOpen] = useState(false);
  const [rejectReason, setRejectReason] = useState('');

  const selected = useMemo(() => items.find(item => item.id === selectedId), [items, selectedId]);
  const isOwnSubmission = selected && String(selected.requestedByUserId) === user?.id;

  const selectItem = useCallback((item: ModerationItem) => {
    setSelectedId(item.id);
    form.setFieldsValue(item.content);
    setDirty(false);
    setRightsCleared(false);
    setApprovalNotes('');
    setConflict(undefined);
  }, [form]);

  const loadPending = useCallback(async (keepSelection = false) => {
    setLoading(true);
    try {
      const { data } = await authApi.get<ModerationItem[]>(endpoints.aiContentPending);
      setItems(data);
      const next = (keepSelection ? data.find(item => item.id === selectedId) : undefined) ?? data[0];
      if (next) selectItem(next);
      else {
        setSelectedId(undefined);
        form.resetFields();
      }
    } catch (error) {
      message.error(`Could not load review queue (${apiError(error).code})`);
    } finally {
      setLoading(false);
    }
  }, [form, message, selectItem, selectedId]);

  // Initial queue synchronization intentionally owns the first loading-state transition.
  // eslint-disable-next-line react-hooks/set-state-in-effect, react-hooks/exhaustive-deps
  useEffect(() => { void loadPending(); }, []);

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
    if (!dirty) return void loadPending(true);
    modal.confirm({
      title: 'Discard unsaved edits?',
      content: 'Refreshing the queue will discard your current draft.',
      okText: 'Discard and refresh',
      okButtonProps: { danger: true },
      onOk: () => void loadPending(true),
    });
  };

  const replaceSelected = (updated: ModerationItem) => {
    setItems(current => current.map(item => item.id === updated.id ? updated : item));
    selectItem(updated);
  };

  const handleFailure = (error: unknown) => {
    const result = apiError(error);
    if (result.status === 409) {
      setConflict('This item changed on the server. Your draft is preserved. Copy it before refreshing the queue.');
      return;
    }
    message.error(`${result.code} (${result.status || 'network'})`);
  };

  const save = async () => {
    if (!selected) return;
    let content: AiContent;
    try { content = await form.validateFields(); } catch { return; }
    setSubmitting(true);
    try {
      const { data } = await authApi.put<ModerationItem>(endpoints.aiContentItem(selected.id), {
        expectedRevision: selected.currentRevision,
        content,
      });
      replaceSelected(data);
      message.success('Revision saved');
    } catch (error) { handleFailure(error); }
    finally { setSubmitting(false); }
  };

  const approve = async () => {
    if (!selected || isOwnSubmission || !rightsCleared) return;
    setSubmitting(true);
    try {
      await authApi.post(endpoints.aiContentApprove(selected.id), {
        expectedRevision: selected.currentRevision,
        rightsCleared,
        approvalNotes: approvalNotes || undefined,
      });
      message.success('Content approved');
      await loadPending();
    } catch (error) { handleFailure(error); }
    finally { setSubmitting(false); }
  };

  const reject = async () => {
    if (!selected || !rejectReason.trim()) return;
    setSubmitting(true);
    try {
      await authApi.post(endpoints.aiContentReject(selected.id), {
        expectedRevision: selected.currentRevision,
        reason: rejectReason.trim(),
      });
      message.success('Content rejected');
      setRejectOpen(false);
      setRejectReason('');
      await loadPending();
    } catch (error) { handleFailure(error); }
    finally { setSubmitting(false); }
  };

  const extendTtl = async () => {
    if (!selected || dirty) return;
    setSubmitting(true);
    try {
      const { data } = await authApi.post<ModerationItem>(endpoints.aiContentRefresh(selected.id), {
        expectedRevision: selected.currentRevision,
      });
      replaceSelected(data);
      message.success('Draft retention extended by 14 days');
    } catch (error) { handleFailure(error); }
    finally { setSubmitting(false); }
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

      <Spin spinning={loading}>
        <Row gutter={[16, 16]}>
          <Col xs={24} lg={8}>
            <Card title={`Pending queue (${items.length})`} styles={{ body: { padding: 0 } }}>
              {items.length === 0 ? <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description="No content awaiting review" /> : (
                <List dataSource={items} renderItem={item => (
                  <List.Item onClick={() => choose(item)} style={{ cursor: 'pointer', padding: 14, background: item.id === selectedId ? 'var(--surface-hover)' : undefined }}>
                    <List.Item.Meta
                      title={<Space><Text strong>{item.headword}</Text><Tag>r{item.currentRevision}</Tag></Space>}
                      description={<Space direction="vertical" size={0}><Text type="secondary">{item.content.meaning}</Text><Text type="secondary" style={{ fontSize: 12 }}>{new Date(item.generatedAtUtc).toLocaleString()}</Text></Space>}
                    />
                  </List.Item>
                )} />
              )}
            </Card>
          </Col>

          <Col xs={24} lg={16}>
            {!selected ? <Card><Empty description="Select an item to review" /></Card> : (
              <Space direction="vertical" size={16} style={{ width: '100%' }}>
                {conflict && <Alert type="warning" showIcon message="Revision conflict" description={conflict} closable onClose={() => setConflict(undefined)} />}
                {isOwnSubmission && <Alert type="info" showIcon message="Separation of duties" description="You can reject this item, but another administrator must edit or approve it." />}
                <Card title={<Space><span>{selected.headword}</span><Tag color="blue">{selected.origin}</Tag>{selected.isHumanEdited && <Tag color="gold">Human edited</Tag>}</Space>}>
                  <Form form={form} layout="vertical" disabled={Boolean(isOwnSubmission)} onValuesChange={() => setDirty(true)} requiredMark="optional">
                    <Row gutter={12}>
                      <Col xs={24} md={12}><Form.Item name="word" label="Word" rules={[{ required: true }, { max: 80 }]}><Input maxLength={80} showCount /></Form.Item></Col>
                      <Col xs={24} md={12}><Form.Item name="meaning" label="Meaning" rules={[{ required: true }]}><Input /></Form.Item></Col>
                      <Col xs={24} md={12}><Form.Item name="pronunciation" label="Pronunciation" rules={[{ required: true }]}><Input /></Form.Item></Col>
                      <Col xs={12} md={6}><Form.Item name="partOfSpeech" label="Part of speech" rules={[{ required: true }]}><Select options={partOfSpeechOptions} /></Form.Item></Col>
                      <Col xs={12} md={6}><Form.Item name="cefrLevel" label="CEFR" rules={[{ required: true }]}><Select options={cefrOptions} /></Form.Item></Col>
                    </Row>
                    <Form.Item name="description" label="English definition" rules={[{ required: true }]}><Input.TextArea rows={3} /></Form.Item>
                    <Form.Item name="exampleSentence" label="Example sentence" rules={[{ required: true }]}><Input.TextArea rows={3} /></Form.Item>
                    <Button icon={<SaveOutlined />} onClick={() => void save()} loading={submitting} disabled={!dirty || Boolean(isOwnSubmission)}>Save revision</Button>
                  </Form>
                </Card>

                <Card title="Generation provenance">
                  <Descriptions size="small" column={{ xs: 1, md: 2 }}>
                    <Descriptions.Item label="Model">{selected.modelName} / {selected.modelVersion}</Descriptions.Item>
                    <Descriptions.Item label="Contract">{selected.contractVersion}</Descriptions.Item>
                    <Descriptions.Item label="Prompt template">{selected.promptTemplateId}</Descriptions.Item>
                    <Descriptions.Item label="Quality policy">{selected.qualityPolicyVersion}</Descriptions.Item>
                    <Descriptions.Item label="Requested by">User #{selected.requestedByUserId}</Descriptions.Item>
                    <Descriptions.Item label="Tokens">{selected.generationCostTokens}</Descriptions.Item>
                    <Descriptions.Item label="Expires">{new Date(selected.expiresAtUtc).toLocaleString()}</Descriptions.Item>
                    <Descriptions.Item label="Governance">{selected.governancePolicyVersion}</Descriptions.Item>
                  </Descriptions>
                </Card>

                <Card title="Moderation decision">
                  <Space direction="vertical" style={{ width: '100%' }} size={12}>
                    <Checkbox checked={rightsCleared} onChange={event => setRightsCleared(event.target.checked)}>
                      I verified this content can be used and does not copy restricted material.
                    </Checkbox>
                    <Input.TextArea value={approvalNotes} maxLength={500} showCount rows={2} onChange={event => setApprovalNotes(event.target.value)} placeholder="Optional approval notes" />
                    <Space wrap>
                      <Button type="primary" icon={<CheckOutlined />} disabled={!rightsCleared || Boolean(isOwnSubmission) || dirty} loading={submitting} onClick={() => void approve()}>Approve</Button>
                      <Button danger icon={<CloseOutlined />} disabled={dirty} onClick={() => setRejectOpen(true)}>Reject</Button>
                      <Button icon={<ReloadOutlined />} disabled={dirty} loading={submitting} onClick={() => void extendTtl()}>Extend 14 days</Button>
                      {dirty && <Text type="warning">Save the current revision before deciding.</Text>}
                    </Space>
                  </Space>
                </Card>

                <Card title="Audit trail" size="small">
                  <List size="small" dataSource={[...(selected.revisions ?? [])].reverse()} locale={{ emptyText: 'No human actions yet' }} renderItem={revision => (
                    <List.Item><Space wrap><Tag>{revision.action}</Tag><Text>r{revision.revisionNumber}</Text><Text type="secondary">User #{revision.actorUserId} · {new Date(revision.createdAtUtc).toLocaleString()}</Text>{revision.reason && <Text>{revision.reason}</Text>}</Space></List.Item>
                  )} />
                </Card>
              </Space>
            )}
          </Col>
        </Row>
      </Spin>

      <Modal title="Reject generated content" open={rejectOpen} okText="Reject" okButtonProps={{ danger: true, disabled: !rejectReason.trim() }} confirmLoading={submitting} onOk={() => void reject()} onCancel={() => { setRejectOpen(false); setRejectReason(''); }}>
        <Input.TextArea autoFocus rows={4} maxLength={500} showCount value={rejectReason} onChange={event => setRejectReason(event.target.value)} placeholder="Reason; use HALLUCINATION: ... or SAFETY_VIOLATION: ... to block automatic re-proposal" />
      </Modal>
    </div>
  );
}

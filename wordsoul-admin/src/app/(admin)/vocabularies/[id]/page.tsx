'use client';

import React, { useState, useEffect, useCallback, useRef } from 'react';
import { useParams, useRouter } from 'next/navigation';
import {
  Alert, Button, Table, Space, Tag, Popconfirm,
  Modal, Form, Input, Select, Upload, App, InputNumber, Checkbox, Switch, Radio,
} from 'antd';
import {
  ArrowLeftOutlined, EditOutlined, DeleteOutlined,
  PlusOutlined, UploadOutlined, AppstoreAddOutlined, ExperimentOutlined,
} from '@ant-design/icons';
import { authApi, endpoints } from '@/services/api';
import axios from 'axios';
import dayjs from 'dayjs';
import ImageUploader from '../../_components/ImageUploader';
import AiImageGeneratorModal from '@/components/AiImageGeneratorModal';
import { BIOME_VISUAL_PROFILES, buildBiomeBackgroundPrompt } from '@/utils/soulkinPromptBuilder';

interface PetLookup {
  id: number;
  name: string;
  rarity: string;
  isActive?: boolean;
}

interface RewardPet {
  petId: number;
  petName?: string;
  petImageUrl?: string;
  rarity?: string;
  dropRate: number;
}

interface RewardPetFormValues {
  petId: number;
  dropRate: number;
  confirmHighImpactChange: boolean;
}

interface PendingPetMutation {
  action: 'add' | 'update';
  routePetId?: number;
  payload: RewardPetFormValues & { operationId: string; expectedConfigVersion: number };
}

interface Vocabulary {
  id: number;
  word: string;
  meaning: string;
  imageUrl: string;
  pronunciation: string;
  partOfSpeech: string;
  cefrLevel?: string;
  description?: string;
  exampleSentence?: string;
}

const POS_OPTIONS = [
  'Noun', 'Verb', 'Adjective', 'Adverb', 'Pronoun',
  'Preposition', 'Conjunction', 'Interjection', 'Determiner', 'AuxiliaryVerb', 'Particle',
];
const CEFR_OPTIONS = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];

interface VocabularySetDetail {
  id: number;
  title: string;
  theme: string;
  imageUrl: string;
  description: string;
  difficultyLevel: string;
  isActive: boolean;
  createdAt: string;
  vocabularies: Vocabulary[];
  totalVocabularies: number;
  currentPage: number;
  pageSize: number;
}

const metaItem = (label: string, value: React.ReactNode) => (
  <div style={{ marginBottom: 10 }}>
    <div style={{ fontSize: 11, fontWeight: 600, color: 'var(--text-muted)', textTransform: 'uppercase', letterSpacing: '0.05em', marginBottom: 3 }}>
      {label}
    </div>
    <div style={{ fontSize: 13, color: 'var(--text-primary)' }}>{value}</div>
  </div>
);

export default function VocabularySetDetailPage() {
  const params = useParams();
  const id = params.id as string;
  const router = useRouter();

  const [data, setData] = useState<VocabularySetDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [vocabLoading, setVocabLoading] = useState(false);

  const [isEditSetModalOpen, setIsEditSetModalOpen] = useState(false);
  const [isVocabModalOpen, setIsVocabModalOpen] = useState(false);
  const [editingVocab, setEditingVocab] = useState<Vocabulary | null>(null);
  const [vocabModalMode, setVocabModalMode] = useState<'new' | 'existing'>('new');
  const [vocabCatalog, setVocabCatalog] = useState<Vocabulary[]>([]);
  const [petCatalog, setPetCatalog] = useState<PetLookup[]>([]);
  const [editSetFile, setEditSetFile] = useState<File | null>(null);
  const [aiBgOpen, setAiBgOpen] = useState(false);
  const handledDeepLinkRef = useRef(false);

  const buildSetBiomePrompt = () => {
    const v = form.getFieldsValue();
    return buildBiomeBackgroundPrompt({
      theme: v.theme ?? data?.theme,
      title: v.title ?? data?.title,
      description: v.description ?? data?.description,
      difficultyLevel: v.difficultyLevel ?? data?.difficultyLevel?.split(' ')[0],
    });
  };

  const getSetBiomeHint = () => {
    const theme = (form.getFieldValue('theme') as string | undefined) ?? data?.theme ?? 'DailyLife';
    const profile = BIOME_VISUAL_PROFILES[theme] ?? BIOME_VISUAL_PROFILES.DailyLife;
    return `Biome ${theme} (${profile.regionNameEn}) · 16:9 recommended for LearningSession atmosphere backdrop.`;
  };

  // Reward pets
  const [rewardPets, setRewardPets] = useState<RewardPet[]>([]);
  const [rewardConfigVersion, setRewardConfigVersion] = useState(0);
  const petMutationIdRef = useRef<string | null>(null);
  const petMutationExpectedVersionRef = useRef(0);
  const pendingPetMutationRef = useRef<PendingPetMutation | null>(null);
  const removeMutationsRef = useRef(new Map<number, { operationId: string; expectedVersion: number }>());
  const [petModalOpen, setPetModalOpen] = useState(false);
  const [petForm] = Form.useForm();
  const [petSubmitting, setPetSubmitting] = useState(false);
  const [petOutcomeUnknown, setPetOutcomeUnknown] = useState(false);
  const [editingPet, setEditingPet] = useState<RewardPet | null>(null);

  // Batch attach modal
  const [batchAttachOpen, setBatchAttachOpen] = useState(false);
  const [batchSelectedIds, setBatchSelectedIds] = useState<number[]>([]);
  const [batchBusy, setBatchBusy] = useState(false);

  const [form] = Form.useForm();
  const [vocabForm] = Form.useForm();
  const { message } = App.useApp();

  const fetchDetails = async () => {
    setLoading(true);
    try {
      const response = await authApi.get(endpoints.vocabularySetDetail(Number(id)));
      setData(response.data);
      if (!handledDeepLinkRef.current && typeof window !== 'undefined') {
        const editParam = new URLSearchParams(window.location.search).get('edit');
        if (editParam === '1' || editParam === 'true') {
          handledDeepLinkRef.current = true;
          setIsEditSetModalOpen(true);
          window.history.replaceState(null, '', `/vocabularies/${id}`);
        }
      }
    } catch { message.error('Failed to fetch set details'); }
    finally { setLoading(false); }
  };

  const fetchRewardPets = useCallback(async () => {
    try {
      const response = await authApi.get(endpoints.vocabularySetRewardPets(Number(id)));
      setRewardPets(Array.isArray(response.data) ? response.data : []);
      const version = Number(response.headers['x-reward-config-version']);
      setRewardConfigVersion(Number.isSafeInteger(version) && version >= 0 ? version : 0);
    } catch { /* silent */ }
  }, [id]);

  const fetchLookups = useCallback(async () => {
    try {
      const [wordsRes, petsRes] = await Promise.all([
        authApi.get(endpoints.vocabularies, { params: { pageNumber: 1, pageSize: 500 } }),
        authApi.get<PetLookup[]>(endpoints.adminPets, { params: { pageSize: 500 } }),
      ]);
      const wordsData = Array.isArray(wordsRes.data) ? wordsRes.data : (wordsRes.data?.items ?? []);
      setVocabCatalog(wordsData);
      setPetCatalog(Array.isArray(petsRes.data) ? petsRes.data : []);
    } catch { /* silent */ }
  }, []);

  useEffect(() => { if (id) { fetchDetails(); fetchRewardPets(); fetchLookups(); } }, [id]);

  const handleUpdateSet = async (values: any) => {
    try {
      const fd = new FormData();
      fd.append('title', values.title);
      fd.append('theme', values.theme);
      fd.append('description', values.description ?? '');
      fd.append('difficultyLevel', values.difficultyLevel);
      fd.append('isActive', String(values.isActive ?? true));
      if (editSetFile) fd.append('imageFile', editSetFile);
      await authApi.put(`${endpoints.vocabularySets}/${id}`, fd, {
        headers: { 'Content-Type': 'multipart/form-data' },
      });
      message.success('Set updated');
      setIsEditSetModalOpen(false);
      setEditSetFile(null);
      fetchDetails();
    } catch { message.error('Failed to update set'); }
  };

  const handleRemoveVocab = async (vocabId: number) => {
    try {
      await authApi.delete(endpoints.vocabularySetRemoveWord(Number(id), vocabId));
      message.success('Vocabulary removed');
      fetchDetails();
    } catch { message.error('Failed to remove vocabulary'); }
  };

  const handleSaveVocab = async (values: any) => {
    setVocabLoading(true);
    try {
      if (editingVocab) {
        const formData = new FormData();
        formData.append('Word', values.word);
        formData.append('Meaning', values.meaning);
        formData.append('Pronunciation', values.pronunciation || '');
        formData.append('PartOfSpeech', values.partOfSpeech || 'Noun');
        formData.append('CEFRLevel', values.cefrLevel || 'A1');
        if (values.description) formData.append('Description', values.description);
        if (values.exampleSentence) formData.append('ExampleSentence', values.exampleSentence);
        if (values.imageFile?.[0]?.originFileObj) {
          formData.append('ImageFile', values.imageFile[0].originFileObj);
        }
        await authApi.put(`${endpoints.vocabularies}/${editingVocab.id}`, formData, {
          headers: { 'Content-Type': 'multipart/form-data' },
        });
        message.success('Vocabulary updated');
      } else if (vocabModalMode === 'existing') {
        await authApi.post(endpoints.vocabularySetAttachWord(Number(id), values.existingVocabularyId));
        message.success('Existing vocabulary attached to set');
      } else {
        const formData = new FormData();
        formData.append('Word', values.word);
        formData.append('Meaning', values.meaning);
        formData.append('Pronunciation', values.pronunciation || '');
        formData.append('PartOfSpeech', values.partOfSpeech || 'Noun');
        formData.append('CEFRLevel', values.cefrLevel || 'A1');
        if (values.description) formData.append('Description', values.description);
        if (values.exampleSentence) formData.append('ExampleSentence', values.exampleSentence);
        if (values.imageFile?.[0]?.originFileObj) {
          formData.append('ImageFile', values.imageFile[0].originFileObj);
        }
        await authApi.post(endpoints.vocabularySetAddWordInSet(Number(id)), formData, {
          headers: { 'Content-Type': 'multipart/form-data' },
        });
        message.success('Vocabulary created and added to set');
      }
      setIsVocabModalOpen(false);
      fetchDetails();
      fetchLookups();
    } catch (err: unknown) {
      let errMsg = 'Failed to save vocabulary';
      if (axios.isAxiosError(err)) {
        const d = err.response?.data as { message?: string; Code?: string } | string | undefined;
        if (typeof d === 'string') errMsg = d;
        else if (d?.message) errMsg = d.message;
        else if (d?.Code) errMsg = d.Code;
      }
      message.error(errMsg);
    }
    finally { setVocabLoading(false); }
  };

  const openEditVocabModal = (vocab: Vocabulary) => {
    setEditingVocab(vocab);
    setVocabModalMode('new');
    setIsVocabModalOpen(true);
  };

  const openAddVocabModal = () => {
    setEditingVocab(null);
    setVocabModalMode('new');
    setIsVocabModalOpen(true);
  };

  const handleBatchAttach = async () => {
    if (batchSelectedIds.length === 0) {
      message.warning('Select at least one word.');
      return;
    }
    setBatchBusy(true);
    try {
      const { data: res } = await authApi.post(endpoints.vocabularySetBatchWords(Number(id)), {
        vocabularyIds: batchSelectedIds,
        action: 'Add',
        dryRun: false,
      });
      message.success(`Attached ${res.succeededCount ?? batchSelectedIds.length} word(s) to set.`);
      setBatchAttachOpen(false);
      setBatchSelectedIds([]);
      fetchDetails();
    } catch {
      message.error('Batch attach failed');
    } finally {
      setBatchBusy(false);
    }
  };

  const openAddPetModal = () => {
    setEditingPet(null);
    petMutationIdRef.current = crypto.randomUUID();
    petMutationExpectedVersionRef.current = rewardConfigVersion;
    pendingPetMutationRef.current = null;
    setPetOutcomeUnknown(false);
    setPetModalOpen(true);
  };

  const openEditPetModal = (pet: RewardPet) => {
    setEditingPet(pet);
    petMutationIdRef.current = crypto.randomUUID();
    petMutationExpectedVersionRef.current = rewardConfigVersion;
    pendingPetMutationRef.current = null;
    setPetOutcomeUnknown(false);
    setPetModalOpen(true);
  };

  const handlePetSubmit = async (values: RewardPetFormValues) => {
    setPetSubmitting(true);
    try {
      const command = pendingPetMutationRef.current ?? {
        action: editingPet ? 'update' as const : 'add' as const,
        routePetId: editingPet?.petId,
        payload: {
          petId: values.petId,
          dropRate: values.dropRate,
          confirmHighImpactChange: values.confirmHighImpactChange,
          operationId: petMutationIdRef.current ?? crypto.randomUUID(),
          expectedConfigVersion: petMutationExpectedVersionRef.current,
        },
      };
      pendingPetMutationRef.current = command;

      if (command.action === 'update') {
        await authApi.put(
          endpoints.vocabularySetRewardPet(Number(id), command.routePetId!),
          command.payload,
        );
        message.success('Drop rate updated');
      } else {
        await authApi.post(endpoints.vocabularySetRewardPets(Number(id)), command.payload);
        message.success('Reward pet added');
      }
      petMutationIdRef.current = null;
      pendingPetMutationRef.current = null;
      setPetOutcomeUnknown(false);
      setPetModalOpen(false);
      fetchRewardPets();
    } catch (error: unknown) {
      if (axios.isAxiosError(error) && error.response?.status === 409) {
        petMutationIdRef.current = null;
        pendingPetMutationRef.current = null;
        setPetOutcomeUnknown(false);
        setPetModalOpen(false);
        message.warning('Reward configuration changed. Review the latest values and try again.');
      } else {
        setPetOutcomeUnknown(true);
        message.error('Request outcome is unknown. The command is locked; retry sends the exact same payload.');
      }
      await fetchRewardPets();
    }
    finally { setPetSubmitting(false); }
  };

  const handleRemovePet = async (petId: number) => {
    try {
      const mutation = removeMutationsRef.current.get(petId) ?? {
        operationId: crypto.randomUUID(),
        expectedVersion: rewardConfigVersion,
      };
      removeMutationsRef.current.set(petId, mutation);
      await authApi.delete(endpoints.vocabularySetRewardPet(Number(id), petId), {
        params: {
          operationId: mutation.operationId,
          expectedConfigVersion: mutation.expectedVersion,
          confirmHighImpactChange: true,
        },
      });
      removeMutationsRef.current.delete(petId);
      message.success('Reward pet removed');
      fetchRewardPets();
    } catch (error: unknown) {
      if (axios.isAxiosError(error) && error.response?.status === 409) {
        removeMutationsRef.current.delete(petId);
        message.warning('Reward configuration changed. Review the latest values and confirm again.');
      } else {
        message.error('Request outcome is unknown. Retry the same removal.');
      }
      await fetchRewardPets();
    }
  };

  const wordColumns = [
    {
      title: '',
      dataIndex: 'imageUrl',
      width: 48,
      render: (url: string) => url
        ? <img src={url} alt="" style={{ width: 32, height: 32, objectFit: 'cover', borderRadius: 4, border: '1px solid var(--border)' }} />
        : <div style={{ width: 32, height: 32, borderRadius: 4, background: 'var(--bg-muted)', border: '1px solid var(--border)' }} />,
    },
    {
      title: 'Word',
      dataIndex: 'word',
      render: (w: string) => <span style={{ fontWeight: 600, fontSize: 13, color: 'var(--text-primary)' }}>{w}</span>,
    },
    {
      title: 'Type',
      dataIndex: 'partOfSpeech',
      width: 90,
      render: (v: string) => v ? <Tag style={{ fontSize: 11 }}>{v}</Tag> : null,
    },
    {
      title: 'Pronunciation',
      dataIndex: 'pronunciation',
      width: 130,
      render: (v: string) => <span style={{ fontSize: 12, color: 'var(--text-muted)', fontFamily: 'monospace' }}>{v}</span>,
    },
    {
      title: 'Meaning',
      dataIndex: 'meaning',
      render: (v: string) => <span style={{ fontSize: 13, color: 'var(--text-secondary)' }}>{v}</span>,
    },
    {
      title: '',
      key: 'action',
      width: 72,
      render: (_: any, record: Vocabulary) => (
        <Space size={0}>
          <Button type="text" size="small" icon={<EditOutlined />} onClick={() => openEditVocabModal(record)} style={{ color: 'var(--text-muted)' }} />
          <Popconfirm title="Remove from set?" onConfirm={() => handleRemoveVocab(record.id)} okText="Remove" okButtonProps={{ danger: true }}>
            <Button type="text" size="small" danger icon={<DeleteOutlined />} />
          </Popconfirm>
        </Space>
      ),
    },
  ];

  if (loading) return (
    <div style={{ display: 'flex', justifyContent: 'center', alignItems: 'center', height: 200, color: 'var(--text-muted)', fontSize: 13 }}>
      Loading…
    </div>
  );
  if (!data) return <div style={{ color: 'var(--text-muted)', fontSize: 13 }}>Set not found.</div>;

  return (
    <div>
      {/* Page Header */}
      <div style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 16 }}>
        <Button
          type="text"
          size="small"
          icon={<ArrowLeftOutlined />}
          onClick={() => router.push('/vocabularies')}
          style={{ color: 'var(--text-muted)' }}
        />
        <span style={{ fontSize: 12, color: 'var(--text-muted)' }}>Vocabulary Library /</span>
        <span style={{ fontSize: 12, color: 'var(--text-primary)', fontWeight: 500 }}>{data.title}</span>
      </div>

      <div style={{ display: 'grid', gridTemplateColumns: '220px 1fr', gap: 16, alignItems: 'start' }}>
        {/* Left: Set info */}
        <div>
          <div style={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 8, overflow: 'hidden' }}>
            <img
              src={data.imageUrl || 'https://via.placeholder.com/220x120?text=No+Cover'}
              alt="cover"
              style={{ width: '100%', height: 110, objectFit: 'cover', display: 'block' }}
            />
            <div style={{ padding: '14px 16px' }}>
              <div style={{ fontSize: 14, fontWeight: 600, color: 'var(--text-primary)', marginBottom: 10 }}>{data.title}</div>
              {data.description && (
                <div style={{ fontSize: 12, color: 'var(--text-secondary)', marginBottom: 12, lineHeight: 1.5 }}>{data.description}</div>
              )}
              {metaItem('Theme', data.theme)}
              {metaItem('Difficulty', data.difficultyLevel)}
              {metaItem('Created', dayjs(data.createdAt).format('YYYY-MM-DD'))}
              {metaItem('Status', (
                <span style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
                  <span style={{ width: 6, height: 6, borderRadius: '50%', background: data.isActive ? 'var(--success)' : 'var(--text-muted)', display: 'inline-block' }} />
                  <span style={{ fontSize: 12 }}>{data.isActive ? 'Active' : 'Inactive'}</span>
                </span>
              ))}
              <Button
                size="small"
                icon={<EditOutlined />}
                style={{ width: '100%', marginTop: 8 }}
                onClick={() => {
                  setEditSetFile(null);
                  setIsEditSetModalOpen(true);
                }}
              >
                Edit Set Info
              </Button>
            </div>
          </div>
        </div>

        {/* Right: Words table + Reward Pets */}
        <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
          {/* Words */}
          <div style={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 8, overflow: 'hidden' }}>
            <div style={{ padding: '12px 16px', borderBottom: '1px solid var(--border)', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <span style={{ fontSize: 13, fontWeight: 600, color: 'var(--text-primary)' }}>
                Words in Set
                <span style={{ fontSize: 12, fontWeight: 400, color: 'var(--text-muted)', marginLeft: 6 }}>
                  ({data.totalVocabularies})
                </span>
              </span>
              <Space>
                <Button
                  size="small"
                  icon={<AppstoreAddOutlined />}
                  onClick={() => { setBatchSelectedIds([]); setBatchAttachOpen(true); }}
                >
                  Batch Attach Words
                </Button>
                <Button type="primary" size="small" icon={<PlusOutlined />} onClick={openAddVocabModal}>
                  Add Word
                </Button>
              </Space>
            </div>
            <Table
              dataSource={data.vocabularies}
              columns={wordColumns}
              rowKey="id"
              pagination={false}
              size="small"
            />
          </div>

          {/* Reward Pets */}
          <div style={{ background: 'var(--bg-surface)', border: '1px solid var(--border)', borderRadius: 8, overflow: 'hidden' }}>
            <div style={{ padding: '12px 16px', borderBottom: '1px solid var(--border)', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <span style={{ fontSize: 13, fontWeight: 600, color: 'var(--text-primary)' }}>
                Reward Pets
                <span style={{ fontSize: 12, fontWeight: 400, color: 'var(--text-muted)', marginLeft: 6 }}>
                  ({rewardPets.length})
                </span>
              </span>
              <Button size="small" icon={<PlusOutlined />} onClick={openAddPetModal}>Add Pet</Button>
            </div>
            {rewardPets.length < 21 && (
              <div style={{ padding: '8px 12px 0' }}>
                <Alert
                  type={rewardPets.length === 0 ? 'warning' : 'info'}
                  showIcon
                  title={
                    rewardPets.length === 0
                      ? 'No reward pets attached to this set yet.'
                      : `Partial reward pool configured (${rewardPets.length}/21 recommended). You can still play and top up drop rates anytime.`
                  }
                />
              </div>
            )}
            <Table
              dataSource={rewardPets}
              rowKey="petId"
              size="small"
              pagination={false}
              columns={[
                {
                  title: 'Image',
                  dataIndex: 'petImageUrl',
                  width: 52,
                  render: (url?: string) => url
                    ? <img src={url} alt="" style={{ width: 32, height: 32, borderRadius: 6, objectFit: 'cover', border: '1px solid var(--border)' }} />
                    : <div style={{ width: 32, height: 32, borderRadius: 6, background: 'var(--bg-muted)', border: '1px solid var(--border)' }} />,
                },
                { title: 'Pet Name', dataIndex: 'petName', render: (v?: string) => <span style={{ fontWeight: 500, fontSize: 13 }}>{v ?? `Pet #${v}`}</span> },
                { title: 'Rarity', dataIndex: 'rarity', width: 90, render: (v?: string) => v ? <Tag style={{ fontSize: 11 }}>{v}</Tag> : null },
                {
                  title: 'Drop Rate',
                  dataIndex: 'dropRate',
                  width: 100,
                  render: (v: number) => <span style={{ fontSize: 12, fontWeight: 600, fontVariantNumeric: 'tabular-nums' }}>{(v * 100).toFixed(1)}%</span>,
                },
                {
                  title: '',
                  key: 'actions',
                  width: 80,
                  render: (_: any, record: RewardPet) => (
                    <Space size={4}>
                      <Button size="small" icon={<EditOutlined />} onClick={() => openEditPetModal(record)} />
                      <Popconfirm title="Remove pet?" okText="Remove" okButtonProps={{ danger: true }} onConfirm={() => handleRemovePet(record.petId)}>
                        <Button size="small" danger icon={<DeleteOutlined />} />
                      </Popconfirm>
                    </Space>
                  ),
                },
              ]}
            />
          </div>
        </div>
      </div>

      {/* Edit Set Modal */}
      <Modal
        title="Edit Vocabulary Set"
        open={isEditSetModalOpen}
        onCancel={() => { setIsEditSetModalOpen(false); setEditSetFile(null); }}
        onOk={() => form.submit()}
        okText="Save"
        width={460}
        destroyOnHidden
      >
        <Form
          form={form}
          layout="vertical"
          onFinish={handleUpdateSet}
          style={{ marginTop: 16 }}
          initialValues={
            data
              ? {
                  title: data.title,
                  description: data.description,
                  theme: data.theme,
                  difficultyLevel: data.difficultyLevel?.split(' ')[0] ?? 'Easy',
                  isActive: data.isActive,
                }
              : undefined
          }
        >
          <Form.Item
            label="Cover / Biome Background (16:9)"
            extra="Used as the set cover and the LearningSession biome backdrop."
            style={{ marginBottom: 12 }}
          >
            <Space align="center" size={12} wrap>
              <ImageUploader value={data?.imageUrl} file={editSetFile} onChange={setEditSetFile} />
              <Button icon={<ExperimentOutlined />} onClick={() => setAiBgOpen(true)}>
                Generate Biome Background (16:9)
              </Button>
            </Space>
          </Form.Item>
          <Form.Item name="title" label="Title" rules={[{ required: true }]}><Input /></Form.Item>
          <Form.Item name="theme" label="Theme" rules={[{ required: true }]}>
            <Select
              options={['DailyLife','Nature','Food','Weather','Technology','Travel','Health','Sports','Business','Science','Art','Communication','Mystery','Dark','Academic','Challenge','TrapWords','System','Custom'].map(t => ({ value: t, label: t }))}
            />
          </Form.Item>
          <Form.Item name="difficultyLevel" label="Difficulty" rules={[{ required: true }]}>
            <Select
              options={[
                { value: 'Easy', label: 'Easy' },
                { value: 'Medium', label: 'Medium' },
                { value: 'Hard', label: 'Hard' },
              ]}
            />
          </Form.Item>
          <Form.Item name="description" label="Description">
            <Input.TextArea rows={3} />
          </Form.Item>
          <Form.Item name="isActive" label="Active" valuePropName="checked">
            <Switch />
          </Form.Item>
        </Form>
      </Modal>

      {/* Add/Edit Vocab Modal */}
      <Modal
        title={editingVocab ? 'Edit Vocabulary' : 'Add Vocabulary'}
        open={isVocabModalOpen}
        onCancel={() => setIsVocabModalOpen(false)}
        onOk={() => vocabForm.submit()}
        okText="Save"
        confirmLoading={vocabLoading}
        width={480}
        destroyOnHidden
      >
        {!editingVocab && (
          <Radio.Group
            value={vocabModalMode}
            onChange={(e) => setVocabModalMode(e.target.value)}
            optionType="button"
            buttonStyle="solid"
            size="small"
            style={{ marginTop: 12 }}
            options={[
              { label: 'Create New Word', value: 'new' },
              { label: 'Attach Existing Word', value: 'existing' },
            ]}
          />
        )}
        <Form
          form={vocabForm}
          layout="vertical"
          onFinish={handleSaveVocab}
          style={{ marginTop: 16 }}
          initialValues={editingVocab ?? { partOfSpeech: 'Noun', cefrLevel: 'A1' }}
        >
          {!editingVocab && vocabModalMode === 'existing' ? (
            <Form.Item
              name="existingVocabularyId"
              label="Select Existing Word"
              rules={[{ required: true, message: 'Select a word to attach' }]}
            >
              <Select
                showSearch
                placeholder="Search word..."
                optionFilterProp="label"
                options={vocabCatalog
                  .filter(v => !data.vocabularies.some(existing => existing.id === v.id))
                  .map(v => ({
                    value: v.id,
                    label: `${v.word} (${v.partOfSpeech ?? '—'}) — ${v.meaning}`,
                  }))}
              />
            </Form.Item>
          ) : (
            <>
              <Form.Item name="word" label="Word" rules={[{ required: true }]}><Input /></Form.Item>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 12 }}>
                <Form.Item name="partOfSpeech" label="Part of Speech" rules={[{ required: true }]}>
                  <Select options={POS_OPTIONS.map(t => ({ value: t, label: t }))} />
                </Form.Item>
                <Form.Item name="cefrLevel" label="CEFR Level">
                  <Select options={CEFR_OPTIONS.map(c => ({ value: c, label: c }))} />
                </Form.Item>
              </div>
              <Form.Item name="pronunciation" label="Pronunciation"><Input placeholder="e.g. /ˈæpl/" /></Form.Item>
              <Form.Item name="meaning" label="Meaning" rules={[{ required: true }]}>
                <Input.TextArea rows={2} />
              </Form.Item>
              <Form.Item name="description" label="Description"><Input.TextArea rows={2} /></Form.Item>
              <Form.Item name="exampleSentence" label="Example Sentence"><Input.TextArea rows={2} /></Form.Item>
              <Form.Item
                name="imageFile"
                label="Image"
                valuePropName="fileList"
                getValueFromEvent={(e: any) => Array.isArray(e) ? e : e?.fileList}
              >
                <Upload beforeUpload={() => false} maxCount={1} listType="picture">
                  <Button size="small" icon={<UploadOutlined />}>Select Image</Button>
                </Upload>
              </Form.Item>
            </>
          )}
        </Form>
      </Modal>
      {/* Add/Edit Reward Pet Modal */}
      <Modal
        title={editingPet ? 'Edit Drop Rate' : 'Add Reward Pet'}
        open={petModalOpen}
        onOk={() => petForm.submit()}
        closable={!petOutcomeUnknown}
        mask={{ closable: false }}
        onCancel={() => {
          if (petOutcomeUnknown) {
            message.warning('Retry the locked command to resolve its outcome before closing.');
            return;
          }
          pendingPetMutationRef.current = null;
          setPetModalOpen(false);
        }}
        confirmLoading={petSubmitting}
        okText={petOutcomeUnknown ? 'Retry same command' : editingPet ? 'Save' : 'Add'}
        width={380}
        destroyOnHidden
      >
        <Form
          form={petForm}
          layout="vertical"
          onFinish={handlePetSubmit}
          disabled={petSubmitting || petOutcomeUnknown}
          style={{ marginTop: 12 }}
          initialValues={
            editingPet
              ? { petId: editingPet.petId, dropRate: editingPet.dropRate, confirmHighImpactChange: false }
              : undefined
          }
        >
          <Form.Item name="petId" label="Pet" rules={[{ required: true, message: 'Required' }]}>
            <Select
              showSearch
              disabled={!!editingPet}
              placeholder="Select pet"
              optionFilterProp="label"
              options={petCatalog.map(p => ({
                value: p.id,
                label: `${p.name} (#${p.id} · ${p.rarity})`,
              }))}
            />
          </Form.Item>
          <Form.Item name="dropRate" label="Drop Rate (0.0 – 1.0)" rules={[{ required: true }]} initialValue={0.1}>
            <InputNumber style={{ width: '100%' }} min={0.01} max={1} step={0.05} precision={2} />
          </Form.Item>
          <Form.Item
            name="confirmHighImpactChange"
            valuePropName="checked"
            rules={[{
              validator: (_rule: unknown, checked: boolean) => checked
                ? Promise.resolve()
                : Promise.reject(new Error('Confirm the reward configuration change')),
            }]}
          >
            <Checkbox>I confirm this reward configuration change</Checkbox>
          </Form.Item>
        </Form>
      </Modal>

      <Modal
        title="Batch Attach Existing Words to Set"
        open={batchAttachOpen}
        onCancel={() => setBatchAttachOpen(false)}
        onOk={handleBatchAttach}
        confirmLoading={batchBusy}
        okText={`Attach ${batchSelectedIds.length || ''} Word(s)`}
        width={560}
        destroyOnHidden
      >
        <div style={{ display: 'flex', flexDirection: 'column', gap: 10, marginTop: 12 }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <span style={{ fontSize: 12, color: 'var(--text-muted)' }}>
              Choose multiple published words from your catalog to attach in one batch.
            </span>
            <Button
              size="small"
              onClick={() => {
                const available = vocabCatalog
                  .filter(v => !data.vocabularies.some(existing => existing.id === v.id))
                  .slice(0, 10)
                  .map(v => v.id);
                setBatchSelectedIds(available);
              }}
            >
              Select First 10 Available
            </Button>
          </div>
          <Select
            mode="multiple"
            showSearch
            allowClear
            style={{ width: '100%' }}
            placeholder="Select multiple words..."
            value={batchSelectedIds}
            onChange={setBatchSelectedIds}
            optionFilterProp="label"
            options={vocabCatalog
              .filter(v => !data.vocabularies.some(existing => existing.id === v.id))
              .map(v => ({
                value: v.id,
                label: `${v.word} (${v.partOfSpeech ?? '—'}) — ${v.meaning}`,
              }))}
          />
        </div>
      </Modal>

      <AiImageGeneratorModal
        open={aiBgOpen}
        onClose={() => setAiBgOpen(false)}
        defaultPrompt={aiBgOpen && isEditSetModalOpen ? buildSetBiomePrompt() : undefined}
        defaultAspectRatio="16:9"
        referenceHint={aiBgOpen && isEditSetModalOpen ? getSetBiomeHint() : undefined}
        onUseFile={(file) => setEditSetFile(file)}
      />
    </div>
  );
}

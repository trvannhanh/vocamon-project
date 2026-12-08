'use client';

import React, { useState, useEffect, useRef, useMemo } from 'react';
import {
  Table, Input, Select, Button, Modal, Form,
  App, Popconfirm, Space, Avatar, Tag, Upload,
  InputNumber, Row, Col, Switch, Alert, Dropdown,
} from 'antd';
import {
  SearchOutlined, EditOutlined, DeleteOutlined,
  PlusOutlined, UploadOutlined, HeartOutlined, ExperimentOutlined, PictureOutlined,
  OrderedListOutlined,
} from '@ant-design/icons';
import type { UploadFile } from 'antd';
import axios from 'axios';
import { authApi, endpoints } from '@/services/api';
import BulkImportModal, { type BulkOperationRowError } from '@/components/BulkImportModal';
import AiImageGeneratorModal from '@/components/AiImageGeneratorModal';
import PetVisualSlotsModal, { type PetVisualSlotAsset } from '@/components/PetVisualSlotsModal';
import {
  BIOME_VISUAL_PROFILES,
  buildSoulkinImagePrompt,
} from '@/utils/soulkinPromptBuilder';
import { getBiomesForPetTypes } from '@/app/(admin)/asset-readiness/readiness';

// ── Types ────────────────────────────────────────────────────────────────────
interface Pet {
  id: number;
  name: string;
  description: string;
  imageUrl: string;
  avatarUrl?: string;
  visualAssets?: Record<string, PetVisualSlotAsset>;
  rarity: string;
  type: string;
  secondaryType?: string;
  baseFormId?: number;
  nextEvolutionId?: number;
  requiredLevel?: number;
  order?: number;
  isActive?: boolean;
  imageSource?: string;
  imageLicense?: string;
  imageAttribution?: string;
  imageRightsCleared?: boolean;
}

// ── Constants ─────────────────────────────────────────────────────────────────
const RARITIES = ['Common', 'Uncommon', 'Rare', 'Epic', 'Legendary'];
const PET_TYPES = [
  'Hearth', 'Flora', 'Tide', 'Ember', 'Gale',
  'Aether', 'Forge', 'Pulse', 'Umbra', 'Chrono',
];

const RARITY_COLORS: Record<string, string> = {
  Common:    'default',
  Uncommon:  'success',
  Rare:      'processing',
  Epic:      'purple',
  Legendary: 'gold',
};

const TYPE_COLORS: Record<string, string> = {
  Hearth: 'orange',
  Flora:  'green',
  Tide:   'cyan',
  Ember:  'volcano',
  Gale:   'geekblue',
  Aether: 'blue',
  Forge:  'default',
  Pulse:  'magenta',
  Umbra:  'purple',
  Chrono: 'gold',
};

const PET_FIELD_LIMITS = {
  name: 100,
  description: 300,
  imageUrl: 200,
  imageLicense: 100,
  imageAttribution: 300,
} as const;

function validatePetBulkRows(rows: Record<string, unknown>[]): BulkOperationRowError[] {
  const errors: BulkOperationRowError[] = [];
  const checkMax = (
    rowIndex: number,
    rowKey: string | null,
    field: keyof typeof PET_FIELD_LIMITS,
    label: string,
    raw: unknown,
  ) => {
    if (typeof raw !== 'string') return;
    const len = raw.trim().length;
    const max = PET_FIELD_LIMITS[field];
    if (len > max) {
      errors.push({
        rowIndex,
        key: rowKey,
        errorCode: 'MAX_LENGTH',
        message: `${label} dài ${len}/${max} ký tự (vượt ${len - max} ký tự).`,
      });
    }
  };

  rows.forEach((row, idx) => {
    const key =
      (typeof row.name === 'string' && row.name.trim()) ||
      (typeof row.Name === 'string' && row.Name.trim()) ||
      (typeof row.tempKey === 'string' && row.tempKey.trim()) ||
      null;
    checkMax(idx, key, 'name', 'Name', row.name ?? row.Name);
    checkMax(idx, key, 'description', 'Description', row.description ?? row.Description);
    checkMax(idx, key, 'imageUrl', 'ImageUrl', row.imageUrl ?? row.ImageUrl);
    checkMax(idx, key, 'imageLicense', 'ImageLicense', row.imageLicense ?? row.ImageLicense);
    checkMax(idx, key, 'imageAttribution', 'ImageAttribution', row.imageAttribution ?? row.ImageAttribution);
  });

  return errors;
}

// ── Main Page ─────────────────────────────────────────────────────────────────
export default function PetsPage() {
  const { message } = App.useApp();

  const [pets, setPets] = useState<Pet[]>([]);
  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [orderDrafts, setOrderDrafts] = useState<Record<number, number | null>>({});
  const [savingOrderIds, setSavingOrderIds] = useState<Record<number, boolean>>({});
  const [bulkOrdering, setBulkOrdering] = useState(false);

  // Filters & Sorting
  const [search, setSearch] = useState('');
  const [filterRarity, setFilterRarity] = useState<string | undefined>();
  const [filterType, setFilterType] = useState<string | undefined>();
  const [filterOrderStatus, setFilterOrderStatus] = useState<'assigned' | 'missing' | undefined>();
  const [sortBy, setSortBy] = useState<'order_asc' | 'order_desc' | 'name_asc' | 'id_desc'>('order_asc');

  // Modal
  const [modalOpen, setModalOpen] = useState(false);
  const [bulkOpen, setBulkOpen] = useState(false);
  const [aiImageOpen, setAiImageOpen] = useState(false);
  const [slotsTargetPet, setSlotsTargetPet] = useState<Pet | null>(null);
  const [editingPet, setEditingPet] = useState<Pet | null>(null);
  const [form] = Form.useForm();
  const [fileList, setFileList] = useState<UploadFile[]>([]);
  const [promptBiome, setPromptBiome] = useState<string | undefined>();
  const [promptThemeNote, setPromptThemeNote] = useState<string>('');
  const [promptBgMode, setPromptBgMode] = useState<'magenta' | 'parchment'>('magenta');
  const handledDeepLinkRef = useRef(false);

  const watchedType = Form.useWatch('type', form) as string | undefined;
  const watchedSecondaryType = Form.useWatch('secondaryType', form) as string | undefined;
  const nativeBiomeSuggestions = getBiomesForPetTypes(watchedType, watchedSecondaryType);

  const buildPetAiPrompt = () => {
    const v = form.getFieldsValue();
    const basePet = v.baseFormId ? pets.find(p => p.id === v.baseFormId) : undefined;
    return buildSoulkinImagePrompt({
      name: v.name,
      description: v.description,
      type: v.type,
      secondaryType: v.secondaryType,
      rarity: v.rarity,
      baseFormId: v.baseFormId,
      baseFormName: basePet?.name,
      nextEvolutionId: v.nextEvolutionId,
      requiredLevel: v.requiredLevel,
      primaryBiome: promptBiome,
      vocabSetContext: promptThemeNote,
      backgroundMode: promptBgMode,
    }).prompt;
  };

  const getPetReferenceHint = () => {
    const v = form.getFieldsValue();
    const baseId = v.baseFormId as number | undefined;
    const basePet = baseId ? pets.find(p => p.id === baseId) : undefined;
    const spec = buildSoulkinImagePrompt({
      name: v.name,
      description: v.description,
      type: v.type,
      secondaryType: v.secondaryType,
      rarity: v.rarity,
      baseFormId: v.baseFormId,
      baseFormName: basePet?.name,
      nextEvolutionId: v.nextEvolutionId,
      requiredLevel: v.requiredLevel,
      primaryBiome: promptBiome,
      vocabSetContext: promptThemeNote,
      backgroundMode: promptBgMode,
    });
    const parts = [
      `Target grid: ${spec.recommendedGrid} (Stage ${spec.evolutionStage}) · Biome: ${spec.resolvedBiome} (Native: ${spec.nativeBiomes.join(', ')})`,
    ];
    if (basePet) {
      parts.push(`Evolves from ${basePet.name} (#${basePet.id}) — attach ${basePet.name}'s sprite to preserve silhouette & palette DNA.`);
    }
    return parts.join(' | ');
  };

  // ── Fetch ──────────────────────────────────────────────────────────────────
  useEffect(() => {
    let cancelled = false;

    const load = async () => {
      setLoading(true);
      try {
        const params: Record<string, unknown> = { pageSize: 500, sortBy };
        if (search) params.name = search;
        if (filterRarity !== undefined) params.rarity = RARITIES.indexOf(filterRarity);
        if (filterType !== undefined) params.type = PET_TYPES.indexOf(filterType);

        const res = await authApi.get<Pet[]>(endpoints.adminPets, { params });
        if (!cancelled) {
          setPets(res.data);
          if (!handledDeepLinkRef.current && typeof window !== 'undefined') {
            const editIdParam = new URLSearchParams(window.location.search).get('editId');
            if (editIdParam) {
              handledDeepLinkRef.current = true;
              const targetId = Number(editIdParam);
              const match = res.data.find(p => p.id === targetId);
              if (match) {
                setEditingPet(match);
                setFileList(
                  match.imageUrl
                    ? [{ uid: '-1', name: 'current', status: 'done', url: match.imageUrl }]
                    : [],
                );
                setModalOpen(true);
              }
              window.history.replaceState(null, '', '/pets');
            }
          }
        }
      } catch {
        if (!cancelled) message.error('Failed to load pets');
      } finally {
        if (!cancelled) setLoading(false);
      }
    };

    load();
    return () => { cancelled = true; };
  }, [search, filterRarity, filterType, sortBy, message]);

  const refresh = async () => {
    setLoading(true);
    try {
      const params: Record<string, unknown> = { pageSize: 500, sortBy };
      if (search) params.name = search;
      if (filterRarity !== undefined) params.rarity = RARITIES.indexOf(filterRarity);
      if (filterType !== undefined) params.type = PET_TYPES.indexOf(filterType);
      const res = await authApi.get<Pet[]>(endpoints.adminPets, { params });
      setPets(res.data);
    } catch {
      message.error('Failed to load pets');
    } finally {
      setLoading(false);
    }
  };

  const displayedPets = useMemo(() => {
    let list = pets;
    if (filterOrderStatus === 'assigned') {
      list = list.filter(p => p.order != null);
    } else if (filterOrderStatus === 'missing') {
      list = list.filter(p => p.order == null);
    }

    return [...list].sort((a, b) => {
      if (sortBy === 'order_desc') {
        const aMissing = a.order == null ? 1 : 0;
        const bMissing = b.order == null ? 1 : 0;
        if (aMissing !== bMissing) return aMissing - bMissing;
        if ((b.order ?? 0) !== (a.order ?? 0)) return (b.order ?? 0) - (a.order ?? 0);
        return b.id - a.id;
      }
      if (sortBy === 'name_asc') {
        const cmp = a.name.localeCompare(b.name, undefined, { sensitivity: 'base' });
        if (cmp !== 0) return cmp;
        return (a.order ?? Number.MAX_SAFE_INTEGER) - (b.order ?? Number.MAX_SAFE_INTEGER);
      }
      if (sortBy === 'id_desc') {
        return b.id - a.id;
      }
      // order_asc (default): 1 -> N, NULL last, tie-break by id
      const orderDiff =
        (a.order ?? Number.MAX_SAFE_INTEGER) - (b.order ?? Number.MAX_SAFE_INTEGER);
      return orderDiff !== 0 ? orderDiff : a.id - b.id;
    });
  }, [pets, filterOrderStatus, sortBy]);

  // ── Open modal ─────────────────────────────────────────────────────────────
  const openCreate = () => {
    setEditingPet(null);
    setFileList([]);
    setModalOpen(true);
  };

  const openEdit = (pet: Pet) => {
    setEditingPet(pet);
    setFileList(
      pet.imageUrl
        ? [{ uid: '-1', name: 'current', status: 'done', url: pet.imageUrl }]
        : [],
    );
    setModalOpen(true);
  };

  // ── Save (Create or Edit) ──────────────────────────────────────────────────
  const handleSave = async () => {
    try {
      await form.validateFields();
    } catch {
      return;
    }

    const values = form.getFieldsValue();
    const newFile = fileList.find(f => f.originFileObj);
    const hasUpload = Boolean(newFile?.originFileObj);
    const customUrl = !editingPet && values.imageUrl && values.imageUrl.trim() !== '' && values.imageUrl.trim() !== '/assets/pet-default.svg';

    if ((hasUpload || customUrl) && (!values.imageRightsCleared || !values.imageLicense?.trim() || !values.imageAttribution?.trim())) {
      message.error('When uploading a custom image or URL, you must provide Image License, Attribution, and confirm Rights Cleared.');
      return;
    }

    const formData = new FormData();
    formData.append('Name', values.name);
    formData.append('Description', values.description ?? '');
    formData.append('Rarity', String(RARITIES.indexOf(values.rarity)));
    formData.append('Type', String(PET_TYPES.indexOf(values.type)));
    if (values.secondaryType)
      formData.append('SecondaryType', String(PET_TYPES.indexOf(values.secondaryType)));
    if (values.requiredLevel != null)
      formData.append('RequiredLevel', String(values.requiredLevel));
    if (values.order != null)
      formData.append('Order', String(values.order));
    formData.append('IsActive', String(values.isActive ?? true));
    if (values.baseFormId != null)
      formData.append('BaseFormId', String(values.baseFormId));
    if (values.nextEvolutionId != null)
      formData.append('NextEvolutionId', String(values.nextEvolutionId));

    if (!editingPet && values.imageUrl)
      formData.append('ImageUrl', values.imageUrl.trim());
    if (values.imageSource)
      formData.append('ImageSource', values.imageSource.trim());
    if (values.imageLicense)
      formData.append('ImageLicense', values.imageLicense.trim());
    if (values.imageAttribution)
      formData.append('ImageAttribution', values.imageAttribution.trim());
    formData.append('ImageRightsCleared', String(Boolean(values.imageRightsCleared)));

    // Attach new image file if selected
    if (newFile?.originFileObj) {
      formData.append('ImageFile', newFile.originFileObj);
      formData.append('RemoveBackground', String(Boolean(values.removeBackground)));
    }

    setSaving(true);
    try {
      if (editingPet) {
        await authApi.put(endpoints.petDetail(editingPet.id), formData, {
          headers: { 'Content-Type': 'multipart/form-data' },
        });
        message.success('Pet updated');
      } else {
        await authApi.post(endpoints.pets, formData, {
          headers: { 'Content-Type': 'multipart/form-data' },
        });
        message.success('Pet created');
      }
      setModalOpen(false);
      refresh();
    } catch (err: unknown) {
      let errMsg = 'Failed to save pet';
      if (axios.isAxiosError(err)) {
        const data = err.response?.data as { detail?: string; message?: string; Message?: string; title?: string; issueCodes?: string[] } | string | undefined;
        if (typeof data === 'string') errMsg = data;
        else if (data?.detail) errMsg = data.detail;
        else if (data?.message || data?.Message) errMsg = data.message ?? data.Message!;
        else if (data?.issueCodes?.length) errMsg = `Catalog conflict: ${data.issueCodes.join(', ')}`;
        else if (data?.title) errMsg = data.title;
      }
      message.error(errMsg);
    } finally {
      setSaving(false);
    }
  };

  // ── Delete ─────────────────────────────────────────────────────────────────────────────
  const handleDelete = async (id: number) => {
    try {
      await authApi.delete(endpoints.petDetail(id));
      message.success('Pet deleted');
      refresh();
    } catch {
      message.error('Failed to delete pet');
    }
  };

  // ── Catalog Order (Inline & Auto-Number) ───────────────────────────────────
  const comparePetsByFamily = (a: Pet, b: Pet) => {
    const famA = a.baseFormId ?? a.id;
    const famB = b.baseFormId ?? b.id;
    if (famA !== famB) return famA - famB;
    const isRootA = a.baseFormId == null ? 0 : 1;
    const isRootB = b.baseFormId == null ? 0 : 1;
    if (isRootA !== isRootB) return isRootA - isRootB;
    const lvlA = a.requiredLevel ?? 0;
    const lvlB = b.requiredLevel ?? 0;
    if (lvlA !== lvlB) return lvlA - lvlB;
    return a.id - b.id;
  };

  const handleSaveSingleOrder = async (pet: Pet, rawOrder: number | null) => {
    const nextOrder = rawOrder == null ? null : Math.trunc(rawOrder);
    const currentOrder = pet.order ?? null;

    const clearDraft = () => {
      setOrderDrafts(prev => {
        if (!Object.prototype.hasOwnProperty.call(prev, pet.id)) return prev;
        const copy = { ...prev };
        delete copy[pet.id];
        return copy;
      });
    };

    if (nextOrder === currentOrder) {
      clearDraft();
      return;
    }

    if (nextOrder !== null && (!Number.isInteger(nextOrder) || nextOrder < 1)) {
      message.error('Order must be a positive integer (>= 1).');
      clearDraft();
      return;
    }

    setSavingOrderIds(prev => ({ ...prev, [pet.id]: true }));
    try {
      await authApi.patch(endpoints.petsCatalogOrder, {
        items: [{ petId: pet.id, order: nextOrder }],
      });
      setPets(prev =>
        prev.map(p => (p.id === pet.id ? { ...p, order: nextOrder ?? undefined } : p)),
      );
      clearDraft();
      message.success(`Updated Order for ${pet.name} → ${nextOrder ?? '—'}`);
    } catch (err: unknown) {
      clearDraft();
      let errMsg = `Failed to update Order for ${pet.name}`;
      if (axios.isAxiosError(err)) {
        const data = err.response?.data as { detail?: string; message?: string; Message?: string } | string | undefined;
        if (typeof data === 'string') errMsg = data;
        else if (data?.detail) errMsg = data.detail;
        else if (data?.message || data?.Message) errMsg = data.message ?? data.Message!;
      }
      message.error(errMsg);
    } finally {
      setSavingOrderIds(prev => {
        const copy = { ...prev };
        delete copy[pet.id];
        return copy;
      });
    }
  };

  const handleAutoNumberOrders = async (renumberAll: boolean) => {
    setBulkOrdering(true);
    try {
      const res = await authApi.get<Pet[]>(endpoints.adminPets, { params: { pageSize: 1000 } });
      const allPets = res.data;
      if (allPets.length === 0) {
        message.info('No pets found in catalog.');
        return;
      }

      let items: Array<{ petId: number; order: number }>;
      if (renumberAll) {
        const sorted = [...allPets].sort((a, b) => {
          const orderA = a.order ?? Number.MAX_SAFE_INTEGER;
          const orderB = b.order ?? Number.MAX_SAFE_INTEGER;
          if (orderA !== orderB) return orderA - orderB;
          return comparePetsByFamily(a, b);
        });
        items = sorted.map((p, idx) => ({ petId: p.id, order: idx + 1 }));
      } else {
        const maxOrder = allPets.reduce((max, p) => Math.max(max, p.order ?? 0), 0);
        const missing = allPets.filter(p => p.order == null).sort(comparePetsByFamily);
        if (missing.length === 0) {
          message.info('All pets already have an Order assigned.');
          return;
        }
        items = missing.map((p, idx) => ({ petId: p.id, order: maxOrder + idx + 1 }));
      }

      const patchRes = await authApi.patch<{ updatedCount: number }>(endpoints.petsCatalogOrder, {
        items,
      });
      setOrderDrafts({});
      message.success(
        renumberAll
          ? `Renumbered ${patchRes.data.updatedCount} pets (1 → ${items.length}).`
          : `Assigned sequential Order to ${patchRes.data.updatedCount} missing pets.`,
      );
      await refresh();
    } catch (err: unknown) {
      let errMsg = 'Failed to auto-number pet orders';
      if (axios.isAxiosError(err)) {
        const data = err.response?.data as { detail?: string; message?: string; Message?: string } | string | undefined;
        if (typeof data === 'string') errMsg = data;
        else if (data?.detail) errMsg = data.detail;
        else if (data?.message || data?.Message) errMsg = data.message ?? data.Message!;
      }
      message.error(errMsg);
    } finally {
      setBulkOrdering(false);
    }
  };

  // ── Columns ────────────────────────────────────────────────────────────────
  const columns = [
    {
      title: '',
      key: 'image',
      width: 52,
      render: (_: unknown, pet: Pet) => (
        <Avatar
          src={pet.imageUrl}
          size={36}
          icon={<HeartOutlined />}
          style={{ background: 'var(--bg-muted)' }}
        />
      ),
    },
    {
      title: 'Name',
      dataIndex: 'name',
      render: (name: string) => <span style={{ fontWeight: 500 }}>{name}</span>,
    },
    {
      title: 'Rarity',
      dataIndex: 'rarity',
      render: (r: string) => <Tag color={RARITY_COLORS[r] ?? 'default'}>{r}</Tag>,
      width: 100,
    },
    {
      title: 'Type',
      key: 'types',
      width: 160,
      render: (_: unknown, pet: Pet) => (
        <Space size={4}>
          <Tag color={TYPE_COLORS[pet.type] ?? 'default'}>{pet.type}</Tag>
          {pet.secondaryType && (
            <Tag color={TYPE_COLORS[pet.secondaryType] ?? 'default'}>{pet.secondaryType}</Tag>
          )}
        </Space>
      ),
    },
    {
      title: 'Req. Level',
      dataIndex: 'requiredLevel',
      width: 100,
      render: (v: number | undefined) => v ?? <span style={{ color: 'var(--text-muted)' }}>—</span>,
    },
    {
      title: 'Order',
      dataIndex: 'order',
      key: 'order',
      width: 100,
      sorter: true,
      sortOrder: sortBy === 'order_asc' ? ('ascend' as const) : sortBy === 'order_desc' ? ('descend' as const) : null,
      render: (_: number | undefined, pet: Pet) => {
        const hasDraft = Object.prototype.hasOwnProperty.call(orderDrafts, pet.id);
        const value = hasDraft ? orderDrafts[pet.id] : (pet.order ?? null);
        return (
          <InputNumber
            size="small"
            min={1}
            precision={0}
            placeholder="—"
            value={value}
            disabled={Boolean(savingOrderIds[pet.id]) || bulkOrdering}
            style={{ width: 76 }}
            onChange={val =>
              setOrderDrafts(prev => ({
                ...prev,
                [pet.id]: typeof val === 'number' ? val : null,
              }))
            }
            onBlur={() => {
              if (Object.prototype.hasOwnProperty.call(orderDrafts, pet.id)) {
                void handleSaveSingleOrder(pet, orderDrafts[pet.id]);
              }
            }}
            onPressEnter={e => {
              (e.currentTarget as HTMLInputElement).blur();
            }}
          />
        );
      },
    },
    {
      title: 'Status',
      dataIndex: 'isActive',
      width: 85,
      render: (v: boolean | undefined) => (
        <Tag color={v !== false ? 'success' : 'default'}>{v !== false ? 'Active' : 'Inactive'}</Tag>
      ),
    },
    {
      title: 'Base Form',
      dataIndex: 'baseFormId',
      width: 120,
      render: (v: number | undefined) => {
        if (!v) return <span style={{ color: 'var(--text-muted)' }}>—</span>;
        const match = pets.find(p => p.id === v);
        return match ? `${match.name} (#${v})` : `#${v}`;
      },
    },
    {
      title: 'Next Evo',
      dataIndex: 'nextEvolutionId',
      width: 120,
      render: (v: number | undefined) => {
        if (!v) return <span style={{ color: 'var(--text-muted)' }}>—</span>;
        const match = pets.find(p => p.id === v);
        return match ? `${match.name} (#${v})` : `#${v}`;
      },
    },
    {
      title: 'Visual Slots',
      key: 'visualSlots',
      width: 155,
      render: (_: unknown, pet: Pet) => {
        const hasBase = Boolean(pet.imageUrl && pet.imageUrl !== '/assets/pet-default.svg');
        const hasAvatar = Boolean(pet.visualAssets?.Avatar || pet.avatarUrl);
        const hasIdle = Boolean(pet.visualAssets?.IdleSprite);
        return (
          <Space size={4} wrap>
            <Tag color={hasBase ? 'green' : 'default'} style={{ marginInlineEnd: 0, fontSize: 10 }}>
              Base
            </Tag>
            <Tag color={hasAvatar ? 'blue' : 'default'} style={{ marginInlineEnd: 0, fontSize: 10 }}>
              Avatar
            </Tag>
            <Tag color={hasIdle ? 'purple' : 'default'} style={{ marginInlineEnd: 0, fontSize: 10 }}>
              Idle
            </Tag>
          </Space>
        );
      },
    },
    {
      title: 'Actions',
      key: 'actions',
      width: 145,
      render: (_: unknown, pet: Pet) => (
        <Space size={4}>
          <Button
            type="text"
            size="small"
            icon={<PictureOutlined />}
            title="Manage Visual Slots (Base / Avatar / Idle)"
            onClick={() => setSlotsTargetPet(pet)}
          />
          <Button
            type="text"
            size="small"
            icon={<EditOutlined />}
            onClick={() => openEdit(pet)}
          />
          <Popconfirm
            title="Delete this pet?"
            description={`"${pet.name}" will be permanently removed.`}
            onConfirm={() => handleDelete(pet.id)}
            okText="Delete"
            okButtonProps={{ danger: true }}
          >
            <Button type="text" size="small" danger icon={<DeleteOutlined />} />
          </Popconfirm>
        </Space>
      ),
    },
  ];

  // ── Render ─────────────────────────────────────────────────────────────────
  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">Pet Management</h1>
          <p className="page-subtitle">Create, edit and remove pets from the platform.</p>
        </div>
        <Space>
          <Dropdown
            disabled={bulkOrdering}
            menu={{
              items: [
                {
                  key: 'fill-missing',
                  label: 'Fill Missing Orders (NULL)',
                  onClick: () => void handleAutoNumberOrders(false),
                },
                {
                  key: 'renumber-all',
                  label: 'Renumber All (1 → N)',
                  onClick: () => void handleAutoNumberOrders(true),
                },
              ],
            }}
          >
            <Button icon={<OrderedListOutlined />} loading={bulkOrdering}>
              Auto-Number Orders
            </Button>
          </Dropdown>
          <Button icon={<UploadOutlined />} onClick={() => setBulkOpen(true)}>
            Bulk Import (JSON/CSV)
          </Button>
          <Button type="primary" icon={<PlusOutlined />} onClick={openCreate}>
            Create Pet
          </Button>
        </Space>
      </div>

      {/* Filters */}
      <div style={{ display: 'flex', gap: 8, marginBottom: 16, flexWrap: 'wrap' }}>
        <Input
          prefix={<SearchOutlined />}
          placeholder="Search by name…"
          value={search}
          onChange={e => setSearch(e.target.value)}
          style={{ width: 220 }}
          allowClear
        />
        <Select
          placeholder="Rarity"
          value={filterRarity}
          onChange={v => setFilterRarity(v)}
          allowClear
          style={{ width: 140 }}
          options={RARITIES.map(r => ({
            value: r,
            label: <Tag color={RARITY_COLORS[r]}>{r}</Tag>,
          }))}
        />
        <Select
          placeholder="Type"
          value={filterType}
          onChange={v => setFilterType(v)}
          allowClear
          style={{ width: 140 }}
          options={PET_TYPES.map(t => ({ value: t, label: t }))}
        />
        <Select
          placeholder="Order status"
          value={filterOrderStatus}
          onChange={v => setFilterOrderStatus(v)}
          allowClear
          style={{ width: 170 }}
          options={[
            { value: 'assigned', label: 'Has Order' },
            { value: 'missing', label: 'Missing Order (NULL)' },
          ]}
        />
        <Select
          value={sortBy}
          onChange={v => setSortBy(v)}
          style={{ width: 185 }}
          options={[
            { value: 'order_asc', label: 'Sort: Order ↑ (1 → N)' },
            { value: 'order_desc', label: 'Sort: Order ↓ (N → 1)' },
            { value: 'name_asc', label: 'Sort: Name (A → Z)' },
            { value: 'id_desc', label: 'Sort: ID (Newest)' },
          ]}
        />
      </div>

      {/* Table */}
      <Table
        dataSource={displayedPets}
        columns={columns}
        rowKey="id"
        loading={loading}
        size="small"
        onChange={(_pagination, _filters, sorter) => {
          const single = Array.isArray(sorter) ? sorter[0] : sorter;
          if (single?.columnKey === 'order') {
            setSortBy(single.order === 'descend' ? 'order_desc' : 'order_asc');
          }
        }}
        pagination={{
          pageSize: 20,
          showSizeChanger: false,
          showTotal: total => `${total} pets`,
        }}
        style={{ background: 'var(--bg-surface)' }}
      />

      {/* Create / Edit Modal */}
      <Modal
        open={modalOpen}
        title={editingPet ? `Edit — ${editingPet.name}` : 'Create Pet'}
        onCancel={() => setModalOpen(false)}
        onOk={handleSave}
        okText={editingPet ? 'Save' : 'Create'}
        confirmLoading={saving}
        width={560}
        destroyOnHidden
      >
        <Form
          form={form}
          layout="vertical"
          style={{ marginTop: 16 }}
          initialValues={
            editingPet
              ? {
                  name: editingPet.name,
                  description: editingPet.description,
                  rarity: editingPet.rarity,
                  type: editingPet.type,
                  secondaryType: editingPet.secondaryType,
                  requiredLevel: editingPet.requiredLevel,
                  order: editingPet.order,
                  isActive: editingPet.isActive ?? true,
                  baseFormId: editingPet.baseFormId,
                  nextEvolutionId: editingPet.nextEvolutionId,
                  imageLicense: editingPet.imageLicense,
                  imageAttribution: editingPet.imageAttribution,
                  imageRightsCleared: editingPet.imageRightsCleared ?? false,
                  imageUrl: editingPet.imageUrl,
                  removeBackground: false,
                }
              : { isActive: true, imageRightsCleared: false, removeBackground: false }
          }
        >
          <Row gutter={12}>
            <Col span={12}>
              <Form.Item
                name="name"
                label="Name"
                rules={[
                  { required: true, message: 'Required' },
                  {
                    max: PET_FIELD_LIMITS.name,
                    message: `Tên Pet không được vượt quá ${PET_FIELD_LIMITS.name} ký tự`,
                  },
                ]}
              >
                <Input
                  placeholder="e.g. Flamequill"
                  count={{ show: true, max: PET_FIELD_LIMITS.name }}
                />
              </Form.Item>
            </Col>
            <Col span={4}>
              <Form.Item name="order" label="Order">
                <InputNumber min={1} style={{ width: '100%' }} placeholder="#" />
              </Form.Item>
            </Col>
            <Col span={4}>
              <Form.Item name="requiredLevel" label="Req. Lv">
                <InputNumber min={1} style={{ width: '100%' }} placeholder="1" />
              </Form.Item>
            </Col>
            <Col span={4}>
              <Form.Item name="isActive" label="Active" valuePropName="checked">
                <Switch />
              </Form.Item>
            </Col>
          </Row>

          <Form.Item
            name="description"
            label="Description"
            rules={[
              { required: true, message: 'Description is required' },
              {
                max: PET_FIELD_LIMITS.description,
                message: `Mô tả (Description) tối đa ${PET_FIELD_LIMITS.description} ký tự — vui lòng rút ngắn trước khi lưu`,
              },
            ]}
          >
            <Input.TextArea
              rows={3}
              placeholder="Short description…"
              count={{ show: true, max: PET_FIELD_LIMITS.description }}
            />
          </Form.Item>

          <Row gutter={12}>
            <Col span={8}>
              <Form.Item name="rarity" label="Rarity" rules={[{ required: true, message: 'Required' }]}>
                <Select
                  placeholder="Select"
                  options={RARITIES.map(r => ({
                    value: r,
                    label: <Tag color={RARITY_COLORS[r]}>{r}</Tag>,
                  }))}
                />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="type" label="Type" rules={[{ required: true, message: 'Required' }]}>
                <Select
                  placeholder="Primary type"
                  showSearch
                  options={PET_TYPES.map(t => ({ value: t, label: t }))}
                />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="secondaryType" label="Secondary Type">
                <Select
                  placeholder="Optional"
                  allowClear
                  showSearch
                  options={PET_TYPES.map(t => ({ value: t, label: t }))}
                />
              </Form.Item>
            </Col>
          </Row>

          <Row gutter={12}>
            <Col span={12}>
              <Form.Item name="baseFormId" label="Base Form">
                <Select
                  allowClear
                  showSearch
                  placeholder="Select base pet (optional)"
                  optionFilterProp="label"
                  options={pets
                    .filter(p => !editingPet || p.id !== editingPet.id)
                    .map(p => ({ value: p.id, label: `${p.name} (#${p.id} · ${p.rarity})` }))}
                />
              </Form.Item>
            </Col>
            <Col span={12}>
              <Form.Item name="nextEvolutionId" label="Next Evolution">
                <Select
                  allowClear
                  showSearch
                  placeholder="Select evolution target (optional)"
                  optionFilterProp="label"
                  options={pets
                    .filter(p => !editingPet || p.id !== editingPet.id)
                    .map(p => ({ value: p.id, label: `${p.name} (#${p.id} · ${p.rarity})` }))}
                />
              </Form.Item>
            </Col>
          </Row>

          <Alert
            type="info"
            showIcon
            style={{ marginBottom: 12, fontSize: 12 }}
            title="If no image is uploaded, the system uses the default image /assets/pet-default.svg. If you upload an image or enter a custom URL, you must fill in License and Attribution and confirm Rights Cleared."
          />

          <Form.Item label="Upload Image & AI Visual DNA">
            <Space orientation="vertical" size={8} style={{ width: '100%' }}>
              <Row gutter={8}>
                <Col span={10}>
                  <Select
                    allowClear
                    placeholder={`Auto Biome (${nativeBiomeSuggestions[0] ?? 'DailyLife'})`}
                    value={promptBiome}
                    onChange={setPromptBiome}
                    style={{ width: '100%' }}
                    options={Object.entries(BIOME_VISUAL_PROFILES).map(([key, profile]) => ({
                      value: key,
                      label: `${nativeBiomeSuggestions.includes(key) ? '★ ' : ''}${key} — ${profile.regionNameEn}`,
                    }))}
                  />
                </Col>
                <Col span={9}>
                  <Input
                    placeholder="Vocabulary set context (e.g. teacup, morning clock...)"
                    value={promptThemeNote}
                    onChange={e => setPromptThemeNote(e.target.value)}
                  />
                </Col>
                <Col span={5}>
                  <Select
                    value={promptBgMode}
                    onChange={setPromptBgMode}
                    style={{ width: '100%' }}
                    options={[
                      { value: 'magenta', label: 'BG #FF00FF' },
                      { value: 'parchment', label: 'BG Parchment' },
                    ]}
                  />
                </Col>
              </Row>
              <Space wrap align="start">
                <Upload
                  listType="picture"
                  fileList={fileList}
                  maxCount={1}
                  beforeUpload={() => false}
                  onChange={({ fileList: fl }) => setFileList(fl)}
                  accept="image/*"
                >
                  <Button icon={<UploadOutlined />}>Upload Image</Button>
                </Upload>
                <Button icon={<ExperimentOutlined />} onClick={() => setAiImageOpen(true)}>
                  Generate with AI (7-Layer DNA)
                </Button>
                {editingPet && (
                  <Button
                    icon={<PictureOutlined />}
                    onClick={() => {
                      const target = editingPet;
                      setModalOpen(false);
                      setSlotsTargetPet(target);
                    }}
                  >
                    Manage Visual Slots (Avatar / Idle)
                  </Button>
                )}
              </Space>
              <div
                style={{
                  display: 'flex',
                  alignItems: 'center',
                  justifyContent: 'space-between',
                  gap: 12,
                  padding: '8px 12px',
                  borderRadius: 6,
                  background: 'var(--bg-muted)',
                  border: '1px solid var(--border)',
                }}
              >
                <div>
                  <div style={{ fontSize: 13, fontWeight: 500 }}>
                    Remove Background (Auto)
                  </div>
                  <div style={{ fontSize: 11, color: 'var(--text-muted)' }}>
                    Tách nền phẳng đơn sắc (#FF00FF, trắng, parchment) cho ảnh upload trước khi lưu lên kho ảnh.
                  </div>
                </div>
                <Form.Item name="removeBackground" valuePropName="checked" noStyle>
                  <Switch />
                </Form.Item>
              </div>
            </Space>
          </Form.Item>

          {!editingPet && (
            <Form.Item
              name="imageUrl"
              label="Or Custom Image URL (optional)"
              rules={[
                {
                  max: PET_FIELD_LIMITS.imageUrl,
                  message: `Image URL không được vượt quá ${PET_FIELD_LIMITS.imageUrl} ký tự`,
                },
              ]}
            >
              <Input
                placeholder="/assets/pet-default.svg or https://..."
                count={{ show: true, max: PET_FIELD_LIMITS.imageUrl }}
              />
            </Form.Item>
          )}

          <Row gutter={12}>
            <Col span={10}>
              <Form.Item
                name="imageLicense"
                label="Image License"
                rules={[
                  {
                    max: PET_FIELD_LIMITS.imageLicense,
                    message: `Image License tối đa ${PET_FIELD_LIMITS.imageLicense} ký tự`,
                  },
                ]}
              >
                <Input
                  placeholder="e.g. CC-BY-4.0 or WORDSOUL_INTERNAL"
                  count={{ show: true, max: PET_FIELD_LIMITS.imageLicense }}
                />
              </Form.Item>
            </Col>
            <Col span={10}>
              <Form.Item
                name="imageAttribution"
                label="Image Attribution"
                rules={[
                  {
                    max: PET_FIELD_LIMITS.imageAttribution,
                    message: `Image Attribution tối đa ${PET_FIELD_LIMITS.imageAttribution} ký tự`,
                  },
                ]}
              >
                <Input
                  placeholder="e.g. Artist / Studio"
                  count={{ show: true, max: PET_FIELD_LIMITS.imageAttribution }}
                />
              </Form.Item>
            </Col>
            <Col span={4}>
              <Form.Item name="imageRightsCleared" label="Rights OK" valuePropName="checked">
                <Switch />
              </Form.Item>
            </Col>
          </Row>
        </Form>
      </Modal>

      <PetVisualSlotsModal
        open={Boolean(slotsTargetPet)}
        pet={slotsTargetPet}
        baseFormName={
          slotsTargetPet?.baseFormId
            ? pets.find(p => p.id === slotsTargetPet.baseFormId)?.name
            : undefined
        }
        onClose={() => setSlotsTargetPet(null)}
        onChanged={() => refresh()}
      />

      <AiImageGeneratorModal
        open={aiImageOpen}
        onClose={() => setAiImageOpen(false)}
        defaultPrompt={aiImageOpen && modalOpen ? buildPetAiPrompt() : undefined}
        defaultAspectRatio="1:1"
        referenceHint={aiImageOpen && modalOpen ? getPetReferenceHint() : undefined}
        onUseFile={(file, previewDataUrl) => {
          setFileList([
            {
              uid: `ai-${Date.now()}`,
              name: file.name,
              status: 'done',
              url: previewDataUrl,
              originFileObj: file as UploadFile['originFileObj'],
            },
          ]);
          form.setFieldsValue({
            imageLicense: 'WORDSOUL_AI_NANO_BANANA_2_1',
            imageAttribution: 'Google Gemini Nano Banana 2.1 (Admin Studio)',
            imageRightsCleared: true,
          });
        }}
      />

      <BulkImportModal
        open={bulkOpen}
        onClose={() => setBulkOpen(false)}
        title="Bulk Import Pets (with Evolution Chain Resolution)"
        subtitle="Supports TempKey / BaseFormKey / NextEvolutionKey intra-batch links, Dry-Run validation, JSON or CSV."
        templateFilePrefix="wordsoul-pets"
        csvSchema={{
          numericFields: ['requiredLevel', 'order', 'baseFormId', 'nextEvolutionId'],
          booleanFields: ['isActive', 'imageRightsCleared'],
        }}
        validateRows={validatePetBulkRows}
        sampleRows={[
          {
            tempKey: 'mote-1',
            name: 'Mote',
            description: 'A warm sun-mote drifting by morning windowsills.',
            rarity: 'Common',
            type: 'Hearth',
            requiredLevel: 1,
            order: 101,
            isActive: true,
            nextEvolutionKey: 'mote-2',
            imageUrl: '/assets/pet-default.svg',
          },
          {
            tempKey: 'mote-2',
            name: 'Loomis',
            description: 'A gentle lantern-weaver that gathers small daily habits.',
            rarity: 'Uncommon',
            type: 'Hearth',
            secondaryType: 'Pulse',
            requiredLevel: 12,
            order: 102,
            isActive: true,
            baseFormKey: 'mote-1',
            nextEvolutionKey: 'mote-3',
            imageUrl: '/assets/pet-default.svg',
          },
          {
            tempKey: 'mote-3',
            name: 'Hearthowl',
            description: 'Calm hearth-owl whose amber eyes keep ordinary moments bright.',
            rarity: 'Rare',
            type: 'Hearth',
            secondaryType: 'Pulse',
            requiredLevel: 24,
            order: 103,
            isActive: true,
            baseFormKey: 'mote-1',
            imageUrl: '/assets/pet-default.svg',
          },
        ]}
        onSubmitBulk={async (rows, dryRun) => {
          const { data } = await authApi.post(endpoints.petsBulkImport, { pets: rows, dryRun });
          return data;
        }}
        onSuccess={() => refresh()}
      />
    </div>
  );
}

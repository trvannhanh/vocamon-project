'use client';

import React, { useCallback, useEffect, useMemo, useState } from 'react';
import {
  Alert,
  App,
  Button,
  Card,
  Col,
  Input,
  Progress,
  Row,
  Select,
  Space,
  Statistic,
  Table,
  Tabs,
  Tag,
  Tooltip,
  Typography,
} from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  CheckCircleOutlined,
  CloseCircleOutlined,
  ExclamationCircleOutlined,
  ExportOutlined,
  MinusCircleOutlined,
  ReloadOutlined,
  SearchOutlined,
} from '@ant-design/icons';
import { useRouter } from 'next/navigation';
import { authApi, endpoints } from '@/services/api';
import {
  BIOME_OPTIONS,
  computeSummary,
  evaluateSoulkinReadiness,
  evaluateVocabularySetReadiness,
  evaluateWardenReadiness,
  evaluateWordReadiness,
  type GymLeaderAssetRecord,
  type PetAssetRecord,
  type PillarCheck,
  type ReadinessRow,
  type VocabularyAssetRecord,
  type VocabularySetAssetRecord,
} from './readiness';

const { Text, Title } = Typography;

function PillarTag({ check }: { check: PillarCheck }) {
  const config = {
    ready: { color: 'success', icon: <CheckCircleOutlined />, label: 'Ready' },
    warn: { color: 'warning', icon: <ExclamationCircleOutlined />, label: 'Needs Review' },
    missing: { color: 'error', icon: <CloseCircleOutlined />, label: 'Missing' },
    na: { color: 'default', icon: <MinusCircleOutlined />, label: 'Shared / N/A' },
  }[check.status];

  return (
    <Tooltip title={check.detail}>
      <Tag color={config.color} icon={config.icon} style={{ cursor: 'help', marginInlineEnd: 0 }}>
        {config.label}
      </Tag>
    </Tooltip>
  );
}

function normalizeArray<T>(payload: unknown): T[] {
  if (Array.isArray(payload)) return payload as T[];
  if (payload && typeof payload === 'object' && 'items' in payload) {
    const items = (payload as { items?: unknown }).items;
    if (Array.isArray(items)) return items as T[];
  }
  return [];
}

export default function AssetReadinessPage() {
  const { message } = App.useApp();
  const router = useRouter();

  const [loading, setLoading] = useState(true);
  const [refreshTick, setRefreshTick] = useState(0);
  const [pets, setPets] = useState<PetAssetRecord[]>([]);
  const [sets, setSets] = useState<VocabularySetAssetRecord[]>([]);
  const [gyms, setGyms] = useState<GymLeaderAssetRecord[]>([]);
  const [words, setWords] = useState<VocabularyAssetRecord[]>([]);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [selectedBiome, setSelectedBiome] = useState<string>('ALL');
  const [statusFilter, setStatusFilter] = useState<'ALL' | 'READY' | 'INCOMPLETE'>('ALL');
  const [search, setSearch] = useState('');
  const [activeTab, setActiveTab] = useState<string>('soulkins');

  const handleRefresh = useCallback(() => {
    setLoading(true);
    setLoadError(null);
    setRefreshTick(prev => prev + 1);
  }, []);

  useEffect(() => {
    let cancelled = false;

    Promise.all([
      authApi.get(endpoints.adminPets, { params: { pageSize: 500 } }),
      authApi.get(endpoints.vocabularySets, { params: { pageNumber: 1, pageSize: 200 } }),
      authApi.get(endpoints.adminGyms),
      authApi.get(endpoints.vocabularies, { params: { pageNumber: 1, pageSize: 200 } }),
    ])
      .then(([petsRes, setsRes, gymsRes, wordsRes]) => {
        if (cancelled) return;
        setPets(normalizeArray<PetAssetRecord>(petsRes.data));
        setSets(normalizeArray<VocabularySetAssetRecord>(setsRes.data));
        setGyms(normalizeArray<GymLeaderAssetRecord>(gymsRes.data));
        setWords(normalizeArray<VocabularyAssetRecord>(wordsRes.data));
        setLoadError(null);
      })
      .catch(() => {
        if (cancelled) return;
        const msg = 'Failed to load Asset Readiness data from the API.';
        setLoadError(msg);
        message.error(msg);
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [refreshTick, message]);

  const soulkinRows = useMemo(() => pets.map(evaluateSoulkinReadiness), [pets]);
  const setRows = useMemo(() => sets.map(evaluateVocabularySetReadiness), [sets]);
  const wardenRows = useMemo(() => gyms.map(evaluateWardenReadiness), [gyms]);
  const wordRows = useMemo(() => words.map(evaluateWordReadiness), [words]);

  // Vertical Slice 01 (DailyLife) spotlight metrics
  const dailyLifeMetrics = useMemo(() => {
    const dlSoulkins = soulkinRows.filter(r => r.biomes.includes('DailyLife'));
    const dlSets = setRows.filter(r => r.biomes.includes('DailyLife'));
    const dlWardens = wardenRows.filter(r => r.biomes.includes('DailyLife'));
    const combined = [...dlSoulkins, ...dlSets, ...dlWardens];
    return {
      soulkins: computeSummary(dlSoulkins),
      sets: computeSummary(dlSets),
      wardens: computeSummary(dlWardens),
      overall: computeSummary(combined),
    };
  }, [soulkinRows, setRows, wardenRows]);

  const applyFilters = useCallback(
    (rows: ReadinessRow[], filterBiome: boolean) => {
      const q = search.trim().toLowerCase();
      return rows.filter(row => {
        if (filterBiome && selectedBiome !== 'ALL' && !row.biomes.includes(selectedBiome)) {
          return false;
        }
        if (statusFilter === 'READY' && !row.overallReady) return false;
        if (statusFilter === 'INCOMPLETE' && row.overallReady) return false;
        if (q) {
          const hay = `${row.name} ${row.subtitle ?? ''} ${row.biomes.join(' ')}`.toLowerCase();
          if (!hay.includes(q)) return false;
        }
        return true;
      });
    },
    [search, selectedBiome, statusFilter],
  );

  const filteredSoulkins = useMemo(() => applyFilters(soulkinRows, true), [applyFilters, soulkinRows]);
  const filteredSets = useMemo(() => applyFilters(setRows, true), [applyFilters, setRows]);
  const filteredWardens = useMemo(() => applyFilters(wardenRows, true), [applyFilters, wardenRows]);
  const filteredWords = useMemo(() => applyFilters(wordRows, false), [applyFilters, wordRows]);

  const activeRows = useMemo(() => {
    switch (activeTab) {
      case 'sets':
        return filteredSets;
      case 'wardens':
        return filteredWardens;
      case 'words':
        return filteredWords;
      default:
        return filteredSoulkins;
    }
  }, [activeTab, filteredSoulkins, filteredSets, filteredWardens, filteredWords]);

  const activeSummary = useMemo(() => computeSummary(activeRows), [activeRows]);

  const columns: ColumnsType<ReadinessRow> = useMemo(
    () => [
      {
        title: 'Content',
        dataIndex: 'name',
        key: 'name',
        width: 240,
        render: (_val, row) => (
          <div>
            <Space size={6}>
              <Text strong>{row.name}</Text>
              {!row.isActive && <Tag>Inactive</Tag>}
            </Space>
            {row.subtitle && (
              <div>
                <Text type="secondary" style={{ fontSize: 12 }}>
                  {row.subtitle}
                </Text>
              </div>
            )}
          </div>
        ),
      },
      {
        title: 'Biomes',
        dataIndex: 'biomes',
        key: 'biome',
        width: 190,
        render: (biomes: string[]) => (
          <Tooltip title={biomes.join(', ')}>
            <Space size={[4, 4]} wrap>
              {biomes.slice(0, 2).map(b => (
                <Tag key={b} color={b === 'DailyLife' ? 'gold' : 'default'} style={{ marginInlineEnd: 0 }}>
                  {b}
                </Tag>
              ))}
              {biomes.length > 2 && <Tag style={{ marginInlineEnd: 0 }}>+{biomes.length - 2}</Tag>}
            </Space>
          </Tooltip>
        ),
      },
      {
        title: 'Data',
        key: 'data',
        width: 135,
        render: (_v, row) => <PillarTag check={row.data} />,
      },
      {
        title: 'Lore',
        key: 'lore',
        width: 135,
        render: (_v, row) => <PillarTag check={row.lore} />,
      },
      {
        title: 'Visual',
        key: 'visual',
        width: 135,
        render: (_v, row) => <PillarTag check={row.visual} />,
      },
      {
        title: 'Audio',
        key: 'audio',
        width: 135,
        render: (_v, row) => <PillarTag check={row.audio} />,
      },
      {
        title: 'Status',
        key: 'overall',
        width: 130,
        render: (_v, row) =>
          row.overallReady ? (
            <Tag color="green">Ready</Tag>
          ) : (
            <Tag color="volcano">
              {row.missingCount} {row.missingCount === 1 ? 'issue' : 'issues'}
            </Tag>
          ),
      },
      {
        title: 'Action',
        key: 'action',
        width: 115,
        fixed: 'right',
        render: (_v, row) => (
          <Button
            size="small"
            icon={<ExportOutlined />}
            onClick={() => router.push(row.editHref)}
          >
            {row.actionLabel ?? 'Edit'}
          </Button>
        ),
      },
    ],
    [router],
  );

  return (
    <Space orientation="vertical" size={16} style={{ width: '100%' }}>
      <Row justify="space-between" align="middle" gutter={[12, 12]}>
        <Col>
          <Title level={4} style={{ margin: 0 }}>
            Asset Readiness Matrix
          </Title>
          <Text type="secondary">
            Track the 4 release pillars (Data · Lore · Visual · Audio) per WordSoul Content Bible v1.0.
          </Text>
        </Col>
        <Col>
          <Space>
            <Button
              type={selectedBiome === 'DailyLife' ? 'primary' : 'default'}
              onClick={() => setSelectedBiome(prev => (prev === 'DailyLife' ? 'ALL' : 'DailyLife'))}
            >
              {selectedBiome === 'DailyLife' ? 'Filtered: DailyLife' : 'Vertical Slice Only (DailyLife)'}
            </Button>
            <Button icon={<ReloadOutlined />} loading={loading} onClick={handleRefresh}>
              Refresh
            </Button>
          </Space>
        </Col>
      </Row>

      {loadError && <Alert type="error" showIcon title={loadError} />}

      {/* Vertical Slice 01 (DailyLife) Spotlight */}
      <Card
        size="small"
        title="Vertical Slice 01 — DailyLife Biome (Hearthlane)"
        extra={
          <Text strong>
            {dailyLifeMetrics.overall.readyCount}/{dailyLifeMetrics.overall.total} items ready ({dailyLifeMetrics.overall.readyPercent}%)
          </Text>
        }
      >
        <Row gutter={[16, 12]} align="middle">
          <Col xs={24} md={9}>
            <Progress
              percent={dailyLifeMetrics.overall.readyPercent}
              status={dailyLifeMetrics.overall.readyPercent === 100 ? 'success' : 'active'}
            />
          </Col>
          <Col xs={8} md={5}>
            <Statistic
              title="Soulkins (Target 7–9)"
              value={`${dailyLifeMetrics.soulkins.readyCount}/${dailyLifeMetrics.soulkins.total}`}
              styles={{ content: { fontSize: 18 } }}
            />
          </Col>
          <Col xs={8} md={5}>
            <Statistic
              title="Vocab Sets (Target 3–5)"
              value={`${dailyLifeMetrics.sets.readyCount}/${dailyLifeMetrics.sets.total}`}
              styles={{ content: { fontSize: 18 } }}
            />
          </Col>
          <Col xs={8} md={5}>
            <Statistic
              title="Realm Wardens (Target 1)"
              value={`${dailyLifeMetrics.wardens.readyCount}/${dailyLifeMetrics.wardens.total}`}
              styles={{ content: { fontSize: 18 } }}
            />
          </Col>
        </Row>
      </Card>

      {/* Active Tab KPIs */}
      <Row gutter={[12, 12]}>
        <Col xs={12} md={6}>
          <Card size="small">
            <Statistic title="Readiness Rate (Active Tab)" value={activeSummary.readyPercent} suffix="%" />
          </Card>
        </Col>
        <Col xs={12} md={6}>
          <Card size="small">
            <Statistic
              title="Lore Ready"
              value={activeSummary.loreReadyCount}
              suffix={`/ ${activeSummary.total}`}
            />
          </Card>
        </Col>
        <Col xs={12} md={6}>
          <Card size="small">
            <Statistic
              title="Visual Cleared"
              value={activeSummary.visualClearedCount}
              suffix={`/ ${activeSummary.total}`}
            />
          </Card>
        </Col>
        <Col xs={12} md={6}>
          <Card size="small">
            <Statistic
              title="Needs Attention"
              value={activeSummary.incompleteCount}
              styles={{ content: { color: activeSummary.incompleteCount > 0 ? '#cf1322' : '#389e0d' } }}
            />
          </Card>
        </Col>
      </Row>

      {/* Filters + Matrix Table */}
      <Card size="small">
        <Space wrap style={{ marginBottom: 16 }}>
          <Input
            allowClear
            placeholder="Search by name or Biome..."
            prefix={<SearchOutlined />}
            value={search}
            onChange={e => setSearch(e.target.value)}
            style={{ width: 240 }}
          />
          <Select
            value={selectedBiome}
            onChange={setSelectedBiome}
            style={{ width: 180 }}
            options={[
              { value: 'ALL', label: 'All Biomes' },
              ...BIOME_OPTIONS.map(b => ({ value: b, label: b })),
            ]}
          />
          <Select
            value={statusFilter}
            onChange={setStatusFilter}
            style={{ width: 180 }}
            options={[
              { value: 'ALL', label: 'All Statuses' },
              { value: 'INCOMPLETE', label: 'Incomplete Only' },
              { value: 'READY', label: 'Ready Only' },
            ]}
          />
        </Space>

        <Tabs
          activeKey={activeTab}
          onChange={setActiveTab}
          items={[
            {
              key: 'soulkins',
              label: `Soulkins (${filteredSoulkins.length})`,
              children: (
                <Table<ReadinessRow>
                  rowKey="key"
                  size="small"
                  loading={loading}
                  columns={columns}
                  dataSource={filteredSoulkins}
                  scroll={{ x: 1050 }}
                  pagination={{ pageSize: 15, showSizeChanger: true }}
                />
              ),
            },
            {
              key: 'sets',
              label: `Vocabulary Sets (${filteredSets.length})`,
              children: (
                <Table<ReadinessRow>
                  rowKey="key"
                  size="small"
                  loading={loading}
                  columns={columns}
                  dataSource={filteredSets}
                  scroll={{ x: 1050 }}
                  pagination={{ pageSize: 15, showSizeChanger: true }}
                />
              ),
            },
            {
              key: 'wardens',
              label: `Realm Wardens (${filteredWardens.length})`,
              children: (
                <Table<ReadinessRow>
                  rowKey="key"
                  size="small"
                  loading={loading}
                  columns={columns}
                  dataSource={filteredWardens}
                  scroll={{ x: 1050 }}
                  pagination={{ pageSize: 15, showSizeChanger: true }}
                />
              ),
            },
            {
              key: 'words',
              label: `Words TTS & Visual (${filteredWords.length})`,
              children: (
                <Table<ReadinessRow>
                  rowKey="key"
                  size="small"
                  loading={loading}
                  columns={columns}
                  dataSource={filteredWords}
                  scroll={{ x: 1050 }}
                  pagination={{ pageSize: 20, showSizeChanger: true }}
                />
              ),
            },
          ]}
        />
      </Card>
    </Space>
  );
}

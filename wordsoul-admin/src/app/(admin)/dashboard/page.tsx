'use client';

import React, { useEffect, useState } from 'react';
import {
  Alert,
  App,
  Button,
  Card,
  Col,
  Empty,
  Progress,
  Row,
  Spin,
  Table,
  Tag,
} from 'antd';
import { useAuth } from '@/contexts/AuthContext';
import {
  TeamOutlined,
  BookOutlined,
  RiseOutlined,
  UserAddOutlined,
  PlusOutlined,
  BarChartOutlined,
  TrophyOutlined,
  CheckCircleFilled,
  ExclamationCircleFilled,
  ReloadOutlined,
  RocketOutlined,
  ThunderboltOutlined,
} from '@ant-design/icons';
import { useRouter } from 'next/navigation';
import {
  ResponsiveContainer,
  PieChart,
  Pie,
  Cell,
  Legend,
  Tooltip,
} from 'recharts';
import { authApi, endpoints } from '@/services/api';
import {
  STARTER_ACHIEVEMENTS,
  STARTER_GYMS,
  STARTER_ITEMS,
  STARTER_PETS,
  STARTER_QUESTS,
  STARTER_VOCABULARIES,
} from '@/data/starterPack';

// ── Types ────────────────────────────────────────────────────────────────────
interface TopUser {
  userId: number;
  userName: string;
  totalXP: number;
  totalAP: number;
}

interface MemoryStateStat {
  state: string;
  count: number;
}

interface DashboardStats {
  totalUsers: number;
  activeUsersToday: number;
  totalVocabularySets: number;
  totalLearningSessions: number;
  newUsersThisWeek: number;
  topXpUsers: TopUser[];
  memoryStateStats?: MemoryStateStat[];
}

interface RarityCount {
  rarity: string;
  total: number;
  active: number;
}

interface SetupReadiness {
  hasSuperAdmin: boolean;
  hasActiveCombatRuleset: boolean;
  activeCombatRulesetVersion?: string | null;
  totalPets: number;
  activePets: number;
  starterEligiblePets: number;
  petsByRarity: RarityCount[];
  totalItems: number;
  activeVocabularies: number;
  totalVocabularySets: number;
  publicActiveVocabularySets: number;
  activeDailyQuests: number;
  totalAchievements: number;
  totalGyms: number;
  activeGyms: number;
  gymsReadyWithThreePets: number;
  isReadyForGameplay: boolean;
  blockers: string[];
}

const PIE_COLORS = ['#6366F1', '#818CF8', '#A5B4FC', '#10B981', '#F59E0B', '#EF4444'];

const cardStyle = {
  background: 'var(--bg-surface)',
  border: '1px solid var(--border)',
  borderRadius: 8,
};

function CustomTooltip({
  active,
  payload,
  label,
}: {
  active?: boolean;
  payload?: Array<{ dataKey: string; name: string; value: number; color: string }>;
  label?: string;
}) {
  if (!active || !payload?.length) return null;
  return (
    <div
      style={{
        background: 'var(--bg-surface)',
        border: '1px solid var(--border)',
        borderRadius: 6,
        padding: '8px 12px',
        fontSize: 12,
        color: 'var(--text-primary)',
        boxShadow: 'var(--shadow-md)',
      }}
    >
      {label && <div style={{ color: 'var(--text-muted)', marginBottom: 4 }}>{label}</div>}
      {payload.map(p => (
        <div key={p.dataKey} style={{ color: p.color, fontWeight: 600 }}>
          {p.name}: {p.value.toLocaleString()}
        </div>
      ))}
    </div>
  );
}

const RECOMMENDED_RARITIES: Record<string, number> = {
  Common: 10,
  Uncommon: 5,
  Rare: 3,
  Epic: 2,
  Legendary: 1,
};

export default function DashboardPage() {
  const { user } = useAuth();
  const router = useRouter();
  const { message } = App.useApp();
  const [stats, setStats] = useState<DashboardStats | null>(null);
  const [readiness, setReadiness] = useState<SetupReadiness | null>(null);
  const [loading, setLoading] = useState(true);
  const [bootstrapping, setBootstrapping] = useState(false);
  const [importingStarter, setImportingStarter] = useState(false);

  const loadData = async () => {
    setLoading(true);
    try {
      const [statsRes, readinessRes] = await Promise.allSettled([
        authApi.get<DashboardStats>(endpoints.dashboard),
        authApi.get<SetupReadiness>(endpoints.setupReadiness),
      ]);
      if (statsRes.status === 'fulfilled') setStats(statsRes.value.data);
      if (readinessRes.status === 'fulfilled') setReadiness(readinessRes.value.data);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    let active = true;
    Promise.allSettled([
      authApi.get<DashboardStats>(endpoints.dashboard),
      authApi.get<SetupReadiness>(endpoints.setupReadiness),
    ]).then(([statsRes, readinessRes]) => {
      if (!active) return;
      if (statsRes.status === 'fulfilled') setStats(statsRes.value.data);
      if (readinessRes.status === 'fulfilled') setReadiness(readinessRes.value.data);
    }).finally(() => {
      if (active) setLoading(false);
    });
    return () => { active = false; };
  }, []);

  const handleRunBootstrap = async () => {
    setBootstrapping(true);
    try {
      await authApi.post(endpoints.adminBootstrap);
      message.success('Bootstrap check executed.');
      await loadData();
    } catch {
      message.error('Bootstrap execution failed.');
    } finally {
      setBootstrapping(false);
    }
  };

  const handleImportStarterPack = async () => {
    setImportingStarter(true);
    try {
      // 1. Items (skip existing names)
      await authApi.post(endpoints.itemsBulk, { items: STARTER_ITEMS, skipExistingNames: true, dryRun: false });

      // 2. Pets (21 pets across all 5 rarities + evolution chains, only if catalog empty)
      if (!readiness || readiness.totalPets === 0) {
        await authApi.post(endpoints.petsBulkImport, { pets: STARTER_PETS, dryRun: false });
      }

      // 3. Vocabulary Set + 12 starter words attached
      const existingSetsRes = await authApi.get<Array<{ id: number; title: string }>>(endpoints.vocabularySets, {
        params: { pageNumber: 1, pageSize: 50 },
      });
      const existingSets = Array.isArray(existingSetsRes.data) ? existingSetsRes.data : [];
      let starterSetId = existingSets[0]?.id;
      if (!starterSetId) {
        const fd = new FormData();
        fd.append('title', 'Starter Everyday English');
        fd.append('theme', 'DailyLife');
        fd.append('difficultyLevel', 'Easy');
        fd.append('description', 'Essential starter vocabulary words and companion rewards.');
        fd.append('isPublic', 'true');
        fd.append('isActive', 'true');
        fd.append('rewardAssignmentMode', 'AutoAvailable');
        const createdSet = await authApi.post<{ id: number }>(endpoints.vocabularySets, fd, {
          headers: { 'Content-Type': 'multipart/form-data' },
        });
        starterSetId = createdSet.data.id;
      }

      await authApi.post(endpoints.vocabulariesBulk, {
        items: STARTER_VOCABULARIES,
        duplicateStrategy: 'Skip',
        attachToSetId: starterSetId,
        dryRun: false,
      });

      // 4. Daily Quests & Achievements (when empty)
      if (!readiness || readiness.activeDailyQuests === 0) {
        await authApi.post(endpoints.adminQuestsBulk, { quests: STARTER_QUESTS, dryRun: false });
      }
      if (!readiness || readiness.totalAchievements === 0) {
        await authApi.post(endpoints.adminAchievementsBulk, { achievements: STARTER_ACHIEVEMENTS, dryRun: false });
      }

      // 5. Gyms (2 gyms with 3 boss pets referencing STARTER_PETS)
      if (!readiness || readiness.totalGyms === 0) {
        await authApi.post(endpoints.adminGymsBulk, { gyms: STARTER_GYMS, dryRun: false });
      }

      message.success('Starter gameplay pack imported cleanly!');
      await loadData();
    } catch {
      message.error('Starter pack import encountered an error. Check individual pages for details.');
    } finally {
      setImportingStarter(false);
    }
  };

  const memoryStateData = (stats?.memoryStateStats ?? [])
    .filter(m => m.count > 0)
    .map(m => ({ name: m.state, value: m.count }));

  const kpiCards = [
    {
      icon: <TeamOutlined style={{ color: 'var(--accent)' }} />,
      label: 'Total Registered Users',
      value: stats ? stats.totalUsers.toLocaleString() : '—',
      meta: stats ? `+${stats.newUsersThisWeek} this week` : 'Loading...',
      metaColor: 'var(--success)',
    },
    {
      icon: <RiseOutlined style={{ color: 'var(--accent)' }} />,
      label: 'Active Users Today',
      value: stats ? stats.activeUsersToday.toLocaleString() : '—',
      meta: 'Unique users with sessions',
      metaColor: 'var(--text-muted)',
    },
    {
      icon: <BookOutlined style={{ color: 'var(--accent)' }} />,
      label: 'Vocabulary Sets',
      value: stats ? stats.totalVocabularySets.toLocaleString() : '—',
      meta: readiness ? `${readiness.publicActiveVocabularySets} public & active` : 'Total in DB',
      metaColor: 'var(--text-muted)',
    },
    {
      icon: <BarChartOutlined style={{ color: 'var(--accent)' }} />,
      label: 'Total Learning Sessions',
      value: stats ? stats.totalLearningSessions.toLocaleString() : '—',
      meta: 'All time',
      metaColor: 'var(--text-muted)',
    },
  ];

  const topUsersColumns = [
    {
      title: 'Rank',
      render: (_: unknown, __: TopUser, idx: number) => (
        <span
          style={{
            fontWeight: 600,
            color: idx === 0 ? '#F59E0B' : idx === 1 ? '#9CA3AF' : idx === 2 ? '#B45309' : 'var(--text-muted)',
          }}
        >
          #{idx + 1}
        </span>
      ),
      width: 52,
    },
    {
      title: 'User',
      dataIndex: 'userName',
      render: (name: string) => <span style={{ fontWeight: 500 }}>{name}</span>,
    },
    {
      title: 'XP',
      dataIndex: 'totalXP',
      render: (v: number) => <Tag color="blue">{v.toLocaleString()}</Tag>,
    },
    {
      title: 'AP',
      dataIndex: 'totalAP',
      render: (v: number) => <Tag color="gold">{v.toLocaleString()}</Tag>,
    },
  ];

  const checklistItems = readiness
    ? [
        {
          label: `Combat Ruleset (${readiness.activeCombatRulesetVersion ?? 'None'})`,
          ok: readiness.hasActiveCombatRuleset,
          href: '/combat-rulesets',
          action: 'Rulesets',
        },
        {
          label: `Pets Catalog (${readiness.activePets} active, ${readiness.starterEligiblePets} starter-eligible)`,
          ok: readiness.activePets > 0,
          href: '/pets',
          action: 'Manage Pets',
        },
        {
          label: `Vocabulary Sets (${readiness.publicActiveVocabularySets} public / ${readiness.totalVocabularySets} total)`,
          ok: readiness.publicActiveVocabularySets > 0 && readiness.activeVocabularies > 0,
          href: '/vocabularies',
          action: 'Manage Sets',
        },
        {
          label: `Words (${readiness.activeVocabularies} active)`,
          ok: readiness.activeVocabularies > 0,
          href: '/words',
          action: 'Import Words',
        },
        {
          label: `Items (${readiness.totalItems})`,
          ok: readiness.totalItems > 0,
          href: '/items',
          action: 'Manage Items',
        },
        {
          label: `Daily Quests & Achievements (${readiness.activeDailyQuests} quests / ${readiness.totalAchievements} achievements)`,
          ok: readiness.activeDailyQuests > 0 || readiness.totalAchievements > 0,
          href: '/quests',
          action: 'Manage Quests',
        },
        {
          label: `Gyms (${readiness.activeGyms} active / ${readiness.gymsReadyWithThreePets} with 3/3 pets)`,
          ok: readiness.activeGyms > 0 && readiness.gymsReadyWithThreePets > 0,
          href: '/gyms',
          action: 'Manage Gyms',
        },
      ]
    : [];

  const readyCount = checklistItems.filter(c => c.ok).length;
  const readyPct = checklistItems.length > 0 ? Math.round((readyCount / checklistItems.length) * 100) : 0;

  return (
    <div>
      {/* Page header */}
      <div className="page-header">
        <div>
          <h1 className="page-title">Overview</h1>
          <p className="page-subtitle">
            Welcome back, {user?.name}. Here&apos;s what&apos;s happening on the platform today.
          </p>
        </div>
        <div style={{ display: 'flex', gap: 8 }}>
          <Button size="small" icon={<ReloadOutlined />} onClick={loadData} loading={loading}>
            Refresh
          </Button>
          <Button size="small" icon={<UserAddOutlined />} onClick={() => router.push('/users')}>
            Manage Users
          </Button>
          <Button type="primary" size="small" icon={<PlusOutlined />} onClick={() => router.push('/vocabularies')}>
            New Vocabulary Set
          </Button>
        </div>
      </div>

      {/* ── Clean-Deploy Setup Readiness ───────────────────────────────────── */}
      {readiness && (
        <Card
          styles={{
            body: { padding: '14px 18px' },
            header: { borderBottom: '1px solid var(--border)', padding: '10px 18px' },
          }}
          style={{ ...cardStyle, marginBottom: 16 }}
          variant="borderless"
          title={
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
              <span style={{ fontSize: 13, fontWeight: 600, color: 'var(--text-primary)' }}>
                Clean-Deploy Setup Readiness
              </span>
              <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                <Tag color={readiness.isReadyForGameplay ? 'green' : 'orange'}>
                  {readiness.isReadyForGameplay ? 'Ready for Gameplay' : `${readyCount}/${checklistItems.length} Core Checks`}
                </Tag>
                {!readiness.isReadyForGameplay && (
                  <Button
                    type="primary"
                    size="small"
                    icon={<RocketOutlined />}
                    loading={importingStarter}
                    onClick={handleImportStarterPack}
                  >
                    Import Starter Pack
                  </Button>
                )}
                {user?.role === 'SuperAdmin' && (
                  <Button
                    size="small"
                    icon={<ThunderboltOutlined />}
                    loading={bootstrapping}
                    onClick={handleRunBootstrap}
                  >
                    Re-run Bootstrap
                  </Button>
                )}
              </div>
            </div>
          }
        >
          <Progress percent={readyPct} size="small" status={readiness.isReadyForGameplay ? 'success' : 'active'} style={{ marginBottom: 12 }} />

          {readiness.blockers.length > 0 && (
            <Alert
              type="warning"
              showIcon
              style={{ marginBottom: 12 }}
              message="Action Needed Before Player Gameplay"
              description={
                <ul style={{ margin: '4px 0 0 18px', padding: 0 }}>
                  {readiness.blockers.map((b, i) => (
                    <li key={i} style={{ fontSize: 12 }}>{b}</li>
                  ))}
                </ul>
              }
            />
          )}

          <Row gutter={[12, 8]}>
            {checklistItems.map(item => (
              <Col xs={24} md={12} key={item.label}>
                <div
                  style={{
                    display: 'flex',
                    justifyContent: 'space-between',
                    alignItems: 'center',
                    padding: '6px 10px',
                    borderRadius: 6,
                    border: '1px solid var(--border)',
                    background: 'var(--bg-muted)',
                  }}
                >
                  <span style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 12 }}>
                    {item.ok ? (
                      <CheckCircleFilled style={{ color: 'var(--success)' }} />
                    ) : (
                      <ExclamationCircleFilled style={{ color: '#F59E0B' }} />
                    )}
                    {item.label}
                  </span>
                  <Button type="link" size="small" onClick={() => router.push(item.href)}>
                    {item.action}
                  </Button>
                </div>
              </Col>
            ))}
          </Row>

          {readiness.petsByRarity.length > 0 && (
            <div style={{ marginTop: 10, display: 'flex', flexWrap: 'wrap', gap: 6, alignItems: 'center' }}>
              <span style={{ fontSize: 11, color: 'var(--text-muted)' }}>Pet Rarity Mix (Active / 21-set target):</span>
              {readiness.petsByRarity.map(r => {
                const target = RECOMMENDED_RARITIES[r.rarity] ?? 0;
                return (
                  <Tag key={r.rarity} color={target > 0 && r.active >= target ? 'green' : 'default'}>
                    {r.rarity}: {r.active}{target > 0 ? `/${target}` : ''}
                  </Tag>
                );
              })}
            </div>
          )}
        </Card>
      )}

      {/* ── KPI Strip ──────────────────────────────────────────────────────── */}
      <Row gutter={[12, 12]} style={{ marginBottom: 16 }}>
        {kpiCards.map(card => (
          <Col xs={24} sm={12} lg={6} key={card.label}>
            <div className="stat-card">
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', marginBottom: 10 }}>
                <span style={{ fontSize: 11, fontWeight: 600, color: 'var(--text-muted)', textTransform: 'uppercase', letterSpacing: '0.05em' }}>
                  {card.label}
                </span>
                <span style={{ fontSize: 16 }}>{card.icon}</span>
              </div>
              {loading ? (
                <Spin size="small" />
              ) : (
                <>
                  <div className="stat-value">{card.value}</div>
                  <div className="stat-meta" style={{ color: card.metaColor }}>{card.meta}</div>
                </>
              )}
            </div>
          </Col>
        ))}
      </Row>

      {/* ── Charts + Leaderboard ────────────────────────────────────────────── */}
      <Row gutter={[12, 12]}>
        {/* SM-2 Memory States Pie */}
        <Col xs={24} lg={14}>
          <Card
            styles={{ body: { padding: '16px 20px' }, header: { borderBottom: '1px solid var(--border)', padding: '12px 20px' } }}
            style={cardStyle}
            title={<span style={{ fontSize: 13, fontWeight: 600, color: 'var(--text-primary)' }}>Global Memory States (SM-2 Live Data)</span>}
            variant="borderless"
          >
            {memoryStateData.length === 0 ? (
              <div style={{ height: 220, display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
                <Empty description="No player SRS progress recorded yet" />
              </div>
            ) : (
              <ResponsiveContainer width="100%" height={220}>
                <PieChart>
                  <Pie
                    data={memoryStateData}
                    cx="45%"
                    cy="50%"
                    innerRadius={50}
                    outerRadius={80}
                    paddingAngle={2}
                    dataKey="value"
                  >
                    {memoryStateData.map((_, idx) => (
                      <Cell key={idx} fill={PIE_COLORS[idx % PIE_COLORS.length]} />
                    ))}
                  </Pie>
                  <Legend
                    iconType="circle"
                    iconSize={8}
                    formatter={val => (
                      <span style={{ fontSize: 11, color: 'var(--text-secondary)' }}>{val}</span>
                    )}
                  />
                  <Tooltip content={<CustomTooltip />} />
                </PieChart>
              </ResponsiveContainer>
            )}
          </Card>
        </Col>

        {/* Top XP Leaderboard */}
        <Col xs={24} lg={10}>
          <Card
            styles={{ body: { padding: 0 }, header: { borderBottom: '1px solid var(--border)', padding: '12px 20px' } }}
            style={cardStyle}
            title={
              <span style={{ fontSize: 13, fontWeight: 600, color: 'var(--text-primary)', display: 'flex', alignItems: 'center', gap: 6 }}>
                <TrophyOutlined style={{ color: '#F59E0B' }} /> Top XP Players
              </span>
            }
            variant="borderless"
          >
            <Table
              dataSource={stats?.topXpUsers ?? []}
              columns={topUsersColumns}
              rowKey="userId"
              pagination={false}
              loading={loading}
              size="small"
              style={{ background: 'transparent' }}
            />
          </Card>
        </Col>
      </Row>
    </div>
  );
}

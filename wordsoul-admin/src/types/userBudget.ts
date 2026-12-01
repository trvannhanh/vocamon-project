export type UserUsageCapability =
  | 'AiLanguageCoach'
  | 'AiVocabulary'
  | 'Pronunciation'
  | 'Tts'
  | 'AiImage'
  | 'AiMusic';

export type UserUsageEntryStatus = 'Reserved' | 'Succeeded' | 'Released' | 'Blocked';

export interface UserUsageCapabilitySnapshot {
  capability: UserUsageCapability;
  dailyLimit: number;
  dailyUsed: number;
  dailyRemaining: number;
  monthlyRequests: number;
  monthlyCacheHits: number;
  monthlyUnits: number;
  monthlyUsedMicroUsd: number;
  monthlyBlockedCount: number;
}

export interface UserBudgetSnapshot {
  userId: number;
  periodMonth: string;
  tierCode: string;
  effectiveMonthlyBudgetMicroUsd: number;
  monthlyUsedMicroUsd: number;
  utilizationPercent: number;
  isAiBlocked: boolean;
  blockedReason?: string | null;
  blockedUntilUtc?: string | null;
  monthlyBudgetMicroUsdOverride?: number | null;
  dailyAiCoachLimitOverride?: number | null;
  dailyPronunciationLimitOverride?: number | null;
  dailyAiVocabLimitOverride?: number | null;
  resetAtUtc: string;
  capabilities: UserUsageCapabilitySnapshot[];
}

export interface UserBudgetCapabilityAggregate {
  capability: UserUsageCapability;
  requestCount: number;
  cacheHitCount: number;
  totalUnits: number;
  usedMicroUsd: number;
  blockedCount: number;
}

export interface UserBudgetTierAggregate {
  tierCode: string;
  userCount: number;
  usedMicroUsd: number;
}

export interface TopUserBudgetUsage {
  userId: number;
  username?: string | null;
  email: string;
  tierCode: string;
  effectiveMonthlyBudgetMicroUsd: number;
  monthlyUsedMicroUsd: number;
  utilizationPercent: number;
  isAiBlocked: boolean;
}

export interface UserBudgetOverview {
  periodMonth: string;
  systemMonthlyBudgetMicroUsd: number;
  totalUsersMonthlyUsedMicroUsd: number;
  totalRequests: number;
  totalCacheHits: number;
  totalBlockedRequests: number;
  warningUsersCount: number;
  blockedUsersCount: number;
  byCapability: UserBudgetCapabilityAggregate[];
  byTier: UserBudgetTierAggregate[];
  topUsers: TopUserBudgetUsage[];
}

export interface UserBudgetListItem {
  userId: number;
  username?: string | null;
  email: string;
  role: string;
  tierCode: string;
  effectiveMonthlyBudgetMicroUsd: number;
  monthlyUsedMicroUsd: number;
  utilizationPercent: number;
  totalRequests: number;
  blockedCount: number;
  isAiBlocked: boolean;
  blockedUntilUtc?: string | null;
}

export interface PagedUserBudgetList {
  totalCount: number;
  page: number;
  pageSize: number;
  items: UserBudgetListItem[];
}

export interface UserUsageLedgerItem {
  id: string;
  periodMonth: string;
  usageDateUtc: string;
  capability: UserUsageCapability;
  operationId: string;
  providerCode: string;
  modelVersion: string;
  units: number;
  reservedMicroUsd: number;
  finalMicroUsd: number;
  cacheHit: boolean;
  status: UserUsageEntryStatus;
  createdAtUtc: string;
  completedAtUtc?: string | null;
}

export interface UserBudgetDetail {
  snapshot: UserBudgetSnapshot;
  username?: string | null;
  email: string;
  totalLedgerCount: number;
  page: number;
  pageSize: number;
  ledgerEntries: UserUsageLedgerItem[];
}

export interface UserBudgetTierConfig {
  tierCode: string;
  monthlyBudgetMicroUsd: number;
  dailyAiCoachLimit: number;
  dailyPronunciationLimit: number;
  dailyAiVocabLimit: number;
  dailyAiMediaLimit: number;
}

export const TIER_COLORS: Record<string, string> = {
  Free: 'default',
  ProLearner: 'blue',
  BetaTester: 'purple',
  Internal: 'gold',
  Suspended: 'red',
};

export const CAPABILITY_LABELS: Record<UserUsageCapability, string> = {
  AiLanguageCoach: 'AI Coach',
  AiVocabulary: 'AI Vocab',
  Pronunciation: 'Pronunciation',
  Tts: 'TTS Audio',
  AiImage: 'AI Image',
  AiMusic: 'AI Music',
};

export const STATUS_COLORS: Record<UserUsageEntryStatus, string> = {
  Reserved: 'processing',
  Succeeded: 'success',
  Released: 'default',
  Blocked: 'error',
};

export function microUsdToUsd(microUsd: number): number {
  return Number((microUsd / 1_000_000).toFixed(4));
}

export function usdToMicroUsd(usd: number): number {
  return Math.max(0, Math.round(usd * 1_000_000));
}

import axios, { AxiosError } from 'axios';

// Get base URL from env, default to local backend
export const BASE_URL = process.env.NEXT_PUBLIC_API_URL || 'https://localhost:63982/api';

export const endpoints = {
  // Auth
  login: '/auth/login',
  refreshToken: '/auth/refresh-token',

  // Dashboard & Analytics
  dashboard: '/admin/dashboard',
  setupReadiness: '/admin/setup-readiness',
  adminBootstrap: '/admin/bootstrap',

  // System Configuration & Rulesets (SuperAdmin)
  systemConfig: '/admin/configurations',
  systemHealth: '/admin/health',
  combatRulesets: '/admin/combat-rulesets',
  activateCombatRuleset: (version: string) => `/admin/combat-rulesets/${encodeURIComponent(version)}/activate`,
  emergencyDisableCombatRulesets: '/admin/combat-rulesets/emergency-disable',

  // Users
  users: '/users',
  usersBulk: '/users/bulk',
  userDetail: (id: number) => `/users/${id}`,
  userStatus: (id: number) => `/users/${id}/status`,
  userActivities: (id: number) => `/users/${id}/activities`,

  // PvP
  pvpLeaderboard: '/admin/pvp/leaderboard',

  // Items
  items: '/items',
  itemsBulk: '/items/bulk',
  itemDetail: (id: number) => `/items/${id}`,

  // Vocabulary Sets
  vocabularySets: '/vocabulary-sets',
  vocabularySetDetail: (id: number) => `/vocabulary-sets/${id}/details`,
  vocabularySetUpdate: (id: number) => `/vocabulary-sets/${id}`,
  vocabularySetDelete: (id: number) => `/vocabulary-sets/${id}`,
  vocabularySetAttachWord: (setId: number, vocabId: number) => `/vocabulary-sets/${setId}/vocabularies/${vocabId}`,
  vocabularySetRemoveWord: (setId: number, vocabId: number) => `/vocabulary-sets/${setId}/vocabularies/${vocabId}`,
  vocabularySetBatchWords: (setId: number) => `/vocabulary-sets/${setId}/vocabularies/batch`,
  vocabularySetAddWordInSet: (setId: number) => `/vocabulary-sets/${setId}/vocabularies`,
  vocabularySetRewardPets: (id: number) => `/vocabulary-sets/${id}/reward-pets`,
  vocabularySetRewardPet: (setId: number, petId: number) => `/vocabulary-sets/${setId}/reward-pets/${petId}`,
  aiPreview: '/vocabulary-sets/ai-preview',
  aiCreate: '/vocabulary-sets/ai-create',
  vocabularies: '/vocabularies',
  vocabulariesBulk: '/vocabularies/bulk',
  vocabularyLifecycleImpact: (id: number) => `/admin/vocabularies/lifecycle/${id}/impact`,
  vocabularyLifecycleDeprecate: (id: number) => `/admin/vocabularies/lifecycle/${id}/deprecate`,
  vocabularyLifecycleMerge: (id: number) => `/admin/vocabularies/lifecycle/${id}/merge`,
  vocabularyLifecycleRestore: (id: number) => `/admin/vocabularies/lifecycle/${id}/restore`,
  aiContentPending: '/admin/ai-content/pending',
  aiContentMetrics: '/admin/ai-content/metrics',
  aiContentItem: (id: string) => `/admin/ai-content/${id}`,
  aiContentApprove: (id: string) => `/admin/ai-content/${id}/approve`,
  aiContentReject: (id: string) => `/admin/ai-content/${id}/reject`,
  aiContentRefresh: (id: string) => `/admin/ai-content/${id}/refresh`,
  aiContentCollaboration: (id: string) => `/admin/ai-content/${id}/collaboration`,
  aiContentAcquireLease: (id: string) => `/admin/ai-content/${id}/collaboration/acquire`,
  aiContentHeartbeatLease: (id: string) => `/admin/ai-content/${id}/collaboration/heartbeat`,
  aiContentReleaseLease: (id: string) => `/admin/ai-content/${id}/collaboration/release`,
  aiContentForceReleaseLease: (id: string) => `/admin/ai-content/${id}/collaboration/force-release`,

  // AI Pro Studio (Gemini 4 Neon, Nano Banana 2.1, Lyria 3.5)
  aiStudioGenerateImage: '/admin/ai-studio/images/generate',
  aiStudioGenerateMusic: '/admin/ai-studio/music/generate',
  aiStudioEvaluateSentence: '/admin/ai-studio/coach/evaluate-sentence',
  aiStudioExplainConfusion: '/admin/ai-studio/coach/explain-confusion',

  // User Budget & Usage Governance
  userBudgetsOverview: '/admin/user-budgets/overview',
  userBudgetsUsers: '/admin/user-budgets/users',
  userBudgetDetail: (userId: number) => `/admin/user-budgets/users/${userId}`,
  userBudgetPolicy: (userId: number) => `/admin/user-budgets/users/${userId}/policy`,
  userBudgetGrantBonus: (userId: number) => `/admin/user-budgets/users/${userId}/grant-bonus`,
  userBudgetTiers: '/admin/user-budgets/tiers',

  // Quests & Achievements
  adminQuests: '/admin/quests-achievements/quests',
  adminQuestsBulk: '/admin/quests-achievements/quests/bulk',
  adminAchievements: '/admin/quests-achievements/achievements',
  adminAchievementsBulk: '/admin/quests-achievements/achievements/bulk',
  adminAchievementsInitializeUsers: '/admin/quests-achievements/achievements/initialize-users',

  // Gyms
  adminGyms: '/admin/gyms',
  adminGymsBulk: '/admin/gyms/bulk',
  adminGymDetail: (id: number) => `/admin/gyms/${id}`,
  adminGymPets: (id: number) => `/admin/gyms/${id}/pets`,

  // Maintenance
  redisFlush: '/admin/maintenance/redis-flush',
  dbCleanup: '/admin/maintenance/db-cleanup',

  // User Groups
  adminGroups: '/admin/groups',
  adminGroupDetail: (id: number) => `/admin/groups/${id}`,
  adminGroupMembers: (id: number) => `/admin/groups/${id}/members`,
  adminGroupMembersBulk: (id: number) => `/admin/groups/${id}/members/bulk`,
  adminGroupMember: (groupId: number, userId: number) => `/admin/groups/${groupId}/members/${userId}`,

  // Settings — Logs
  adminLogs: '/admin/logs',
  systemLogs: '/admin/system-logs',

  // Pets
  pets: '/pets',
  adminPets: '/pets/admin',
  petsBulkImport: '/pets/bulk-import',
  petsCatalogOrder: '/pets/catalog/order',
  petDetail: (id: number) => `/pets/${id}`,
  petAssets: (id: number) => `/pets/${id}/assets`,
  petAssetSlot: (id: number, slot: 'Base' | 'Avatar' | 'IdleSprite') => `/pets/${id}/assets/${slot}`,

  // User Balance Adjustment (SuperAdmin)
  userBalance: (id: number) => `/admin/users/${id}/balance`,
  userLearningProgress: (id: number) => `/admin/users/${id}/learning-progress`,
  userReviewHistory: (id: number) => `/admin/users/${id}/review-history`,
  adminBattles: '/admin/battles',
  adminBattleReplay: (id: number) => `/admin/battles/${id}`,
  adminBattleAbandon: (id: number) => `/admin/battles/${id}/abandon`,
  sessionAnalytics: '/admin/analytics/sessions',

  // Notification Broadcast (SuperAdmin)
  notificationBroadcast: '/admin/notifications/broadcast',
};

const ACCESS_TOKEN_KEY = 'adminAccessToken';
const REFRESH_TOKEN_KEY = 'adminRefreshToken';

// Next.js client-side cookie helper
const getCookie = (name: string) => {
  if (typeof document === 'undefined') return null;
  const value = `; ${document.cookie}`;
  const parts = value.split(`; ${name}=`);
  if (parts.length === 2) return parts.pop()?.split(';').shift() || null;
  return null;
};

export const getAdminAccessToken = () => getCookie(ACCESS_TOKEN_KEY);

const setCookie = (name: string, value: string, days = 7) => {
  if (typeof document === 'undefined') return;
  const expires = new Date();
  expires.setTime(expires.getTime() + days * 24 * 60 * 60 * 1000);
  document.cookie = `${name}=${value};expires=${expires.toUTCString()};path=/`;
};

const clearCookies = () => {
  if (typeof document === 'undefined') return;
  document.cookie = `${ACCESS_TOKEN_KEY}=;expires=Thu, 01 Jan 1970 00:00:00 GMT;path=/`;
  document.cookie = `${REFRESH_TOKEN_KEY}=;expires=Thu, 01 Jan 1970 00:00:00 GMT;path=/`;
};

export const api = axios.create({
  baseURL: BASE_URL,
  withCredentials: false,
});

export const authApi = axios.create({
  baseURL: BASE_URL,
  withCredentials: true,
});

authApi.interceptors.request.use(
  (config) => {
    const accessToken = getCookie(ACCESS_TOKEN_KEY);
    if (accessToken) {
      config.headers.Authorization = `Bearer ${accessToken}`;
    }
    return config;
  },
  (error) => Promise.reject(error)
);

authApi.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const originalRequest = error.config as typeof error.config & { _retry?: boolean };

    if (error.response?.status === 401 && originalRequest && !originalRequest._retry) {
      originalRequest._retry = true;

      try {
        const refreshToken = getCookie(REFRESH_TOKEN_KEY);
        if (!refreshToken) {
          clearCookies();
          if (typeof window !== 'undefined') window.location.href = '/login';
          return Promise.reject(error);
        }

        const response = await api.post(endpoints.refreshToken, { refreshToken });
        const { accessToken, refreshToken: newRefreshToken } = response.data as {
          accessToken: string;
          refreshToken: string;
        };

        setCookie(ACCESS_TOKEN_KEY, accessToken);
        if (newRefreshToken) setCookie(REFRESH_TOKEN_KEY, newRefreshToken);

        if (originalRequest.headers) {
          originalRequest.headers.Authorization = `Bearer ${accessToken}`;
        }

        return authApi(originalRequest);
      } catch (refreshError) {
        clearCookies();
        if (typeof window !== 'undefined') window.location.href = '/login';
        return Promise.reject(refreshError);
      }
    }

    return Promise.reject(error);
  }
);

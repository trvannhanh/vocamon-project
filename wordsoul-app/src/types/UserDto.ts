export interface LoginDto {
  username: string;
  password: string;
}

export interface RegisterDto {
  username: string;
  email: string;
  password: string;
}

export interface RefreshTokenRequestDto {
  id: number;
  refreshToken: string;
}

export interface TokenResponseDto {
  accessToken: string;
  refreshToken: string;
}


export interface UserDto {
  id: number;
  username: string;
  email: string;
  role: string;
  createdAt: string;
  isActive: boolean;
  level: number;
  totalXP: number;
  totalAP: number;
  hintBalance?: number;
  streakDays: number;
  isStreakAtRiskToday?: boolean;
  streakFreezeCount?: number;
  maxStreakFreezes?: number;
  growthMaterialBalance?: number;
  streakFreezeCostGrowthMaterial?: number;
  wasStreakProtectedYesterday?: boolean;
  avatarUrl?: string;
  petCount?: number;
  petActiveId?: number;
  listeningMutedUntilUtc?: string | null;
  speakingMutedUntilUtc?: string | null;
}

export interface LevelStatDto {
  level: number;
  count: number;
}

export interface SrsMemoryStateStatDto {
  state: string;
  count: number;
}

export interface DailyActivityDto {
  dateLabel: string;
  count: number;
}

export interface UserProgressDto {
  reviewWordCount: number;
  nextReviewTime: string | null;
  vocabularyStats: LevelStatDto[];
  struggleWords?: StruggleWordDto[];
  themePreferences?: ThemePreferenceDto[];
  recommendedSets?: RecommendedSetDto[];
  memoryStateStats: SrsMemoryStateStatDto[];
  retentionRate: number;
  averageEstimatedRetrievability?: number;
  averageRecallSpeed: number;
  weeklyActivities: DailyActivityDto[];
}

export interface VocabularyDueDto {
  vocabularyId: number;
  word?: string | null;
  meaning?: string | null;
  memoryState?: string | null;
  nextReviewDate: string;
  repetition: number;
  retentionScore: number;
  estimatedRetrievability?: number | null;
  daysOverdue: number;
}

export interface PurchaseStreakFreezeResultDto {
  streakFreezeCount: number;
  maxStreakFreezes: number;
  growthMaterialBalance: number;
  costGrowthMaterial: number;
}

export interface StruggleWordDto {
  vocabularyId: number;
  word: string;
  meaning: string;
  wrongCount: number;
}

export interface ThemePreferenceDto {
  theme: string;
  completedSessionsCount: number;
}

export interface RecommendedSetDto {
  id: number;
  title: string;
  theme: string;
  imageUrl?: string;
  description?: string;
  difficultyLevel: string;
}

export interface ActivityLogDto {
  id: number;
  userId: number;
  username: string;
  action: string;
  details: string;
  timestamp: Date;
}

export interface AssignRoleDto {
  roleName: string;
}

export interface UserVocabularySetDto {
  vocabularySetId: number;
  totalCompletedSession: number;
  isCompleted: boolean;
  createdAt: string;
  isActive: boolean;
}

export interface LeaderBoardDto {
  userId: number;
  userName: string;
  totalXP: number;
  totalAP: number;
}
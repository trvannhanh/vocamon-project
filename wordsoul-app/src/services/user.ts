
import type {
  ActivityLogDto,
  LeaderBoardDto,
  PurchaseStreakFreezeResultDto,
  UserDto,
  UserProgressDto,
  UserVocabularySetDto,
  VocabularyDueDto,
} from "../types/UserDto";
import api, { authApi, endpoints } from "./api";

export const getUserProgress= async (): Promise<UserProgressDto> => {
  const res = await authApi.get<UserProgressDto>(endpoints.userProgress);
  return res.data;
};

export const getAllUsers = async (): Promise<UserDto[]> => {
  const response = await authApi.get<UserDto[]>(endpoints.users);
  return response.data;
};

export const getUserById = async (userId: number): Promise<UserDto> => {
  const response = await authApi.get<UserDto>(endpoints.user(userId));
  return response.data;
};

export const getCurrentUser = async (): Promise<UserDto> => {
  const response = await authApi.get<UserDto>(endpoints.currentUser);
  return response.data;
};

export const updateUser = async (userId: number, userDto: UserDto): Promise<void> => {
  await authApi.put(endpoints.user(userId), userDto);
};

export const assignRoleToUser = async (userId: number, roleName: string): Promise<void> => {
  await authApi.patch(endpoints.userRole(userId), roleName);
};

export const removeRoleFromUser = async (userId: number, roleName: string): Promise<void> => {
  await authApi.delete(endpoints.userRole(userId) + `/${roleName}`);
};

export const getUserActivities = async (userId: number, pageNumber = 1, pageSize = 10): Promise<ActivityLogDto[]> => {
  const response = await authApi.get<ActivityLogDto[]>(endpoints.userActivities(userId), {
    params: { pageNumber, pageSize },
  });
  return response.data;
};

export const getAllActivities = async (action?: string, fromDate?: string, pageNumber = 1, pageSize = 10): Promise<ActivityLogDto[]> => {
  const response = await authApi.get<ActivityLogDto[]>(endpoints.AllUserActivities, {
    params: { action, fromDate, pageNumber, pageSize },
  });
  return response.data;
};

export const getUserVocabularySets = async (vocabularySetId: number): Promise<UserVocabularySetDto> => {
  const response = await authApi.get<UserVocabularySetDto>(endpoints.userVocabularySets(vocabularySetId));
  return response.data;
}

export const registerVocabularySet = async (vocabularySetId: number): Promise<UserVocabularySetDto | null> => {
    const response = await authApi.post<UserVocabularySetDto>(endpoints.userVocabularySets(vocabularySetId));
    return response.data;
};

export const getLeaderBoard = async (topXP?: boolean, topAP?:boolean, pageNumber = 1, pageSize = 10): Promise<LeaderBoardDto[]> => {
  const response = await api.get<LeaderBoardDto[]>(endpoints.leaderBoard, {
    params: { topXP, topAP, pageNumber, pageSize },
  });
  return response.data;
};

export const consumeHint = async (): Promise<{ message: string }> => {
  const response = await authApi.post<{ message: string }>(endpoints.consumeHint);
  return response.data;
};

export const getMyDueVocabularies = async (limit = 10): Promise<VocabularyDueDto[]> => {
  const response = await authApi.get<VocabularyDueDto[]>(endpoints.myDueVocabularies, {
    params: { limit },
  });
  return response.data;
};

export const purchaseStreakFreeze = async (): Promise<PurchaseStreakFreezeResultDto> => {
  const response = await authApi.post<PurchaseStreakFreezeResultDto>(endpoints.purchaseStreakFreeze);
  return response.data;
};

export const updateUserProfile = async (userId: number, profileData: { username?: string; avatarUrl?: string }): Promise<UserDto> => {
  const response = await authApi.put<UserDto>(endpoints.user(userId), profileData);
  return response.data;
};

export const uploadUserAvatar = async (file: File): Promise<UserDto> => {
  const formData = new FormData();
  formData.append("file", file);
  const response = await authApi.post<UserDto>(endpoints.uploadAvatar, formData, {
    headers: {
      "Content-Type": "multipart/form-data",
    },
  });
  return response.data;
};
import type {
  AnswerRequestDto,
  AnswerResponseDto,
  CompleteLearningSessionResponseDto,
  CompleteReviewSessionResponseDto,
  ConsumeSessionHintResponseDto,
  LearningSessionDto,
  LearningSessionPreviewDto,
  ListeningModeResponseDto,
  QuizQuestionDto,
  SpeakingModeResponseDto,
  SwapPreviewVocabularyResponseDto,
} from "../types/LearningSessionDto";
import { authApi, endpoints } from "./api";
import { normalizePronunciationAudio } from "./pronunciationAudio";

export const fetchLearningSessionPreview = async (
  vocabSetId: number
): Promise<LearningSessionPreviewDto> => {
  const response = await authApi.get<LearningSessionPreviewDto>(
    endpoints.learningSessionPreview(vocabSetId)
  );
  return response.data;
};

export const swapPreviewVocabulary = async (
  vocabSetId: number,
  excludeVocabularyIds: number[]
): Promise<SwapPreviewVocabularyResponseDto> => {
  const response = await authApi.post<SwapPreviewVocabularyResponseDto>(
    endpoints.learningSessionPreviewSwap(vocabSetId),
    { excludeVocabularyIds }
  );
  return response.data;
};

export const createLearningSession = async (
  id: number,
  vocabularyIds?: number[]
): Promise<LearningSessionDto> => {
  if (vocabularyIds && vocabularyIds.length > 0) {
    const response = await authApi.post<LearningSessionDto>(
      endpoints.learningSessionCustom(id),
      { vocabularyIds }
    );
    return response.data;
  }

  const response = await authApi.post<LearningSessionDto>(
    endpoints.learningSession(id)
  );
  return response.data;
};

export const createReviewSession = async (): Promise<LearningSessionDto> => {
  const response = await authApi.post<LearningSessionDto>(endpoints.reviewSession);
  return response.data;
};

export const fetchQuizOfSession = async (
  id: number
): Promise<QuizQuestionDto[]> => {
  const response = await authApi.get<QuizQuestionDto[]>(endpoints.quizQuestions(id));
  return response.data;
};

export const fetchLearningSessionById = async (
  sessionId: number
): Promise<LearningSessionDto> => {
  const response = await authApi.get<LearningSessionDto>(endpoints.learningSessionDetail(sessionId));
  return response.data;
};

export const setLearningSessionListeningMode = async (
  sessionId: number,
  isMuted: boolean
): Promise<ListeningModeResponseDto> => {
  const response = await authApi.patch<ListeningModeResponseDto>(
    endpoints.listeningMode(sessionId),
    { isMuted }
  );
  return response.data;
};

export const setLearningSessionSpeakingMode = async (
  sessionId: number,
  isMuted: boolean
): Promise<SpeakingModeResponseDto> => {
  const response = await authApi.patch<SpeakingModeResponseDto>(
    endpoints.speakingMode(sessionId),
    { isMuted }
  );
  return response.data;
};

export const consumeSessionHint = async (
  sessionId: number
): Promise<ConsumeSessionHintResponseDto> => {
  const response = await authApi.post<ConsumeSessionHintResponseDto>(
    endpoints.sessionConsumeHint(sessionId)
  );
  return response.data;
};

export const answerQuiz = async (
  sessionId: number,
  req: AnswerRequestDto
): Promise<AnswerResponseDto> => {
  const response = await authApi.post<AnswerResponseDto>(
    endpoints.answerRecord(sessionId),
    req
  );
  return response.data;
};

export interface SubmitSpeakingAnswerPayload {
  submissionId: string;
  vocabularyId: number;
  audio: Blob;
  responseTimeSeconds: number;
  hintCount: number;
  targetAccent?: "en-US" | "en-GB";
}

export const submitSpeakingAnswer = async (
  sessionId: number,
  payload: SubmitSpeakingAnswerPayload
): Promise<AnswerResponseDto> => {
  const normalized = await normalizePronunciationAudio(payload.audio);
  const formData = new FormData();
  formData.append("audio", normalized.audio, "speaking.wav");
  formData.append("submissionId", payload.submissionId);
  formData.append("vocabularyId", payload.vocabularyId.toString());
  formData.append("responseTimeSeconds", payload.responseTimeSeconds.toString());
  formData.append("hintCount", payload.hintCount.toString());
  formData.append("targetAccent", payload.targetAccent ?? "en-US");

  const response = await authApi.post<AnswerResponseDto>(
    endpoints.speakingAnswer(sessionId),
    formData
  );
  return response.data;
};

export const completeLearningSession = async (
  sessionId: number
): Promise<CompleteLearningSessionResponseDto> => {
  const response = await authApi.post<CompleteLearningSessionResponseDto>(
    endpoints.completeLearningSession(sessionId)
  );
  return response.data;
};

export const completeReviewSession = async (
  sessionId: number
): Promise<CompleteReviewSessionResponseDto> => {
  const response = await authApi.post<CompleteReviewSessionResponseDto>(
    endpoints.completeReviewSession(sessionId)
  );
  return response.data;
};

import axios, { AxiosError } from 'axios';
import i18n from '../../i18n';
import { AppError, type ProblemDetails } from './types';

const FALLBACK_MESSAGE_BUILDERS: Record<number, () => string> = {
  400: () => i18n.t('common:errors.api.400'),
  401: () => i18n.t('common:errors.api.401'),
  403: () => i18n.t('common:errors.api.403'),
  404: () => i18n.t('common:errors.api.404'),
  409: () => i18n.t('common:errors.api.409'),
  422: () => i18n.t('common:errors.api.422'),
  429: () => i18n.t('common:errors.api.429'),
  500: () => i18n.t('common:errors.api.500'),
};

const CODE_BY_STATUS: Record<number, string> = {
  400: 'BAD_REQUEST',
  401: 'UNAUTHORIZED',
  403: 'FORBIDDEN',
  404: 'RESOURCE_NOT_FOUND',
  409: 'CONFLICT',
  422: 'VALIDATION_ERROR',
  429: 'RATE_LIMIT_EXCEEDED',
  500: 'INTERNAL_SERVER_ERROR',
};

const asProblemDetails = (value: unknown): ProblemDetails | undefined => {
  if (!value || typeof value !== 'object' || Array.isArray(value)) {
    return undefined;
  }

  return value as ProblemDetails;
};

const readRetryAfter = (
  error: AxiosError,
  problem?: ProblemDetails,
): number | undefined => {
  if (typeof problem?.retryAfter === 'number') {
    return problem.retryAfter;
  }

  const header = error.response?.headers['retry-after'];
  if (typeof header === 'number') {
    return header;
  }

  if (typeof header !== 'string') {
    return undefined;
  }

  const seconds = Number(header);
  if (Number.isFinite(seconds)) {
    return seconds;
  }

  const retryAt = Date.parse(header);
  return Number.isNaN(retryAt)
    ? undefined
    : Math.max(0, Math.ceil((retryAt - Date.now()) / 1000));
};

const fallbackMessage = (status?: number) =>
  (status && FALLBACK_MESSAGE_BUILDERS[status]?.()) ||
  (status && status >= 500
    ? FALLBACK_MESSAGE_BUILDERS[500]()
    : i18n.t('common:errors.api.fallback'));

export const extractApiError = (error: unknown): AppError => {
  if (error instanceof AppError) {
    return error;
  }

  if (axios.isCancel(error)) {
    return new AppError({
      kind: 'cancelled',
      code: 'REQUEST_CANCELLED',
      message: i18n.t('common:errors.api.cancelled'),
      cause: error,
    });
  }

  if (axios.isAxiosError(error)) {
    const axiosError = error as AxiosError;

    if (
      axiosError.code === AxiosError.ECONNABORTED ||
      axiosError.code === 'ETIMEDOUT'
    ) {
      return new AppError({
        kind: 'timeout',
        code: 'REQUEST_TIMEOUT',
        message: i18n.t('common:errors.api.timeout'),
        isRetryable: true,
        cause: error,
      });
    }

    if (!axiosError.response) {
      return new AppError({
        kind: 'network',
        code: 'NETWORK_ERROR',
        message: i18n.t('common:errors.api.network'),
        isRetryable: true,
        cause: error,
      });
    }

    const status = axiosError.response.status;
    const problem = asProblemDetails(axiosError.response.data);
    const message =
      problem?.detail ||
      problem?.message ||
      problem?.Message ||
      fallbackMessage(status);

    return new AppError({
      kind: 'api',
      code:
        problem?.code ||
        CODE_BY_STATUS[status] ||
        (status >= 500 ? 'INTERNAL_SERVER_ERROR' : 'API_ERROR'),
      message,
      status,
      traceId: problem?.traceId,
      fieldErrors: problem?.errors,
      retryAfterSeconds: readRetryAfter(axiosError, problem),
      retryAtUtc: problem?.retryAtUtc,
      scope: problem?.scope,
      limit: problem?.limit,
      activeMatchId: problem?.activeMatchId,
      lifecycleState: problem?.lifecycleState,
      roomId: problem?.roomId,
      availableAtUtc: problem?.availableAtUtc,
      previousOutcomeCode: problem?.previousOutcomeCode,
      isRetryable: status === 408 || status === 429 || status >= 500,
      cause: error,
    });
  }

  if (error instanceof Error) {
    return new AppError({
      kind: 'unknown',
      code: 'UNKNOWN_ERROR',
      message: error.message || i18n.t('common:errors.api.fallback'),
      cause: error,
    });
  }

  return new AppError({
    kind: 'unknown',
    code: 'UNKNOWN_ERROR',
    message: i18n.t('common:errors.api.fallback'),
    cause: error,
  });
};

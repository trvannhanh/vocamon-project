export type AppErrorKind =
  | 'api'
  | 'network'
  | 'timeout'
  | 'cancelled'
  | 'unknown';

export type ValidationErrors = Record<string, string[]>;

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  code?: string;
  traceId?: string;
  errors?: ValidationErrors;
  retryAfter?: number;
  retryAtUtc?: string;
  scope?: string;
  limit?: number;
  activeMatchId?: number;
  lifecycleState?: string;
  roomId?: number;
  availableAtUtc?: string;
  previousOutcomeCode?: string;
  message?: string;
  Message?: string;
}

export interface AppErrorOptions {
  kind: AppErrorKind;
  code: string;
  message: string;
  status?: number;
  traceId?: string;
  fieldErrors?: ValidationErrors;
  retryAfterSeconds?: number;
  retryAtUtc?: string;
  scope?: string;
  limit?: number;
  activeMatchId?: number;
  lifecycleState?: string;
  roomId?: number;
  availableAtUtc?: string;
  previousOutcomeCode?: string;
  isRetryable?: boolean;
  cause?: unknown;
}

export class AppError extends Error {
  readonly kind: AppErrorKind;
  readonly code: string;
  readonly status?: number;
  readonly traceId?: string;
  readonly fieldErrors?: ValidationErrors;
  readonly retryAfterSeconds?: number;
  readonly retryAtUtc?: string;
  readonly scope?: string;
  readonly limit?: number;
  readonly activeMatchId?: number;
  readonly lifecycleState?: string;
  readonly roomId?: number;
  readonly availableAtUtc?: string;
  readonly previousOutcomeCode?: string;
  readonly isRetryable: boolean;
  readonly cause?: unknown;

  constructor(options: AppErrorOptions) {
    super(options.message);
    this.name = 'AppError';
    this.kind = options.kind;
    this.code = options.code;
    this.status = options.status;
    this.traceId = options.traceId;
    this.fieldErrors = options.fieldErrors;
    this.retryAfterSeconds = options.retryAfterSeconds;
    this.retryAtUtc = options.retryAtUtc;
    this.scope = options.scope;
    this.limit = options.limit;
    this.activeMatchId = options.activeMatchId;
    this.lifecycleState = options.lifecycleState;
    this.roomId = options.roomId;
    this.availableAtUtc = options.availableAtUtc;
    this.previousOutcomeCode = options.previousOutcomeCode;
    this.isRetryable = options.isRetryable ?? false;
    this.cause = options.cause;
  }
}

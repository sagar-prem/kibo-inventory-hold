export interface ApiErrorPayload {
  code: string;
  message: string;
  errors?: Record<string, string[]>;
  traceId?: string;
}

export class ApiError extends Error {
  status: number;
  code: string;
  details?: Record<string, string[]>;
  traceId?: string;

  constructor(status: number, payload: ApiErrorPayload) {
    super(payload.message);
    this.status = status;
    this.code = payload.code;
    this.details = payload.errors;
    this.traceId = payload.traceId;
  }
}

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly code: string,
    readonly fields: Record<string, string[]> | null = null,
    readonly traceId: string | null = null,
  ) {
    super(code);
    this.name = "ApiError";
  }
}

interface Envelope {
  error?: { code?: string; fields?: Record<string, string[]> | null } | null;
  traceId?: string;
}

export function toApiError(status: number, body: unknown): ApiError {
  const envelope = (body ?? {}) as Envelope;
  return new ApiError(
    status,
    envelope.error?.code ?? (status === 401 ? "auth.required" : "http.error"),
    envelope.error?.fields ?? null,
    envelope.traceId ?? null,
  );
}

import { ApiError, ApiErrorPayload } from '../types/errors';

const baseUrl = (import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:8080').replace(/\/+$/, '');

function toCamel<T = unknown>(input: unknown): T {
  if (Array.isArray(input)) return input.map((v) => toCamel(v)) as unknown as T;
  if (input && typeof input === 'object') {
    return Object.fromEntries(
      Object.entries(input as Record<string, unknown>).map(([k, v]) => [
        k.length > 0 ? k[0].toLowerCase() + k.slice(1) : k,
        toCamel(v)
      ])
    ) as T;
  }
  return input as T;
}

export async function apiFetch<T>(path: string, init?: RequestInit): Promise<T> {
  const url = `${baseUrl}${path}`;
  const headers = new Headers(init?.headers);
  if (init?.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }
  headers.set('Accept', 'application/json');

  let response: Response;
  try {
    response = await fetch(url, { ...init, headers });
  } catch (e) {
    throw new ApiError(0, {
      code: 'network_error',
      message: e instanceof Error ? e.message : 'Network error'
    });
  }

  const text = await response.text();
  const body = text.length > 0 ? JSON.parse(text) : null;

  if (!response.ok) {
    const err = (body ?? {}) as ApiErrorPayload;
    throw new ApiError(response.status, {
      code: err.code ?? `http_${response.status}`,
      message: err.message ?? response.statusText ?? 'Request failed',
      errors: err.errors,
      traceId: err.traceId
    });
  }

  return toCamel<T>(body);
}

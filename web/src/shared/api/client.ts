import createClient, { type Middleware } from "openapi-fetch";
import { ApiError, toApiError } from "./errors";
import type { paths } from "./schema";

const WRITE_METHODS = new Set(["POST", "PUT", "PATCH", "DELETE"]);

function readXsrfCookie(): string | null {
  const match = document.cookie.match(/(?:^|;\s*)XSRF-TOKEN=([^;]+)/);
  return match?.[1] ? decodeURIComponent(match[1]) : null;
}

/**
 * Any GET under /api issues a token bound to the current identity. Antiforgery tokens change
 * with the identity, so refresh after sign-in and sign-out. A 401 here still sets the cookie.
 */
export async function refreshXsrf(): Promise<void> {
  await fetch("/api/v1/auth/me", { credentials: "same-origin" });
}

/** Browsers add Origin themselves to same-origin writes; only the antiforgery header is ours to set. */
const antiforgery: Middleware = {
  async onRequest({ request }) {
    if (!WRITE_METHODS.has(request.method)) return request;
    if (!readXsrfCookie()) await refreshXsrf();
    const token = readXsrfCookie();
    if (token) request.headers.set("X-XSRF-TOKEN", token);
    return request;
  },
};

export const api = createClient<paths>({ credentials: "same-origin" });
api.use(antiforgery);

type Enveloped<T> = { data?: { data: T | null } | undefined; error?: unknown; response: Response };

/** Unwraps the common response envelope and maps failures, including transport errors, to ApiError. */
export async function unwrap<T>(call: Promise<Enveloped<T>>): Promise<T> {
  let result: Enveloped<T>;
  try {
    result = await call;
  } catch {
    throw new ApiError(0, "network");
  }
  if (!result.response.ok || result.data?.data === undefined || result.data.data === null) {
    throw toApiError(result.response.status, result.error);
  }
  return result.data.data;
}

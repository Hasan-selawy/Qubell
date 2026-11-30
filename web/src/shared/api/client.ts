import createClient, { type Middleware } from "openapi-fetch";
import { workspacePrefix } from "@/shared/lib/hosts";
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
export const currentWorkspacePrefix = () =>
  typeof window === "undefined" ? "" : workspacePrefix(window.location.pathname);

export async function refreshXsrf(scope = currentWorkspacePrefix()): Promise<string | null> {
  const response = await fetch(`${scope}/api/v1/auth/me`, { credentials: "same-origin" });
  return response.headers.get("X-XSRF-TOKEN") ?? readXsrfCookie();
}

/** Browsers add Origin themselves to same-origin writes; only the antiforgery header is ours to set. */
export function workspaceApi(scopeOverride?: string) {
  const context: Middleware = {
    async onRequest({ request }) {
      const scope = scopeOverride ?? currentWorkspacePrefix();
      if (scope) {
        const url = new URL(request.url);
        url.pathname = scope + url.pathname;
        const body = request.body ? await request.arrayBuffer() : undefined;
        // Passing a Request as init forwards a streaming body, which Chromium requires HTTP/2 to send.
        request = new Request(url, {
          method: request.method,
          headers: request.headers,
          credentials: request.credentials,
          signal: request.signal,
          body,
        });
      }
      if (WRITE_METHODS.has(request.method)) {
        // Shared-origin workspaces can have different principals for the same session cookie.
        const token = scope ? await refreshXsrf(scope) : (readXsrfCookie() ?? (await refreshXsrf(scope)));
        if (token) request.headers.set("X-XSRF-TOKEN", token);
      }
      return request;
    },
  };
  const client = createClient<paths>({ credentials: "same-origin" });
  client.use(context);
  return client;
}

export const api = workspaceApi();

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

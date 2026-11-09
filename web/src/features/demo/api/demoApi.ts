import { refreshXsrf } from "@/shared/api/client";
import { ApiError } from "@/shared/api/errors";
import type { Order } from "@/features/counter/api/counterApi";
export type DemoOrder = { order: Order; guestUrl: string };
export async function demoRequest<T>(path: string, body?: unknown): Promise<T> {
  if (body !== undefined) await refreshXsrf();
  const token = document.cookie.match(/(?:^|;\s*)XSRF-TOKEN=([^;]+)/)?.[1];
  const response = await fetch(`/api/v1/demo/${path}`, {
    method: body === undefined ? "GET" : "POST",
    credentials: "same-origin",
    cache: "no-store",
    headers:
      body === undefined ? {} : { "Content-Type": "application/json", "X-XSRF-TOKEN": decodeURIComponent(token ?? "") },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const result = await response.json();
  if (!response.ok) throw new ApiError(response.status, result.error?.code ?? "demo.ended");
  return result.data as T;
}
